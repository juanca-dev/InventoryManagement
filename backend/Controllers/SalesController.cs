using InventoryDB.Data;
using InventoryDB.DTOs;
using InventoryDB.Entities;
using InventoryDB.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InventoryDB.Controllers
{
    // Módulo de venta rápida (POS) para mostrador. Internamente registra una salida
    // de stock (Movement tipo Exit) igual que MovementsController, pero devuelve
    // los datos ya armados para imprimir un ticket (precios, pagos, vuelto).
    [ApiController]
    [Route("api/sales")]
    [Authorize(Roles = "Admin,Operator")]
    public class SalesController : ControllerBase
    {
        // Marks a Movement as coming from the POS, so history/summary queries can filter it
        // apart from manual Entry/Exit movements registered via the Movement wizard.
        private const string SaleObservation = "Venta mostrador (POS)";
        private const string CashMethod = "Efectivo";
        private const string CreditMethod = "Fiado";

        private readonly ApplicationDbContext _context;

        public SalesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST /api/sales
        [HttpPost]
        public async Task<ActionResult<SaleReceiptDto>> CreateSale([FromBody] SaleCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (dto.Items == null || dto.Items.Count == 0)
                return BadRequest(new { message = "Debe agregar al menos un producto a la venta." });
            if (dto.Payments == null || dto.Payments.Count == 0)
                return BadRequest(new { message = "Debe registrar al menos un método de pago." });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
            var cajero = User.FindFirstValue(ClaimTypes.Name) ?? "—";

            // Every "Fiado" payment line must name a customer — that's who owes the money.
            var fiadoLines = dto.Payments.Where(p => p.Method == CreditMethod).ToList();
            if (fiadoLines.Any(p => p.CustomerId == null))
                return BadRequest(new { message = "Selecciona un cliente para el pago al fiado." });

            Dictionary<int, Customer> customersById = new();
            if (fiadoLines.Any())
            {
                var customerIds = fiadoLines.Select(p => p.CustomerId!.Value).Distinct().ToList();
                customersById = await _context.Customers
                    .Where(c => customerIds.Contains(c.Id) && c.IsActive)
                    .ToDictionaryAsync(c => c.Id);

                var missingCustomers = customerIds.Where(id => !customersById.ContainsKey(id)).ToList();
                if (missingCustomers.Any())
                    return BadRequest(new { message = "Uno o más clientes no existen o están inactivos.", customerIds = missingCustomers });
            }

            // Validar que cada ítem sea o producto de inventario o línea personalizada válida
            foreach (var item in dto.Items)
            {
                if (!item.ProductId.HasValue)
                {
                    if (string.IsNullOrWhiteSpace(item.CustomDescription) || !item.CustomUnitPrice.HasValue || item.CustomUnitPrice.Value <= 0)
                        return BadRequest(new { message = "Cada ítem personalizado requiere descripción y precio mayor a 0." });
                }
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var productIds = dto.Items
                    .Where(i => i.ProductId.HasValue)
                    .Select(i => i.ProductId!.Value)
                    .Distinct()
                    .ToList();

                var products = productIds.Any()
                    ? await _context.Products
                        .Where(p => productIds.Contains(p.Id) && p.IsActive)
                        .ToDictionaryAsync(p => p.Id)
                    : new Dictionary<int, Product>();

                var missing = productIds.Where(id => !products.ContainsKey(id)).ToList();
                if (missing.Any())
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = "Algunos productos no existen o están inactivos.", productIds = missing });
                }

                var requestedByProduct = dto.Items
                    .Where(i => i.ProductId.HasValue)
                    .GroupBy(i => i.ProductId!.Value)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

                var insufficient = new List<InsufficientStockItem>();
                foreach (var (productId, requestedQty) in requestedByProduct)
                {
                    var product = products[productId];
                    if (product.CurrentStock < requestedQty)
                    {
                        insufficient.Add(new InsufficientStockItem
                        {
                            ProductId = product.Id,
                            ProductCode = product.Code,
                            Requested = requestedQty,
                            Available = product.CurrentStock
                        });
                    }
                }

                if (insufficient.Any())
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = "Stock insuficiente para uno o más productos.", items = insufficient });
                }

                // ---- Compute the sale total first, so we can validate the payments against it ----
                decimal total = dto.Items.Sum(i =>
                    (i.ProductId.HasValue ? products[i.ProductId.Value].Price : i.CustomUnitPrice!.Value) * i.Quantity);
                decimal totalReceived = dto.Payments.Sum(p => p.Amount);
                decimal cashReceived = dto.Payments.Where(p => p.Method == CashMethod).Sum(p => p.Amount);

                if (totalReceived < total)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new
                    {
                        message = $"El monto pagado (S/ {totalReceived:F2}) es menor al total de la venta (S/ {total:F2})."
                    });
                }

                decimal change = totalReceived - total;

                // Change can only be handed back from the cash portion — you can't "return"
                // money on a card/Yape/Plin payment, so cash paid must cover any overpayment.
                if (change > cashReceived)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new
                    {
                        message = "El vuelto no puede ser mayor al efectivo recibido. Verifica los métodos de pago."
                    });
                }

                var movement = new Movement
                {
                    MovementType = MovementType.Exit,
                    Date = DateTime.UtcNow,
                    Observation = SaleObservation,
                    CreatedByUserId = userId
                };
                _context.Movements.Add(movement);
                await _context.SaveChangesAsync();

                var receiptItems = new List<SaleReceiptItemDto>();

                foreach (var item in dto.Items)
                {
                    if (item.ProductId.HasValue)
                    {
                        var product = products[item.ProductId.Value];

                        _context.MovementDetails.Add(new MovementDetail
                        {
                            MovementId = movement.Id,
                            ProductId = product.Id,
                            Quantity = item.Quantity,
                            UnitPrice = product.Price,
                            UnitCost = product.CostPrice
                        });

                        product.CurrentStock -= item.Quantity;
                        product.RecalculateStatus();

                        receiptItems.Add(new SaleReceiptItemDto
                        {
                            ProductCode = product.Code,
                            ProductName = product.Name,
                            Quantity = item.Quantity,
                            UnitPrice = product.Price,
                            Subtotal = product.Price * item.Quantity
                        });
                    }
                    else
                    {
                        var desc = item.CustomDescription!.Trim();
                        var unitPrice = item.CustomUnitPrice!.Value;

                        _context.MovementDetails.Add(new MovementDetail
                        {
                            MovementId = movement.Id,
                            ProductId = null,
                            Description = desc,
                            Quantity = item.Quantity,
                            UnitPrice = unitPrice
                        });

                        receiptItems.Add(new SaleReceiptItemDto
                        {
                            ProductCode = "PERSONALIZADO",
                            ProductName = desc,
                            Quantity = item.Quantity,
                            UnitPrice = unitPrice,
                            Subtotal = unitPrice * item.Quantity
                        });
                    }
                }

                foreach (var payment in dto.Payments)
                {
                    _context.SalePayments.Add(new SalePayment
                    {
                        MovementId = movement.Id,
                        Method = payment.Method,
                        Amount = payment.Amount
                    });

                    if (payment.Method == CreditMethod && payment.CustomerId.HasValue)
                    {
                        var customer = customersById[payment.CustomerId.Value];
                        customer.Balance += payment.Amount;

                        _context.CustomerTransactions.Add(new CustomerTransaction
                        {
                            CustomerId = customer.Id,
                            Type = CustomerTransactionType.Charge,
                            Amount = payment.Amount,
                            MovementId = movement.Id,
                            Note = $"Venta #{movement.Id}"
                        });
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new SaleReceiptDto
                {
                    MovementId = movement.Id,
                    Date = movement.Date,
                    Cajero = cajero,
                    Items = receiptItems,
                    Total = total,
                    Payments = dto.Payments.Select(p => new PaymentDetailDto { Method = p.Method, Amount = p.Amount }).ToList(),
                    TotalReceived = totalReceived,
                    Change = change
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();
                return Conflict(new { message = "Otro usuario modificó el stock de uno de los productos al mismo tiempo. Intenta nuevamente." });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // GET /api/sales/history?date=2026-08-09&page=1&pageSize=20
        // Lists past tickets (most recent first). Filter by a single day, or omit
        // 'date' to see everything (paged).
        [HttpGet("history")]
        public async Task<ActionResult<PagedResult<SaleHistoryItemDto>>> GetHistory(
            [FromQuery] DateOnly? date = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 100) pageSize = 20;

            var query = _context.Movements.AsNoTracking()
                .Where(m => m.MovementType == MovementType.Exit
                            && m.Observation == SaleObservation
                            && !m.IsVoided)
                .Include(m => m.Details)
                .AsQueryable();

            if (date.HasValue)
            {
                var (start, end) = PeruTime.ToUtcRange(date.Value);
                query = query.Where(m => m.Date >= start && m.Date < end);
            }

            var totalCount = await query.CountAsync();

            var movements = await query
                .OrderByDescending(m => m.Date)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = movements.Select(m => new SaleHistoryItemDto
            {
                MovementId = m.Id,
                Date = m.Date,
                ItemCount = m.Details.Sum(d => d.Quantity),
                Total = m.Details.Sum(d => (d.UnitPrice ?? 0) * d.Quantity)
            }).ToList();

            return Ok(new PagedResult<SaleHistoryItemDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            });
        }

        // GET /api/sales/{id}
        // Re-fetches a past ticket in the same shape as the checkout response, for reprinting —
        // including the original payment breakdown and change given.
        [HttpGet("{id}")]
        public async Task<ActionResult<SaleReceiptDto>> GetReceipt(int id)
        {
            var movement = await _context.Movements.AsNoTracking()
                .Include(m => m.Details).ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(m => m.Id == id && m.MovementType == MovementType.Exit && m.Observation == SaleObservation);

            if (movement == null) return NotFound(new { message = "Venta no encontrada." });

            var payments = await _context.SalePayments.AsNoTracking()
                .Where(sp => sp.MovementId == id)
                .ToListAsync();

            var cajero = await _context.Users.AsNoTracking()
                .Where(u => u.Id == movement.CreatedByUserId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync() ?? "—";

            var items = movement.Details.Select(d => new SaleReceiptItemDto
            {
                ProductCode = d.Product?.Code ?? (d.ProductId == null ? "PERSONALIZADO" : "-"),
                ProductName = d.Product?.Name ?? d.Description ?? "-",
                Quantity = d.Quantity,
                UnitPrice = d.UnitPrice ?? 0,
                Subtotal = (d.UnitPrice ?? 0) * d.Quantity
            }).ToList();

            var total = items.Sum(i => i.Subtotal);
            var totalReceived = payments.Sum(p => p.Amount);

            // Older sales (registered before payments/change existed) have no SalePayment rows.
            // Fall back to a single "Efectivo" line equal to the total, with no change — so old
            // tickets still render instead of showing an empty payment section.
            var paymentDtos = payments.Any()
                ? payments.Select(p => new PaymentDetailDto { Method = p.Method, Amount = p.Amount }).ToList()
                : new List<PaymentDetailDto> { new() { Method = CashMethod, Amount = total } };

            return Ok(new SaleReceiptDto
            {
                MovementId = movement.Id,
                Date = movement.Date,
                Cajero = cajero,
                Items = items,
                Total = total,
                Payments = paymentDtos,
                TotalReceived = payments.Any() ? totalReceived : total,
                Change = payments.Any() ? totalReceived - total : 0,
                IsVoided = movement.IsVoided,
                VoidedAt = movement.VoidedAt,
                VoidReason = movement.VoidReason
            });
        }

        // POST /api/sales/{id}/void
        // Voids a POS sale atomically: restores product stock, reverses fiado charges,
        // keeps SalePayment rows intact for audit, and marks the Movement as voided.
        [HttpPost("{id}/void")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> VoidSale(int id, [FromBody] SaleVoidDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var reason = dto.Reason?.Trim();
            if (string.IsNullOrWhiteSpace(reason))
                return BadRequest(new { message = "El motivo de anulación es obligatorio." });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var movement = await _context.Movements
                    .Include(m => m.Details)
                        .ThenInclude(d => d.Product)
                    .FirstOrDefaultAsync(m => m.Id == id
                        && m.MovementType == MovementType.Exit
                        && m.Observation == SaleObservation);

                if (movement == null)
                {
                    await transaction.RollbackAsync();
                    return NotFound(new { message = "Venta no encontrada." });
                }

                if (movement.IsVoided)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = "Esta venta ya fue anulada." });
                }

                movement.IsVoided = true;
                movement.VoidedAt = DateTime.UtcNow;
                movement.VoidedByUserId = userId;
                movement.VoidReason = reason;

                foreach (var detail in movement.Details)
                {
                    if (detail.Product != null)
                    {
                        detail.Product.CurrentStock += detail.Quantity;
                        detail.Product.RecalculateStatus();
                    }
                }

                // Revert any fiado charges created by this sale; keep SalePayment rows for audit.
                var fiadoCharges = await _context.CustomerTransactions
                    .Include(ct => ct.Customer)
                    .Where(ct => ct.MovementId == movement.Id && ct.Type == CustomerTransactionType.Charge)
                    .ToListAsync();

                foreach (var charge in fiadoCharges)
                {
                    if (charge.Customer != null)
                    {
                        charge.Customer.Balance -= charge.Amount;
                    }

                    var reversalNote = $"Anulación Venta #{movement.Id}: {reason}";
                    if (reversalNote.Length > 300)
                        reversalNote = reversalNote[..300];

                    _context.CustomerTransactions.Add(new CustomerTransaction
                    {
                        CustomerId = charge.CustomerId,
                        Type = CustomerTransactionType.Payment,
                        Amount = charge.Amount,
                        Date = DateTime.UtcNow,
                        MovementId = movement.Id,
                        Note = reversalNote
                    });
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new
                {
                    message = "Venta anulada correctamente.",
                    movementId = movement.Id,
                    voidedAt = movement.VoidedAt,
                    voidReason = movement.VoidReason
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();
                return Conflict(new { message = "Otro usuario modificó el stock o la venta al mismo tiempo. Intenta nuevamente." });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // GET /api/sales/top-products?startDate=&endDate=&top=10&order=desc
        // Ranks products by quantity sold in the given date range (all-time if omitted).
        // order=desc → best sellers (default) | order=asc → slowest movers, for restocking decisions.
        [HttpGet("top-products")]
        public async Task<ActionResult<List<ProductSalesReportDto>>> GetTopProducts(
            [FromQuery] DateOnly? startDate = null,
            [FromQuery] DateOnly? endDate = null,
            [FromQuery] int top = 10,
            [FromQuery] string order = "desc")
        {
            if (top is < 1 or > 100) top = 10;

            var query = _context.MovementDetails.AsNoTracking()
                .Where(d => d.ProductId != null
                            && d.Movement!.MovementType == MovementType.Exit
                            && d.Movement.Observation == SaleObservation
                            && !d.Movement.IsVoided)
                .AsQueryable();

            if (startDate.HasValue)
            {
                var startUtc = PeruTime.StartOfDayUtc(startDate.Value);
                query = query.Where(d => d.Movement!.Date >= startUtc);
            }
            if (endDate.HasValue)
            {
                var (_, endUtc) = PeruTime.ToUtcRange(endDate.Value);
                query = query.Where(d => d.Movement!.Date < endUtc);
            }

            var rows = await query
                .Select(d => new
                {
                    ProductId = d.ProductId!.Value,
                    Code = d.Product!.Code,
                    Name = d.Product.Name,
                    d.Quantity,
                    d.UnitPrice
                })
                .ToListAsync();

            var grouped = rows
                .GroupBy(d => new { d.ProductId, d.Code, d.Name })
                .Select(g => new ProductSalesReportDto
                {
                    ProductId = g.Key.ProductId,
                    Code = g.Key.Code,
                    Name = g.Key.Name,
                    QuantitySold = g.Sum(d => d.Quantity),
                    TotalRevenue = g.Sum(d => (d.UnitPrice ?? 0) * d.Quantity)
                })
                .ToList();

            var ordered = order.Equals("asc", StringComparison.OrdinalIgnoreCase)
                ? grouped.OrderBy(p => p.QuantitySold)
                : grouped.OrderByDescending(p => p.QuantitySold);

            return Ok(ordered.Take(top).ToList());
        }

        // GET /api/sales/daily-summary?date=2026-08-09
        // Cash register closing: totals, payment method breakdown (net cash after change),
        // voided summary, and estimated margin for a given Peru local day (defaults to today).
        [HttpGet("daily-summary")]
        public async Task<ActionResult<DailySummaryDto>> GetDailySummary([FromQuery] DateOnly? date = null)
        {
            var targetDate = date ?? PeruTime.Today;
            var (start, end) = PeruTime.ToUtcRange(targetDate);

            var allMovements = await _context.Movements.AsNoTracking()
                .Where(m => m.MovementType == MovementType.Exit
                            && m.Observation == SaleObservation
                            && m.Date >= start && m.Date < end)
                .Include(m => m.Details)
                .ToListAsync();

            var activeMovements = allMovements.Where(m => !m.IsVoided).ToList();
            var voidedMovements = allMovements.Where(m => m.IsVoided).ToList();

            var activeIds = activeMovements.Select(m => m.Id).ToList();
            var payments = activeIds.Any()
                ? await _context.SalePayments.AsNoTracking()
                    .Where(sp => activeIds.Contains(sp.MovementId))
                    .ToListAsync()
                : new List<SalePayment>();

            var paymentsByMovement = payments
                .GroupBy(p => p.MovementId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var methodTotals = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            decimal totalSales = 0;
            decimal totalChange = 0;
            decimal estimatedCost = 0;
            bool hasCostData = false;

            foreach (var m in activeMovements)
            {
                var saleTotal = m.Details.Sum(d => (d.UnitPrice ?? 0) * d.Quantity);
                totalSales += saleTotal;

                foreach (var d in m.Details)
                {
                    if (d.UnitCost.HasValue)
                    {
                        hasCostData = true;
                        estimatedCost += d.UnitCost.Value * d.Quantity;
                    }
                }

                if (paymentsByMovement.TryGetValue(m.Id, out var movPayments) && movPayments.Any())
                {
                    var received = movPayments.Sum(p => p.Amount);
                    var change = Math.Max(0, received - saleTotal);
                    totalChange += change;

                    foreach (var p in movPayments)
                    {
                        methodTotals[p.Method] = methodTotals.GetValueOrDefault(p.Method) + p.Amount;
                    }

                    // El vuelto siempre sale del efectivo recibido; restamos para obtener el efectivo neto en caja.
                    if (change > 0)
                    {
                        methodTotals[CashMethod] = methodTotals.GetValueOrDefault(CashMethod) - change;
                    }
                }
                else
                {
                    // Ventas antiguas previas a SalePayments: se asume efectivo exacto.
                    methodTotals[CashMethod] = methodTotals.GetValueOrDefault(CashMethod) + saleTotal;
                }
            }

            var methodOrder = new[] { "Efectivo", "Yape", "Plin", "Tarjeta", "Fiado" };
            var breakdown = methodTotals
                .Where(kv => kv.Value != 0)
                .OrderBy(kv =>
                {
                    var idx = Array.IndexOf(methodOrder, kv.Key);
                    return idx >= 0 ? idx : int.MaxValue;
                })
                .ThenBy(kv => kv.Key)
                .Select(kv => new PaymentMethodSummaryDto { Method = kv.Key, Amount = kv.Value })
                .ToList();

            var expectedCash = methodTotals.GetValueOrDefault(CashMethod, 0m);
            var voidedTotal = voidedMovements.Sum(m => m.Details.Sum(d => (d.UnitPrice ?? 0) * d.Quantity));

            return Ok(new DailySummaryDto
            {
                Date = targetDate,
                TicketCount = activeMovements.Count,
                TotalSales = totalSales,
                VoidedTicketCount = voidedMovements.Count,
                VoidedTotal = voidedTotal,
                ExpectedCash = expectedCash,
                TotalChange = totalChange,
                EstimatedCost = hasCostData ? estimatedCost : 0m,
                EstimatedProfit = hasCostData ? totalSales - estimatedCost : 0m,
                HasCostData = hasCostData,
                PaymentBreakdown = breakdown
            });
        }
    }
}
