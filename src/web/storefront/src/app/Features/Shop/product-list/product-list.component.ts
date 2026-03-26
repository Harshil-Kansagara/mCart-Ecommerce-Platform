import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, ActivatedRoute } from '@angular/router';
import { ShopSidebarComponent } from '../Components/shop-sidebar/shop-sidebar.component';
import { PaginationComponent } from '../../../Shared/Components/pagination/pagination.component';
import { ProductCardComponent } from '../../../Shared/Components/product-card/product-card.component';
import { ProductService } from '@core/services';
import { environment } from 'src/environments/environment';

@Component({
  selector: 'app-product-list',
  imports: [
    CommonModule,
    RouterLink,
    ShopSidebarComponent,
    PaginationComponent,
    ProductCardComponent,
  ],
  templateUrl: './product-list.component.html',
  styleUrl: './product-list.component.scss',
})
export class ProductListComponent implements OnInit {
  public environment = environment;
  private readonly route = inject(ActivatedRoute);
  readonly productService = inject(ProductService);

  viewMode = signal<'grid' | 'list'>('grid');
  pageTitle = signal('All Products');

  pageSize = signal<number>(20);
  sortBy = signal<string>('default');

  ngOnInit(): void {
    // Re-fetch whenever query params change
    this.route.queryParamMap.subscribe((params) => {
      const gender = params.get('gender');
      this.pageTitle.set(
        gender
          ? gender.charAt(0).toUpperCase() + gender.slice(1) + "'s Collection"
          : 'All Products',
      );
      this.fetchProducts(1);
    });
  }

  setViewMode(mode: 'grid' | 'list'): void {
    this.viewMode.set(mode);
  }

  onSortChange(event: Event): void {
    const val = (event.target as HTMLSelectElement).value;
    this.sortBy.set(val);
    this.fetchProducts(1);
  }

  onSizeChange(event: Event): void {
    const val = Number((event.target as HTMLSelectElement).value);
    this.pageSize.set(val);
    this.fetchProducts(1);
  }

  onPageChange(page: number): void {
    this.fetchProducts(page);
  }

  private fetchProducts(page: number): void {
    const params = this.route.snapshot.queryParamMap;
    const gender = params.get('gender');
    const categoryId = params.get('category');
    const minPrice = params.get('minPrice');
    const maxPrice = params.get('maxPrice');
    const color = params.get('color');

    this.productService.loadProducts({
      Gender: gender
        ? gender.charAt(0).toUpperCase() + gender.slice(1)
        : undefined,
      CategoryId: categoryId ?? undefined,
      MinPrice: minPrice ? Number(minPrice) : undefined,
      MaxPrice: maxPrice ? Number(maxPrice) : undefined,
      Filters: color ? { Color: color } : undefined,
      PageNumber: page,
      PageSize: this.pageSize(),
      SortBy: this.sortBy() === 'default' ? undefined : this.sortBy(),
    });
  }
}
