import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Subscription } from 'rxjs';
import { SearchService } from '../../core/search.service';
import { SupplierService } from '../../core/supplier.service';
import { SearchStatus, SearchUpdate, Supplier } from '../../core/models';
import { readableError } from '../../core/errors';
import { SupplierPickerComponent } from '../../shared/supplier-picker/supplier-picker.component';
import { dateRangeValidator, toIsoDate } from '../../shared/date-utils';

interface PriceRow {
  supplierCode: string;
  supplierName: string;
  price: number;
  responseTimeMs: number;
}

type ViewState = 'idle' | 'connecting' | SearchStatus | 'error';

export const ROW_HEIGHT = 56;

@Component({
  selector: 'app-search-page',
  imports: [ReactiveFormsModule, DecimalPipe, SupplierPickerComponent],
  templateUrl: './search-page.component.html',
  styleUrl: './search-page.component.scss',
})
export class SearchPageComponent implements OnInit {
  private searchService = inject(SearchService);
  private supplierService = inject(SupplierService);
  private destroyRef = inject(DestroyRef);
  private fb = inject(FormBuilder);

  readonly rowHeight = ROW_HEIGHT;

  suppliers = signal<Supplier[]>([]);
  selectedSuppliers = signal<string[]>([]);

  results = signal<PriceRow[]>([]);
  failures = signal<{ name: string; error: string }[]>([]);
  state = signal<ViewState>('idle');
  responded = signal(0);
  total = signal(0);
  error = signal<string | null>(null);

  isRunning = computed(() => this.state() === 'Running' || this.state() === 'connecting');

  statusText = computed(() => {
    switch (this.state()) {
      case 'connecting': return 'Connecting...';
      case 'Running': return `${this.responded()} of ${this.total()} suppliers responded`;
      case 'Completed': return `Completed - all ${this.total()} suppliers responded`;
      case 'TimedOut': return `Timed out - ${this.responded()} of ${this.total()} suppliers responded`;
      case 'Cancelled': return `Cancelled - ${this.responded()} of ${this.total()} suppliers responded`;
      default: return '';
    }
  });

  form = this.fb.nonNullable.group(
    {
      fromLocation: ['', [Validators.required, Validators.maxLength(100)]],
      toLocation: ['', [Validators.required, Validators.maxLength(100)]],
      fromDate: [toIsoDate(new Date()), Validators.required],
      toDate: [toIsoDate(addDays(new Date(), 7)), Validators.required],
    },
    { validators: dateRangeValidator('fromDate', 'toDate') },
  );

  private activeSearch?: Subscription;
  // bumped on every new search, so late events from an older one get ignored
  private searchToken = 0;

  ngOnInit(): void {
    this.supplierService.getAll().subscribe({
      next: list => {
        this.suppliers.set(list);
        this.selectedSuppliers.set(list.map(s => s.code));
      },
      error: err => this.error.set(readableError(err)),
    });

    this.destroyRef.onDestroy(() => this.activeSearch?.unsubscribe());
  }

  search(): void {
    if (this.form.invalid || this.selectedSuppliers().length === 0) {
      this.form.markAllAsTouched();
      return;
    }

    this.activeSearch?.unsubscribe();
    const token = ++this.searchToken;

    this.results.set([]);
    this.failures.set([]);
    this.responded.set(0);
    this.total.set(this.selectedSuppliers().length);
    this.error.set(null);
    this.state.set('connecting');

    const value = this.form.getRawValue();
    this.activeSearch = this.searchService
      .search({ ...value, suppliers: this.selectedSuppliers() })
      .subscribe({
        next: update => {
          if (token === this.searchToken) this.apply(update);
        },
        error: err => {
          if (token !== this.searchToken) return;
          this.state.set('error');
          this.error.set(readableError(err));
        },
      });
  }

  stop(): void {
    if (!this.isRunning()) return;
    this.searchToken++;
    this.activeSearch?.unsubscribe();
    this.state.set('Cancelled');
  }

  private apply(update: SearchUpdate): void {
    this.total.set(update.totalSuppliers);
    this.responded.set(update.responded);

    switch (update.type) {
      case 'Started':
        this.state.set('Running');
        break;
      case 'Price':
        this.insertSorted({
          supplierCode: update.supplierCode!,
          supplierName: update.supplierName!,
          price: update.price!,
          responseTimeMs: update.responseTimeMs!,
        });
        break;
      case 'SupplierFailed':
        this.failures.update(list => [...list, { name: update.supplierName!, error: update.error ?? 'Failed' }]);
        break;
      case 'Finished':
        this.state.set(update.status);
        break;
    }
  }

  private insertSorted(row: PriceRow): void {
    this.results.update(list => {
      const next = list.filter(r => r.supplierCode !== row.supplierCode);
      const idx = next.findIndex(r => r.price > row.price);
      next.splice(idx === -1 ? next.length : idx, 0, row);
      return next;
    });
  }
}

function addDays(date: Date, days: number): Date {
  const d = new Date(date);
  d.setDate(d.getDate() + days);
  return d;
}
