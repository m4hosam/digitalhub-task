import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiResponse } from '../../core/api/api-response';
import { apiUrl } from '../../core/api/api-url';
import { unwrap } from '../../core/api/unwrap';
import { Room } from './room.model';

@Injectable({ providedIn: 'root' })
export class RoomsService {
  private readonly http = inject(HttpClient);

  list(): Observable<readonly Room[]> {
    return this.http.get<ApiResponse<readonly Room[]>>(apiUrl('/rooms')).pipe(unwrap());
  }
}
