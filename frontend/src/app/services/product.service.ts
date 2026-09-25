import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { PagedResult, Product, ProductCreate, ProductUpdate } from '../models/product.model';

@Injectable({ providedIn: 'root' })
export class ProductService {
  private readonly apiUrl = `${environment.apiUrl}/products`;

  constructor(private http: HttpClient) {}

  getProducts(page = 1, pageSize = 10, search = '', includeInactive = false, category = ''): Observable<PagedResult<Product>> {
    let params = new HttpParams()
      .set('page', page)
      .set('pageSize', pageSize)
      .set('includeInactive', includeInactive);
    if (search) params = params.set('search', search);
    if (category) params = params.set('category', category);
    return this.http.get<PagedResult<Product>>(this.apiUrl, { params });
  }

  getCategories(): Observable<string[]> {
    return this.http.get<string[]>(`${this.apiUrl}/categories`);
  }

  getLowStock(top = 5): Observable<Product[]> {
    const params = new HttpParams().set('top', top);
    return this.http.get<Product[]>(`${this.apiUrl}/low-stock`, { params });
  }

  getExpiringSoon(days = 7): Observable<Product[]> {
    const params = new HttpParams().set('days', days);
    return this.http.get<Product[]>(`${this.apiUrl}/expiring-soon`, { params });
  }

  search(query: string): Observable<Product[]> {
    const params = new HttpParams().set('q', query);
    return this.http.get<Product[]>(`${this.apiUrl}/search`, { params });
  }

  createProduct(product: ProductCreate): Observable<Product> {
    return this.http.post<Product>(this.apiUrl, product);
  }

  updateProduct(id: number, product: ProductUpdate): Observable<Product> {
    return this.http.put<Product>(`${this.apiUrl}/${id}`, product);
  }

  deactivateProduct(id: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.apiUrl}/${id}`);
  }

  reactivateProduct(id: number): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.apiUrl}/${id}/reactivate`, {});
  }

  downloadInventoryExcel(): Observable<Blob> {
    return this.http.get(`${environment.apiUrl}/reports/inventory/excel`, { responseType: 'blob' });
  }
}
