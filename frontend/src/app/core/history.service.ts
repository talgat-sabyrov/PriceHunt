import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { HistoryFilter, HistoryRow, PagedResult } from './models';

@Injectable({ providedIn: 'root' })
export class HistoryService {
  private http = inject(HttpClient);

  get(filter: HistoryFilter): Observable<PagedResult<HistoryRow>> {
    let params = new HttpParams()
      .set('sortBy', filter.sortBy)
      .set('sortDirection', filter.sortDirection)
      .set('page', filter.page)
      .set('pageSize', filter.pageSize)
      .set('includeFailed', !!filter.includeFailed);

    if (filter.startDate) params = params.set('startDate', filter.startDate);
    if (filter.endDate) params = params.set('endDate', filter.endDate);
    if (filter.fromLocation?.trim()) params = params.set('fromLocation', filter.fromLocation.trim());
    if (filter.toLocation?.trim()) params = params.set('toLocation', filter.toLocation.trim());
    filter.suppliers?.forEach(s => (params = params.append('suppliers', s)));

    return this.http.get<PagedResult<HistoryRow>>(`${environment.apiUrl}/api/history`, { params });
  }
}
