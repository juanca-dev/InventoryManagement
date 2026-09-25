import { Component, ElementRef, OnDestroy, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { ReportService } from '../services/report.service';
import { downloadBlob } from '../core/file-download.util';

/**
 * Reusable "report viewer" modal: embeds a PDF (fetched as a JWT-authenticated
 * blob, since a plain <iframe src="/api/..."> can't carry an Authorization
 * header) inside a toolbar with Print / Export Excel / Close, like the report
 * viewers in most ERPs.
 *
 * Usage from a parent component:
 *   @ViewChild(ReportViewerModalComponent) viewer!: ReportViewerModalComponent;
 *   this.viewer.open(`${environment.apiUrl}/reports/movements/${id}/pdf`, `Ticket #${id}`);
 *
 * excelUrl is optional — pass it only when there's a matching Excel export for
 * what's being viewed; the button simply doesn't render otherwise.
 */
@Component({
  selector: 'app-report-viewer-modal',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './report-viewer-modal.component.html'
})
export class ReportViewerModalComponent implements OnDestroy {
  @ViewChild('pdfFrame') pdfFrame?: ElementRef<HTMLIFrameElement>;

  visible = false;
  loading = false;
  errorMessage = '';
  title = '';
  safePdfUrl: SafeResourceUrl | null = null;

  private objectUrl: string | null = null;
  private pdfUrl = '';
  private excelUrl: string | null = null;
  private excelFilename = 'reporte.xlsx';

  get hasExcel(): boolean {
    return !!this.excelUrl;
  }

  constructor(private reportService: ReportService, private sanitizer: DomSanitizer) {}

  open(pdfUrl: string, title: string, excelUrl?: string, excelFilename?: string): void {
    this.title = title;
    this.pdfUrl = pdfUrl;
    this.excelUrl = excelUrl ?? null;
    this.excelFilename = excelFilename ?? 'reporte.xlsx';
    this.errorMessage = '';
    this.visible = true;
    this.loadPdf();
  }

  private loadPdf(): void {
    this.loading = true;
    this.reportService.getBlob(this.pdfUrl).subscribe({
      next: (blob) => {
        this.revokeObjectUrl();
        this.objectUrl = URL.createObjectURL(blob);
        this.safePdfUrl = this.sanitizer.bypassSecurityTrustResourceUrl(this.objectUrl);
        this.loading = false;
      },
      error: () => {
        this.loading = false;
        this.errorMessage = 'No se pudo cargar el reporte. Intenta de nuevo.';
      }
    });
  }

  // Prints just the embedded PDF (via the iframe's own window), not the app shell behind it.
  print(): void {
    const win = this.pdfFrame?.nativeElement.contentWindow;
    if (win) {
      win.focus();
      win.print();
    }
  }

  exportExcel(): void {
    if (!this.excelUrl) return;
    this.reportService.getBlob(this.excelUrl).subscribe(blob => downloadBlob(blob, this.excelFilename));
  }

  close(): void {
    this.visible = false;
    this.revokeObjectUrl();
    this.safePdfUrl = null;
  }

  // Blob URLs aren't garbage-collected automatically — revoke explicitly so
  // repeated opens don't leak memory over a long POS shift.
  private revokeObjectUrl(): void {
    if (this.objectUrl) {
      URL.revokeObjectURL(this.objectUrl);
      this.objectUrl = null;
    }
  }

  ngOnDestroy(): void {
    this.revokeObjectUrl();
  }
}
