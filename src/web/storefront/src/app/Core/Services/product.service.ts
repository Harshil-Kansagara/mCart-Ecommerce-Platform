import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { map } from 'rxjs';
import {
  ApiResponse,
  Product,
  ProductDetailResponse,
  ProductList,
  ProductQuery,
} from '@core/models';

@Injectable({ providedIn: 'root' })
export class ProductService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiUrls.products;

  readonly products = signal<Product[]>([]);
  readonly loading = signal(false);
  readonly totalCount = signal(0);
  readonly totalPages = signal(0);
  readonly currentPage = signal(1);

  loadProducts(query: ProductQuery = {}): void {
    this.loading.set(true);

    let params = new HttpParams();
    if (query.SearchTerm) params = params.set('SearchTerm', query.SearchTerm);
    if (query.Gender) params = params.set('Gender', query.Gender);
    if (query.CategoryId) params = params.set('CategoryId', query.CategoryId);
    if (query.MinPrice != null)
      params = params.set('MinPrice', String(query.MinPrice));
    if (query.MaxPrice != null)
      params = params.set('MaxPrice', String(query.MaxPrice));
    if (query.PageNumber)
      params = params.set('PageNumber', String(query.PageNumber));
    if (query.PageSize) params = params.set('PageSize', String(query.PageSize));
    if (query.SortBy) params = params.set('SortBy', query.SortBy);

    if (query.Filters) {
      Object.keys(query.Filters).forEach((key) => {
        params = params.append(`Filters[${key}]`, query.Filters![key]);
      });
    }

    this.http
      .get<ApiResponse<ProductList>>(this.baseUrl, { params })
      .pipe(map((res) => res.data))
      .subscribe({
        next: (data) => {
          this.products.set(data.items);
          this.totalCount.set(data.totalCount);
          this.totalPages.set(data.totalPages);
          this.currentPage.set(data.pageNumber);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });
  }

  getProductById(id: string) {
    return this.http
      .get<ApiResponse<ProductDetailResponse>>(`${this.baseUrl}/${id}`)
      .pipe(map((res) => res.data));
  }

  getPopularProducts() {
    return this.http
      .get<ApiResponse<ProductList>>(`${this.baseUrl}/popular`)
      .pipe(
        map((res) => {
          if (!res.data) return [];
          return Array.isArray(res.data) ? res.data : res.data.items || [];
        }),
      );
  }
}
