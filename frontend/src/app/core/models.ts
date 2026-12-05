export interface Supplier {
  code: string;
  name: string;
}

export interface SearchRequest {
  fromLocation: string;
  toLocation: string;
  fromDate: string;
  toDate: string;
  suppliers: string[];
}

export type SearchStatus = 'Running' | 'Completed' | 'TimedOut' | 'Cancelled';
export type SearchUpdateType = 'Started' | 'Price' | 'SupplierFailed' | 'Finished';
export type SupplierOutcome = 'Success' | 'Failed' | 'NoResponse';

export interface SearchUpdate {
  type: SearchUpdateType;
  searchId: string;
  totalSuppliers: number;
  responded: number;
  supplierCode?: string;
  supplierName?: string;
  price?: number;
  responseTimeMs?: number;
  error?: string;
  status: SearchStatus;
}

export interface HistoryFilter {
  startDate?: string;
  endDate?: string;
  suppliers?: string[];
  fromLocation?: string;
  toLocation?: string;
  includeFailed?: boolean;
  sortBy: HistorySortColumn;
  sortDirection: 'asc' | 'desc';
  page: number;
  pageSize: number;
}

export type HistorySortColumn = 'date' | 'route' | 'supplier' | 'price' | 'responseTime';

export interface HistoryRow {
  id: string;
  searchId: string;
  date: string;
  fromLocation: string;
  toLocation: string;
  travelFrom: string;
  travelTo: string;
  supplierCode: string;
  supplierName: string;
  price: number | null;
  responseTimeMs: number | null;
  outcome: SupplierOutcome;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}
