import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { MovementCreate, MovementSummary } from '../models/movement.model';

@Injectable({ providedIn: 'root' })
export class MovementService {
  private readonly apiUrl = `${environment.apiUrl}/movements`;

  constructor(private http: HttpClient) {}

  createMovement(movement: MovementCreate): Observable<{ message: string; movementId: number }> {
    return this.http.post<{ message: string; movementId: number }>(this.apiUrl, movement);
  }

  getSummary(startDate?: string, endDate?: string): Observable<MovementSummary[]> {
    let params = new HttpParams();
    if (startDate) params = params.set('startDate', startDate);
    if (endDate) params = params.set('endDate', endDate);
    return this.http.get<MovementSummary[]>(`${this.apiUrl}/summary`, { params });
  }

  downloadMovementPdf(id: number): Observable<Blob> {
    return this.http.get(`${environment.apiUrl}/reports/movements/${id}/pdf`, { responseType: 'blob' });
  }

  downloadMovementsExcel(startDate: string, endDate: string): Observable<Blob> {
    const params = new HttpParams().set('startDate', startDate).set('endDate', endDate);
    return this.http.get(`${environment.apiUrl}/reports/movements/excel`, { params, responseType: 'blob' });
  }
}
