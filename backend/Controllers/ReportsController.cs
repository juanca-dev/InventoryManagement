using ClosedXML.Excel;
using InventoryDB.Data;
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
    [ApiController]
    [Route("api/reports")]
    [Authorize(Roles = "Admin")]
    public class ReportsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
            QuestPDF.Settings.License = LicenseType.Community;
        }

        // GET /api/reports/inventory/excel
        [HttpGet("inventory/excel")]
        public async Task<IActionResult> ExportInventoryExcel()
        {
            var products = await _context.Products.AsNoTracking().OrderBy(p => p.Code).ToListAsync();

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Inventario");

            string[] headers = { "Código", "Nombre", "Stock Mínimo", "Stock Actual", "Estado" };
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = ws.Cell(1, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }

            int row = 2;
            foreach (var p in products)
            {
                ws.Cell(row, 1).Value = p.Code;
                ws.Cell(row, 2).Value = p.Name;
                ws.Cell(row, 3).Value = p.MinimumStock;
                ws.Cell(row, 4).Value = p.CurrentStock;
                ws.Cell(row, 5).Value = p.Status.ToString();

                for (int c = 1; c <= 5; c++)
                    ws.Cell(row, c).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

                if (p.Status == ProductStatus.OutOfStock)
                {
                    ws.Range(row, 1, row, 5).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8D7DA");
                }
                row++;
            }
            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            var content = stream.ToArray();

            return File(content,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Inventario_{PeruTime.Today:yyyyMMdd}.xlsx");
        }

        // GET /api/reports/movements/excel?startDate=&endDate=
        [HttpGet("movements/excel")]
        public async Task<IActionResult> ExportMovementsExcel([FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            var movements = await _context.Movements
                .AsNoTracking()
                .Include(m => m.Details).ThenInclude(d => d.Product)
                .Where(m => m.Date >= startDate && m.Date <= endDate)
                .OrderBy(m => m.Date)
                .ToListAsync();

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Movimientos");

            string[] headers = { "Fecha", "Tipo", "Producto", "Cantidad", "Observación" };
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = ws.Cell(1, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
            }

            int row = 2;
            foreach (var m in movements)
            {
                foreach (var d in m.Details)
                {
                    ws.Cell(row, 1).Value = PeruTime.ToLocal(m.Date);
                    ws.Cell(row, 2).Value = m.MovementType.ToString();
                    ws.Cell(row, 3).Value = d.Product?.Name ?? d.ProductId.ToString();
                    ws.Cell(row, 4).Value = d.Quantity;
                    ws.Cell(row, 5).Value = m.Observation;
                    row++;
                }
            }
            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            return File(stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Movimientos_{startDate:yyyyMMdd}_{endDate:yyyyMMdd}.xlsx");
        }

        // GET /api/reports/sales/excel?startDate=&endDate=
        // Dedicated export for the Sales History screen — one row per ticket, with the
        // total, cajero, and payment breakdown. Deliberately separate from
        // /movements/excel: that one mixes Entry/Exit stock movements and has no price
        // columns, so it isn't useful as a sales report on its own.
        [HttpGet("sales/excel")]
        public async Task<IActionResult> ExportSalesExcel([FromQuery] DateOnly? startDate, [FromQuery] DateOnly? endDate)
        {
            const string SaleObservation = "Venta mostrador (POS)";

            var query = _context.Movements.AsNoTracking()
                .Where(m => m.MovementType == MovementType.Exit
                            && m.Observation == SaleObservation
                            && !m.IsVoided)
                .Include(m => m.Details)
                .AsQueryable();

            if (startDate.HasValue)
            {
                var start = PeruTime.StartOfDayUtc(startDate.Value);
                query = query.Where(m => m.Date >= start);
            }
            if (endDate.HasValue)
            {
                var (_, end) = PeruTime.ToUtcRange(endDate.Value);
                query = query.Where(m => m.Date < end);
            }

            var movements = await query.OrderBy(m => m.Date).ToListAsync();
            var movementIds = movements.Select(m => m.Id).ToList();

            var payments = await _context.SalePayments.AsNoTracking()
                .Where(p => movementIds.Contains(p.MovementId))
                .ToListAsync();

            var userIds = movements.Select(m => m.CreatedByUserId).Distinct().ToList();
            var cajeros = await _context.Users.AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName);

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Historial de Ventas");

            string[] headers = { "Ticket N°", "Fecha", "Cajero", "Cant. Items", "Total", "Método(s) de pago", "Vuelto" };
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = ws.Cell(1, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }

            int row = 2;
            decimal grandTotal = 0;
            foreach (var m in movements)
            {
                var itemCount = m.Details.Sum(d => d.Quantity);
                var total = m.Details.Sum(d => (d.UnitPrice ?? 0) * d.Quantity);
                var movPayments = payments.Where(p => p.MovementId == m.Id).ToList();
                var totalReceived = movPayments.Sum(p => p.Amount);
                var change = Math.Max(0, totalReceived - total);
                var methods = movPayments.Any()
                    ? string.Join(", ", movPayments.Select(p => $"{p.Method} S/{p.Amount:F2}"))
                    : "—"; // sales registered before payment tracking existed
                var cajero = cajeros.TryGetValue(m.CreatedByUserId, out var name) ? name : "—";

                ws.Cell(row, 1).Value = m.Id;
                ws.Cell(row, 2).Value = PeruTime.ToLocal(m.Date);
                ws.Cell(row, 2).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
                ws.Cell(row, 3).Value = cajero;
                ws.Cell(row, 4).Value = itemCount;
                ws.Cell(row, 5).Value = total;
                ws.Cell(row, 6).Value = methods;
                ws.Cell(row, 7).Value = change;

                for (int c = 1; c <= 7; c++)
                    ws.Cell(row, c).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

                grandTotal += total;
                row++;
            }

            // Totals footer row
            ws.Cell(row, 4).Value = "TOTAL:";
            ws.Cell(row, 4).Style.Font.Bold = true;
            ws.Cell(row, 5).Value = grandTotal;
            ws.Cell(row, 5).Style.Font.Bold = true;

            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            var suffix = startDate.HasValue || endDate.HasValue
                ? $"_{startDate?.ToString("yyyyMMdd") ?? "inicio"}_{endDate?.ToString("yyyyMMdd") ?? "hoy"}"
                : "_completo";

            return File(stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"HistorialVentas{suffix}.xlsx");
        }

        // GET /api/reports/movements/{id}/pdf
        [HttpGet("movements/{id}/pdf")]
        public async Task<IActionResult> ExportMovementPdf(int id)
        {
            var movement = await _context.Movements
                .AsNoTracking()
                .Include(m => m.Details).ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movement == null) return NotFound();

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(30);
                    page.Size(PageSizes.A4);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().Column(col =>
                    {
                        col.Item().Text("Mi Empresa S.A.C.").FontSize(16).Bold();
                        col.Item().Text($"Comprobante de Movimiento N° {movement.Id}").FontSize(13);
                        col.Item().Text($"Tipo: {movement.MovementType}  |  Fecha: {PeruTime.ToLocal(movement.Date):dd/MM/yyyy}");
                        if (!string.IsNullOrWhiteSpace(movement.Observation))
                            col.Item().Text($"Observación: {movement.Observation}");
                    });

                    page.Content().PaddingVertical(15).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(4);
                            columns.RelativeColumn(1);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Text("Código").Bold();
                            header.Cell().Text("Producto").Bold();
                            header.Cell().Text("Cantidad").Bold();
                        });

                        foreach (var d in movement.Details)
                        {
                            table.Cell().Text(d.Product?.Code ?? "-");
                            table.Cell().Text(d.Product?.Name ?? "-");
                            table.Cell().Text(d.Quantity.ToString());
                        }
                    });

                    page.Footer().AlignCenter().PaddingTop(40).Column(col =>
                    {
                        col.Item().LineHorizontal(1);
                        col.Item().AlignCenter().Text("Firma autorizada");
                    });
                });
            });

            var pdfBytes = document.GeneratePdf();
            return File(pdfBytes, "application/pdf", $"Movimiento_{movement.Id}.pdf");
        }
    }
}
