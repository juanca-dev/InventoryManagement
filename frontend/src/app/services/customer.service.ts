import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { Customer, CustomerCreate, CustomerPaymentCreate, CustomerTransaction } from '../models/customer.model';

@Injectable({ providedIn: 'root' })
export class CustomerService {
  private readonly apiUrl = `${environment.apiUrl}/customers`;

  constructor(private http: HttpClient) {}

  getCustomers(search = '', includeInactive = false): Observable<Customer[]> {
    let params = new HttpParams().set('includeInactive', includeInactive);
    if (search) params = params.set('search', search);
    return this.http.get<Customer[]>(this.apiUrl, { params });
  }

  createCustomer(customer: CustomerCreate): Observable<Customer> {
    return this.http.post<Customer>(this.apiUrl, customer);
  }

  getTransactions(customerId: number): Observable<CustomerTransaction[]> {
    return this.http.get<CustomerTransaction[]>(`${this.apiUrl}/${customerId}/transactions`);
  }

  registerPayment(customerId: number, payment: CustomerPaymentCreate): Observable<Customer> {
    return this.http.post<Customer>(`${this.apiUrl}/${customerId}/payments`, payment);
  }

  deactivateCustomer(customerId: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.apiUrl}/${customerId}`);
  }

  downloadStatementPdf(customerId: number): Observable<Blob> {
    return this.http.get(`${this.apiUrl}/${customerId}/statement/pdf`, { responseType: 'blob' });
  }
}
