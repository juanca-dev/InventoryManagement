import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

/**
 * Thin, generic wrapper for fetching any report (PDF or Excel) as a Blob.
 * No manual header handling needed here — AuthInterceptor already attaches the
 * JWT Bearer token to every HttpClient request, blob or not, so this stays a
 * one-liner instead of duplicating that logic per report type.
 */
@Injectable({ providedIn: 'root' })
export class ReportService {
  constructor(private http: HttpClient) {}

  getBlob(url: string): Observable<Blob> {
    return this.http.get(url, { responseType: 'blob' });
  }
}
