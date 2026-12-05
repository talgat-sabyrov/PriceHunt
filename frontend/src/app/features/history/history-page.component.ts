import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { HistoryService } from '../../core/history.service';
import { SupplierService } from '../../core/supplier.service';
import { HistoryFilter, HistoryRow, HistorySortColumn, Supplier } from '../../core/models';
import { readableError } from '../../core/errors';
import { SupplierPickerComponent } from '../../shared/supplier-picker/supplier-picker.component';
import { dateRangeValidator, toIsoDate } from '../../shared/date-utils';

@Component({
  selector: 'app-history-page',
  imports: [ReactiveFormsModule, DatePipe, DecimalPipe, SupplierPickerComponent],
  templateUrl: './history-page.component.html',
  styleUrl: './history-page.component.scss',
})
export class HistoryPageComponent implements OnInit {
  private historyService = inject(HistoryService);
  private supplierService = inject(SupplierService);
  private fb = inject(FormBuilder);

  readonly columns: { key: HistorySortColumn; label: string }[] = [
    { key: 'date', label: 'Date' },
    { key: 'route', label: 'Route' },
    { key: 'supplier', label: 'Supplier' },
    { key: 'price', label: 'Price' },
    { key: 'responseTime', label: 'Response time' },
  ];
  readonly pageSizes = [10, 20, 50];

  suppliers = signal<Supplier[]>([]);
  selectedSuppliers = signal<string[]>([]);

  rows = signal<HistoryRow[]>([]);
  totalCount = signal(0);
  loading = signal(false);
  error = signal<string | null>(null);

  sortBy = signal<HistorySortColumn>('date');
  sortDirection = signal<'asc' | 'desc'>('desc');
  page = signal(1);
  pageSize = signal(20);

  totalPages = computed(() => Math.max(1, Math.ceil(this.totalCount() / this.pageSize())));
  pageNumbers = computed(() => visiblePages(this.page(), this.totalPages()));

  filters = this.fb.nonNullable.group(
    {
      startDate: toIsoDate(daysAgo(30)),
      endDate: toIsoDate(new Date()),
      fromLocation: '',
      toLocation: '',
      includeFailed: false,
    },
    { validators: dateRangeValidator('startDate', 'endDate') },
  );

  private appliedFilters = this.filters.getRawValue();
  private appliedSuppliers: string[] = [];

  ngOnInit(): void {
    this.supplierService.getAll().subscribe({
      next: list => {
        this.suppliers.set(list);
        this.selectedSuppliers.set(list.map(s => s.code));
      },
      error: err => this.error.set(readableError(err)),
    });
    this.load();
  }

  apply(): void {
    if (this.filters.invalid) return;
    this.appliedFilters = this.filters.getRawValue();
    this.appliedSuppliers = this.selectedSuppliers();
    this.page.set(1);
    this.load();
  }

  reset(): void {
    this.filters.reset();
    this.selectedSuppliers.set(this.suppliers().map(s => s.code));
    this.apply();
  }

  sort(column: HistorySortColumn): void {
    if (this.sortBy() === column) {
      this.sortDirection.update(d => (d === 'asc' ? 'desc' : 'asc'));
    } else {
      this.sortBy.set(column);
      this.sortDirection.set(column === 'date' ? 'desc' : 'asc');
    }
    this.page.set(1);
    this.load();
  }

  goTo(page: number): void {
    if (page < 1 || page > this.totalPages() || page === this.page()) return;
    this.page.set(page);
    this.load();
  }

  changePageSize(size: string): void {
    this.pageSize.set(Number(size));
    this.page.set(1);
    this.load();
  }

  sortIcon(column: HistorySortColumn): string {
    if (this.sortBy() !== column) return '';
    return this.sortDirection() === 'asc' ? '▲' : '▼';
  }

  private load(): void {
    const f = this.appliedFilters;
    // when everything is ticked there's no point sending the list
    const allTicked = this.appliedSuppliers.length === 0 || this.appliedSuppliers.length === this.suppliers().length;

    const filter: HistoryFilter = {
      startDate: f.startDate || undefined,
      endDate: f.endDate || undefined,
      fromLocation: f.fromLocation,
      toLocation: f.toLocation,
      includeFailed: f.includeFailed,
      suppliers: allTicked ? undefined : this.appliedSuppliers,
      sortBy: this.sortBy(),
      sortDirection: this.sortDirection(),
      page: this.page(),
      pageSize: this.pageSize(),
    };

    this.loading.set(true);
    this.error.set(null);

    this.historyService.get(filter).subscribe({
      next: result => {
        this.rows.set(result.items);
        this.totalCount.set(result.totalCount);
        this.loading.set(false);
      },
      error: err => {
        this.error.set(readableError(err));
        this.loading.set(false);
      },
    });
  }
}

function daysAgo(days: number): Date {
  const d = new Date();
  d.setDate(d.getDate() - days);
  return d;
}

function visiblePages(current: number, total: number): number[] {
  const start = Math.max(1, Math.min(current - 2, total - 4));
  const end = Math.min(total, start + 4);
  return Array.from({ length: end - start + 1 }, (_, i) => start + i);
}
