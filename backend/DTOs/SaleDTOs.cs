using System.ComponentModel.DataAnnotations;

namespace InventoryDB.DTOs
{
    public class SaleItemCreateDto
    {
        // Opcional: si es null, representa una línea personalizada (ej. detalle personalizado).
        public int? ProductId { get; set; }

        [MaxLength(200)]
        public string? CustomDescription { get; set; }

        [Range(0.01, double.MaxValue, ErrorMessage = "El precio debe ser mayor a 0")]
        public decimal? CustomUnitPrice { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor a 0")]
        public int Quantity { get; set; }
    }

    public class PaymentDetailCreateDto
    {
        [Required, MaxLength(30)]
        public string Method { get; set; } = string.Empty; // "Efectivo" | "Tarjeta" | "Yape" | "Plin" | "Fiado"

        [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor a 0")]
        public decimal Amount { get; set; }

        // Required only when Method == "Fiado" — identifies who the debt belongs to.
        public int? CustomerId { get; set; }
    }

    public class SaleCreateDto
    {
        [MinLength(1, ErrorMessage = "Debe agregar al menos un producto a la venta")]
        public List<SaleItemCreateDto> Items { get; set; } = new();

        // One or more payment lines. Supports mixed payment (e.g. part cash, part card).
        // Any amount paid beyond the total is treated as change — and must come from
        // the "Efectivo" portion, since you can't hand back change on a card/Yape/Plin payment.
        [MinLength(1, ErrorMessage = "Debe registrar al menos un método de pago")]
        public List<PaymentDetailCreateDto> Payments { get; set; } = new();
    }

    public class SaleReceiptItemDto
    {
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Subtotal { get; set; }
    }

    public class PaymentDetailDto
    {
        public string Method { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }

    public class SaleReceiptDto
    {
        public int MovementId { get; set; }
        public DateTime Date { get; set; }
        public string Cajero { get; set; } = string.Empty;
        public List<SaleReceiptItemDto> Items { get; set; } = new();
        public decimal Total { get; set; }
        public List<PaymentDetailDto> Payments { get; set; } = new();
        public decimal TotalReceived { get; set; }
        public decimal Change { get; set; }
        public bool IsVoided { get; set; }
        public DateTime? VoidedAt { get; set; }
        public string? VoidReason { get; set; }
    }

    public class SaleVoidDto
    {
        [Required(ErrorMessage = "El motivo de anulación es obligatorio.")]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;
    }

    public class SaleHistoryItemDto
    {
        public int MovementId { get; set; }
        public DateTime Date { get; set; }
        public int ItemCount { get; set; }
        public decimal Total { get; set; }
    }

    public class PaymentMethodSummaryDto
    {
        public string Method { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }

    public class DailySummaryDto
    {
        public DateOnly Date { get; set; }
        public int TicketCount { get; set; }
        public decimal TotalSales { get; set; }
        public int VoidedTicketCount { get; set; }
        public decimal VoidedTotal { get; set; }
        public decimal ExpectedCash { get; set; }
        public decimal TotalChange { get; set; }
        public decimal EstimatedCost { get; set; }
        public decimal EstimatedProfit { get; set; }
        public bool HasCostData { get; set; }
        public List<PaymentMethodSummaryDto> PaymentBreakdown { get; set; } = new();
    }

    public class ProductSalesReportDto
    {
        public int ProductId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int QuantitySold { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}
