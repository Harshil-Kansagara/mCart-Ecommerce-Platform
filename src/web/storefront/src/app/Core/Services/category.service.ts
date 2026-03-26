import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { map } from 'rxjs';
import { ApiResponse, Category } from '@core/models';

@Injectable({ providedIn: 'root' })
export class CategoryService {
  private readonly http = inject(HttpClient);
  private readonly categoriesUrl = environment.apiUrls.categories;

  private readonly _categories = signal<Category[]>([]);
  private readonly _loading = signal(false);
  private _loaded = false;

  readonly categories = this._categories.asReadonly();
  readonly loading = this._loading.asReadonly();

  /** Fetches categories from the API once and caches them. */
  loadCategories(): void {
    if (this._loaded || this._loading()) return;

    this._loading.set(true);
    this.http
      .get<ApiResponse<Category[]>>(this.categoriesUrl)
      .pipe(map((res) => res.data))
      .subscribe({
        next: (data) => {
          this._categories.set(data);
          this._loaded = true;
          this._loading.set(false);
        },
        error: () => this._loading.set(false),
      });
  }
}
