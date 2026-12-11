export type PaymentMethod = 'Efectivo' | 'Tarjeta' | 'Yape' | 'Plin' | 'Fiado';

/** One line of payment on a sale. A sale can have several (mixed payment). */
export interface PaymentDetail {
  method: PaymentMethod | string;
  amount: number;
  customerId?: number | null; // required when method === 'Fiado'
}

export interface SaleItemCreate {
  // Either productId (a real, stocked product) OR customDescription + customUnitPrice
  // (a one-off service line, e.g. a Personalized Details order). Mirrors the same
  // "one of two shapes" rule the backend validates in SalesController.
  productId?: number;
  customDescription?: string;
  customUnitPrice?: number;
  quantity: number;
}

export interface SaleCreate {
  items: SaleItemCreate[];
  payments: PaymentDetail[];
}

export interface SaleReceiptItem {
  productCode: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  subtotal: number;
}

/** Full receipt returned by the backend after checkout, or refetched for reprint. */
export interface SaleReceipt {
  movementId: number;
  date: string;
  cajero: string;
  items: SaleReceiptItem[];
  total: number;
  payments: PaymentDetail[];
  totalReceived: number;
  change: number;
  isVoided?: boolean;
  voidedAt?: string | null;
  voidReason?: string | null;
}

// Client-side cart line before checkout (keeps product info for display).
// isCustom lines aren't tied to a real Product — no stock cap, quantity is free.
export interface CartLine {
  productId?: number;
  isCustom?: boolean;
  code: string;
  name: string;
  unitPrice: number;
  availableStock: number;
  quantity: number;
}

export interface SaleHistoryItem {
  movementId: number;
  date: string;
  itemCount: number;
  total: number;
}

export interface PaymentMethodSummary {
  method: string;
  amount: number;
}

export interface DailySummary {
  date: string;
  ticketCount: number;
  totalSales: number;
  voidedTicketCount: number;
  voidedTotal: number;
  expectedCash: number;
  totalChange: number;
  estimatedCost: number;
  estimatedProfit: number;
  hasCostData: boolean;
  paymentBreakdown: PaymentMethodSummary[];
}

export interface ProductSalesReport {
  productId: number;
  code: string;
  name: string;
  quantitySold: number;
  totalRevenue: number;
}

/**
 * Shape consumed by <app-receipt-ticket>. It's the same data as SaleReceipt plus the
 * static store header (name/address/phone) and a formatted ticket number — kept as a
 * separate type so the ticket component doesn't need to know about the API response
 * shape, only about what it needs to render.
 */
export interface TicketData {
  ticketNumber: string;   // e.g. "NV01-000019"
  date: string;
  cajero: string;
  caja: string;           // register/till number, e.g. "01"
  storeName: string;
  storeSubtitle: string;
  storeAddress: string;
  storePhone: string;
  items: SaleReceiptItem[];
  total: number;
  payments: PaymentDetail[];
  totalReceived: number;
  change: number;
  isVoided?: boolean;
  voidedAt?: string | null;
  voidReason?: string | null;
}
