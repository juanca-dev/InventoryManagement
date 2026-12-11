using InventoryDB.Data;
using InventoryDB.DTOs;
using InventoryDB.Entities;
using InventoryDB.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventoryDB.Controllers
{
    // "Fiado" module: customers who buy on credit, and their running balance owed.
    // Admin and Operator can both use this day-to-day (register a sale on credit,
    // take a payment) — nothing here is Admin-only, unlike Products.
    [ApiController]
    [Route("api/customers")]
    [Authorize(Roles = "Admin,Operator")]
    public class CustomersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CustomersController(ApplicationDbContext context)
        {
            _context = context;
            QuestPDF.Settings.License = LicenseType.Community;
        }

        // GET /api/customers?search=&includeInactive=false
        [HttpGet]
        public async Task<ActionResult<List<CustomerDto>>> GetCustomers(
            [FromQuery] string? search = null,
            [FromQuery] bool includeInactive = false)
        {
            var query = _context.Customers.AsNoTracking().AsQueryable();

            if (!includeInactive)
                query = query.Where(c => c.IsActive);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(c => c.FullName.ToLower().Contains(term));
            }

            var items = await query
                .OrderBy(c => c.FullName)
                .Select(c => ToDto(c))
                .ToListAsync();

            return Ok(items);
        }

        // POST /api/customers
        [HttpPost]
        public async Task<ActionResult<CustomerDto>> CreateCustomer([FromBody] CustomerCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var customer = new Customer
            {
                FullName = dto.FullName,
                Phone = dto.Phone
            };

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            return Ok(ToDto(customer));
        }

        // GET /api/customers/{id}/transactions
        // Full ledger: every fiado charge and every payment (abono), most recent first.
        [HttpGet("{id}/transactions")]
        public async Task<ActionResult<List<CustomerTransactionDto>>> GetTransactions(int id)
        {
            var exists = await _context.Customers.AnyAsync(c => c.Id == id);
            if (!exists) return NotFound(new { message = "Cliente no encontrado." });

            var transactions = await _context.CustomerTransactions.AsNoTracking()
                .Where(t => t.CustomerId == id)
                .OrderByDescending(t => t.Date)
                .Select(t => new CustomerTransactionDto
                {
                    Id = t.Id,
                    Type = t.Type.ToString(),
                    Amount = t.Amount,
                    Date = t.Date,
                    MovementId = t.MovementId,
                    Note = t.Note
                })
                .ToListAsync();

            return Ok(transactions);
        }

        // GET /api/customers/{id}/statement/pdf
        // Exports the customer's credit (fiado) account statement as a clean A4 PDF.
        [HttpGet("{id}/statement/pdf")]
        public async Task<IActionResult> ExportStatementPdf(int id)
        {
            var customer = await _context.Customers.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);
            if (customer == null) return NotFound(new { message = "Cliente no encontrado." });

            var transactions = await _context.CustomerTransactions.AsNoTracking()
                .Where(t => t.CustomerId == id)
                .OrderByDescending(t => t.Date)
                .ToListAsync();

            var totalCharges = transactions.Where(t => t.Type == CustomerTransactionType.Charge).Sum(t => t.Amount);
            var totalPayments = transactions.Where(t => t.Type == CustomerTransactionType.Payment).Sum(t => t.Amount);

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(30);
                    page.Size(PageSizes.A4);
                    page.DefaultTextStyle(x => x.FontSize(10.5f));

                    page.Header().Column(col =>
                    {
                        col.Item().Text("Negocios Jack").FontSize(16).Bold();
                        col.Item().Text("Estado de Cuenta — Fiado").FontSize(13);
                        col.Item().PaddingTop(6).Text($"Cliente: {customer.FullName}" +
                            (string.IsNullOrWhiteSpace(customer.Phone) ? "" : $"  |  Teléfono: {customer.Phone}"));
                        col.Item().Text($"Fecha de emisión: {PeruTime.Now:dd/MM/yyyy HH:mm}");
                        col.Item().PaddingTop(4).Text($"Saldo pendiente actual: S/ {customer.Balance:F2}")
                            .FontSize(12).Bold();
                    });

                    page.Content().PaddingVertical(14).Column(col =>
                    {
                        if (!transactions.Any())
                        {
                            col.Item().Text("No hay movimientos registrados para este cliente.").Italic();
                        }
                        else
                        {
                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(1.2f);
                                    columns.RelativeColumn(1.5f);
                                    columns.RelativeColumn(3.3f);
                                });

                                table.Header(header =>
                                {
                                    header.Cell().PaddingBottom(4).Text("Fecha").Bold();
                                    header.Cell().PaddingBottom(4).Text("Tipo").Bold();
                                    header.Cell().PaddingBottom(4).AlignRight().Text("Monto").Bold();
                                    header.Cell().PaddingBottom(4).PaddingLeft(8).Text("Detalle").Bold();
                                });

                                foreach (var t in transactions)
                                {
                                    var tipo = t.Type == CustomerTransactionType.Charge ? "Fiado" : "Abono";
                                    table.Cell().PaddingVertical(2).Text(PeruTime.ToLocal(t.Date).ToString("dd/MM/yyyy HH:mm"));
                                    table.Cell().PaddingVertical(2).Text(tipo);
                                    table.Cell().PaddingVertical(2).AlignRight().Text($"S/ {t.Amount:F2}");
                                    table.Cell().PaddingVertical(2).PaddingLeft(8).Text(t.Note ?? "—");
                                }
                            });
                        }

                        col.Item().PaddingTop(14).LineHorizontal(1);
                        col.Item().PaddingTop(6).Row(row =>
                        {
                            row.RelativeItem().Text($"Total fiado: S/ {totalCharges:F2}");
                            row.RelativeItem().Text($"Total abonado: S/ {totalPayments:F2}");
                            row.RelativeItem().AlignRight().Text($"Saldo actual: S/ {customer.Balance:F2}").Bold();
                        });
                    });

                    page.Footer().AlignCenter().Text("Negocios Jack — Documento informativo de cuenta corriente").FontSize(9);
                });
            });

            var safeName = string.Concat(customer.FullName.Where(ch => char.IsLetterOrDigit(ch) || ch == ' '))
                .Trim().Replace(' ', '_');
            if (string.IsNullOrEmpty(safeName)) safeName = $"Cliente_{customer.Id}";

            return File(document.GeneratePdf(), "application/pdf", $"EstadoCuenta_{safeName}_{PeruTime.Today:yyyyMMdd}.pdf");
        }

        // POST /api/customers/{id}/payments
        // Registers an abono (payment toward the debt) and reduces the balance.
        [HttpPost("{id}/payments")]
        public async Task<ActionResult<CustomerDto>> RegisterPayment(int id, [FromBody] CustomerPaymentCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == id);
            if (customer == null) return NotFound(new { message = "Cliente no encontrado." });

            if (dto.Amount > customer.Balance)
            {
                return BadRequest(new
                {
                    message = $"El pago (S/ {dto.Amount:F2}) es mayor a la deuda actual (S/ {customer.Balance:F2})."
                });
            }

            customer.Balance -= dto.Amount;

            _context.CustomerTransactions.Add(new CustomerTransaction
            {
                CustomerId = customer.Id,
                Type = CustomerTransactionType.Payment,
                Amount = dto.Amount,
                Note = dto.Note
            });

            await _context.SaveChangesAsync();

            return Ok(ToDto(customer));
        }

        // DELETE /api/customers/{id} — soft delete, keeps the ledger intact.
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeactivateCustomer(int id)
        {
            var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == id);
            if (customer == null) return NotFound(new { message = "Cliente no encontrado." });

            customer.IsActive = false;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Cliente desactivado correctamente." });
        }

        private static CustomerDto ToDto(Customer c) => new()
        {
            Id = c.Id,
            FullName = c.FullName,
            Phone = c.Phone,
            Balance = c.Balance,
            IsActive = c.IsActive
        };
    }
}
