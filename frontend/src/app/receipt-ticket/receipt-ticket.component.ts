import { Component, Input, OnChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SaleReceipt, TicketData } from '../models/sale.model';
import { STORE_INFO } from '../core/store-info';

/**
 * Renders a printable 80mm-thermal-style ticket from a SaleReceipt.
 * Used both right after checkout (POS) and when reprinting from Sales History,
 * so the layout only needs to be maintained in one place.
 */
@Component({
  selector: 'app-receipt-ticket',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './receipt-ticket.component.html'
})
export class ReceiptTicketComponent implements OnChanges {
  @Input({ required: true }) receipt!: SaleReceipt;

  ticket!: TicketData;

  ngOnChanges(): void {
    this.ticket = {
      ticketNumber: `NV${STORE_INFO.caja}-${this.receipt.movementId.toString().padStart(6, '0')}`,
      date: this.receipt.date,
      cajero: this.receipt.cajero,
      caja: STORE_INFO.caja,
      storeName: STORE_INFO.name,
      storeSubtitle: STORE_INFO.subtitle,
      storeAddress: STORE_INFO.address,
      storePhone: STORE_INFO.phone,
      items: this.receipt.items,
      total: this.receipt.total,
      payments: this.receipt.payments,
      totalReceived: this.receipt.totalReceived,
      change: this.receipt.change,
      isVoided: this.receipt.isVoided,
      voidedAt: this.receipt.voidedAt,
      voidReason: this.receipt.voidReason
    };
  }
}
