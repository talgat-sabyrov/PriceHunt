import { Component, computed, input, model } from '@angular/core';
import { Supplier } from '../../core/models';

@Component({
  selector: 'app-supplier-picker',
  templateUrl: './supplier-picker.component.html',
  styleUrl: './supplier-picker.component.scss',
})
export class SupplierPickerComponent {
  suppliers = input.required<Supplier[]>();
  selected = model<string[]>([]);
  disabled = input(false);

  allSelected = computed(() => {
    const all = this.suppliers();
    return all.length > 0 && all.every(s => this.selected().includes(s.code));
  });

  isSelected(code: string): boolean {
    return this.selected().includes(code);
  }

  toggle(code: string): void {
    const current = this.selected();
    this.selected.set(current.includes(code) ? current.filter(c => c !== code) : [...current, code]);
  }

  toggleAll(): void {
    this.selected.set(this.allSelected() ? [] : this.suppliers().map(s => s.code));
  }
}
