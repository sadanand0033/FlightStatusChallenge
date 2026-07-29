import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { FlightStatusResult } from '../models/flight-status.model';

@Injectable({ providedIn: 'root' })
export class FlightStatusService {
  private apiBase = 'https://localhost:7260/flights/status';

  constructor(private http: HttpClient) {}

  lookup(flightNumber: string, date: string): Observable<FlightStatusResult> {
    const params = new HttpParams()
      .set('flightNumber', flightNumber)
      .set('date', date);
    return this.http.get<FlightStatusResult>(this.apiBase, { params });
  }
}
