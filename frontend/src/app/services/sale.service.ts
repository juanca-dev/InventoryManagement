import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { DailySummary, ProductSalesReport, SaleCreate, SaleHistoryItem, SaleReceipt } from '../models/sale.model';
import { PagedResult } from '../models/product.model';

@Injectable({ providedIn: 'root' })
export class SaleService {
  private readonly apiUrl = `${environment.apiUrl}/sales`;

  constructor(private http: HttpClient) {}

  createSale(sale: SaleCreate): Observable<SaleReceipt> {
    return this.http.post<SaleReceipt>(this.apiUrl, sale);
  }

  getHistory(date?: string, page = 1, pageSize = 20): Observable<PagedResult<SaleHistoryItem>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (date) params = params.set('date', date);
    return this.http.get<PagedResult<SaleHistoryItem>>(`${this.apiUrl}/history`, { params });
  }

  getReceipt(id: number): Observable<SaleReceipt> {
    return this.http.get<SaleReceipt>(`${this.apiUrl}/${id}`);
  }

  voidSale(id: number, reason: string): Observable<{ message: string; movementId: number; voidedAt: string; voidReason: string }> {
    return this.http.post<{ message: string; movementId: number; voidedAt: string; voidReason: string }>(
      `${this.apiUrl}/${id}/void`,
      { reason }
    );
  }

  getDailySummary(date?: string): Observable<DailySummary> {
    let params = new HttpParams();
    if (date) params = params.set('date', date);
    return this.http.get<DailySummary>(`${this.apiUrl}/daily-summary`, { params });
  }

  getTopProducts(startDate?: string, endDate?: string, top = 10, order: 'desc' | 'asc' = 'desc'): Observable<ProductSalesReport[]> {
    let params = new HttpParams().set('top', top).set('order', order);
    if (startDate) params = params.set('startDate', startDate);
    if (endDate) params = params.set('endDate', endDate);
    return this.http.get<ProductSalesReport[]>(`${this.apiUrl}/top-products`, { params });
  }

  downloadSalesExcel(startDate?: string, endDate?: string): Observable<Blob> {
    let params = new HttpParams();
    if (startDate) params = params.set('startDate', startDate);
    if (endDate) params = params.set('endDate', endDate);
    return this.http.get(`${environment.apiUrl}/reports/sales/excel`, { params, responseType: 'blob' });
  }
}
