import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, shareReplay } from 'rxjs';
import { environment } from '../../environments/environment';
import { Supplier } from './models';

@Injectable({ providedIn: 'root' })
export class SupplierService {
  private http = inject(HttpClient);

  private suppliers$ = this.http
    .get<Supplier[]>(`${environment.apiUrl}/api/suppliers`)
    .pipe(shareReplay(1));

  getAll(): Observable<Supplier[]> {
    return this.suppliers$;
  }
}
