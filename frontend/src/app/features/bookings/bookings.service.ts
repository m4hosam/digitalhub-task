import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiResponse } from '../../core/api/api-response';
import { apiUrl } from '../../core/api/api-url';
import { unwrap } from '../../core/api/unwrap';
import { Booking, CreateBooking } from './booking.model';

@Injectable({ providedIn: 'root' })
export class BookingsService {
  private readonly http = inject(HttpClient);

  schedule(roomId: number, date: string): Observable<readonly Booking[]> {
    return this.http.get<ApiResponse<readonly Booking[]>>(apiUrl(`/rooms/${roomId}/bookings`), {
      params: { date },
    }).pipe(unwrap());
  }

  create(booking: CreateBooking): Observable<Booking> {
    return this.http.post<ApiResponse<Booking>>(apiUrl('/bookings'), booking).pipe(unwrap());
  }

  cancel(bookingId: number): Observable<null> {
    return this.http.delete<ApiResponse<null>>(apiUrl(`/bookings/${bookingId}`)).pipe(unwrap());
  }
}
