import { Component, OnInit, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SaleService } from '../services/sale.service';
import { SaleHistoryItem, SaleReceipt } from '../models/sale.model';
import { ReceiptTicketComponent } from '../receipt-ticket/receipt-ticket.component';
import { ReportViewerModalComponent } from '../report-viewer-modal/report-viewer-modal.component';
import { downloadBlob } from '../core/file-download.util';
import { environment } from '../../environments/environment';

@Component({
  selector: 'app-sales-history',
  standalone: true,
  imports: [CommonModule, FormsModule, ReceiptTicketComponent, ReportViewerModalComponent],
  templateUrl: './sales-history.component.html'
})
export class SalesHistoryComponent implements OnInit {
  @ViewChild(ReportViewerModalComponent) reportViewer!: ReportViewerModalComponent;

  sales: SaleHistoryItem[] = [];
  totalCount = 0;
  page = 1;
  pageSize = 20;

  // Empty = show all dates
  filterDate = '';

  selectedReceipt: SaleReceipt | null = null;
  exporting = false;

  constructor(private saleService: SaleService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.saleService.getHistory(this.filterDate || undefined, this.page, this.pageSize).subscribe(res => {
      this.sales = res.items;
      this.totalCount = res.totalCount;
    });
  }

  onFilterChange(): void {
    this.page = 1;
    this.load();
  }

  totalPages(): number {
    return Math.max(1, Math.ceil(this.totalCount / this.pageSize));
  }

  goToPage(p: number): void {
    if (p < 1 || p > this.totalPages()) return;
    this.page = p;
    this.load();
  }

  viewReceipt(movementId: number): void {
    this.saleService.getReceipt(movementId).subscribe(receipt => this.selectedReceipt = receipt);
  }

  // Opens the formal PDF version (QuestPDF, via the existing movements/{id}/pdf
  // endpoint) in the reusable report viewer modal — separate from the styled
  // thermal-ticket reprint above, which is the quick on-screen/print view.
  viewPdf(movementId: number): void {
    this.reportViewer.open(
      `${environment.apiUrl}/reports/movements/${movementId}/pdf`,
      `Comprobante de venta #${movementId}`
    );
  }

  closeReceipt(): void {
    this.selectedReceipt = null;
  }

  printReceipt(): void {
    window.print();
  }

  // Exports the currently filtered date if one is set, otherwise the full history.
  exportExcel(): void {
    this.exporting = true;
    const date = this.filterDate || undefined;
    this.saleService.downloadSalesExcel(date, date).subscribe({
      next: (blob) => {
        this.exporting = false;
        const suffix = this.filterDate ? this.filterDate : 'completo';
        downloadBlob(blob, `HistorialVentas_${suffix}.xlsx`);
      },
      error: () => this.exporting = false
    });
  }
}
