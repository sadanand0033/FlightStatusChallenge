import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { FlightStatusService } from './services/flight-status.service';
import { FlightStatusResult } from './models/flight-status.model';

@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.css']
})
export class AppComponent {
  flightNumber = '';
  date = '';
  submitted = false;

  state: 'idle' | 'loading' | 'success' | 'error' = 'idle';
  result: FlightStatusResult | null = null;
  errorMessage = '';

  constructor(private svc: FlightStatusService) {}

  search(): void {
    this.submitted = true;

    if (!this.flightNumber.trim() || !this.date) {
      this.state = 'idle';
      this.result = null;
      this.errorMessage = '';
      return;
    }

    this.state = 'loading';
    this.result = null;
    this.errorMessage = '';

    this.svc.lookup(this.flightNumber.trim().toUpperCase(), this.date).subscribe({
      next: (res) => {
        this.result = res;
        this.state = 'success';
      },
      error: (err) => {
        this.errorMessage =
          err?.error?.error ?? 'An unexpected error occurred. Please try again.';
        this.state = 'error';
      }
    });
  }

  get showFlightRequired(): boolean {
    return this.submitted && !this.flightNumber.trim();
  }

  get showDateRequired(): boolean {
    return this.submitted && !this.date;
  }

  get statusClass(): string {
    switch (this.result?.unifiedStatus) {
      case 'OnTime':    return 'status-ontime';
      case 'Delayed':   return 'status-delayed';
      case 'Cancelled': return 'status-cancelled';
      case 'Diverted':  return 'status-diverted';
      default:          return 'status-unknown';
    }
  }

  formatUtc(value?: string): string {
    if (!value) return '—';
    return new Date(value).toLocaleTimeString('en-GB', {
      hour: '2-digit', minute: '2-digit', timeZone: 'UTC'
    }) + ' UTC';
  }
}
