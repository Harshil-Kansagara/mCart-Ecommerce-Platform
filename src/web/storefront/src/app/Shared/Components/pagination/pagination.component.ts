import {
  Component,
  Input,
  Output,
  EventEmitter,
  OnChanges,
  SimpleChanges,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-pagination',
  imports: [CommonModule],
  templateUrl: './pagination.component.html',
  styleUrl: './pagination.component.scss',
})
export class PaginationComponent implements OnChanges {
  @Input() currentPage = 1;
  @Input() totalPages = 1;

  // Optional inputs to show "Items X to Y of Z total"
  @Input() totalItems = 0;
  @Input() pageSize = 20;

  @Output() pageChange = new EventEmitter<number>();

  pages = signal<(number | string)[]>([]);

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['currentPage'] || changes['totalPages']) {
      this.generatePages();
    }
  }

  onPageClick(page: number | string): void {
    if (
      typeof page === 'number' &&
      page >= 1 &&
      page <= this.totalPages &&
      page !== this.currentPage
    ) {
      this.pageChange.emit(page);
    }
  }

  private generatePages(): void {
    const total = this.totalPages;
    const current = this.currentPage;
    const delta = 2; // How many pages to show around current

    if (total <= 7) {
      // Show all pages if 7 or fewer
      this.pages.set(Array.from({ length: total }, (_, i) => i + 1));
      return;
    }

    const range: (number | string)[] = [];

    // Always show first page
    range.push(1);

    if (current > delta + 2) {
      range.push('...');
    }

    // Middle pages
    const start = Math.max(2, current - delta);
    const end = Math.min(total - 1, current + delta);

    for (let i = start; i <= end; i++) {
      range.push(i);
    }

    if (current < total - (delta + 1)) {
      range.push('...');
    }

    // Always show last page if > 1
    if (total > 1) {
      range.push(total);
    }

    this.pages.set(range);
  }

  get itemsText(): string {
    if (this.totalItems === 0) return '';
    const start = (this.currentPage - 1) * this.pageSize + 1;
    const end = Math.min(this.currentPage * this.pageSize, this.totalItems);
    return `Items ${start} to ${end} of ${this.totalItems} total`;
  }
}
