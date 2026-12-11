import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { GalleryItem, CustomOrder, CustomOrderUpdate } from '../models/catalog.model';

@Injectable({ providedIn: 'root' })
export class CatalogService {
  private readonly apiUrl = `${environment.apiUrl}/catalog`;

  constructor(private http: HttpClient) {}

  // ---- Public (no auth required — used by the public catalog page) ----

  getGallery(): Observable<GalleryItem[]> {
    return this.http.get<GalleryItem[]>(`${this.apiUrl}/gallery`);
  }

  submitOrder(formData: FormData): Observable<{ message: string; orderId: number }> {
    return this.http.post<{ message: string; orderId: number }>(`${this.apiUrl}/orders`, formData);
  }

  // ---- Staff only ----

  getOrders(status?: string): Observable<CustomOrder[]> {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    return this.http.get<CustomOrder[]>(`${this.apiUrl}/orders`, { params });
  }

  getUpcomingOrders(days = 2): Observable<CustomOrder[]> {
    const params = new HttpParams().set('days', days);
    return this.http.get<CustomOrder[]>(`${this.apiUrl}/orders/upcoming`, { params });
  }

  updateOrder(id: number, update: CustomOrderUpdate): Observable<CustomOrder> {
    return this.http.put<CustomOrder>(`${this.apiUrl}/orders/${id}`, update);
  }

  addGalleryItem(formData: FormData): Observable<GalleryItem> {
    return this.http.post<GalleryItem>(`${this.apiUrl}/gallery`, formData);
  }

  deactivateGalleryItem(id: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.apiUrl}/gallery/${id}`);
  }
}
