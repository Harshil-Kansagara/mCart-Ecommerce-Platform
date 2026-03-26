import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, ActivatedRoute, RouterModule } from '@angular/router';
import { CategoryService } from '../../../../Core/Services/category.service';
import { ProductService } from '../../../../Core/Services/product.service';
import { Category } from '../../../../Core/Models/category.models';

@Component({
  selector: 'app-shop-sidebar',
  imports: [CommonModule, RouterModule],
  templateUrl: './shop-sidebar.component.html',
  styleUrl: './shop-sidebar.component.scss',
})
export class ShopSidebarComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  readonly categoryService = inject(CategoryService);
  private readonly productService = inject(ProductService);

  /** Dynamically extracted from currently loaded products */
  availableColors = computed(() => {
    const products = this.productService.products();
    const colors = new Set<string>();
    products.forEach((p) => {
      const colorSpec = p.specs?.find((s) => s.k.toLowerCase() === 'color');
      if (colorSpec) colors.add(colorSpec.v);
    });
    return Array.from(colors);
  });

  availableSizes = computed(() => {
    const products = this.productService.products();
    const sizes = new Set<string>();
    products.forEach((p) => {
      const sizeSpec = p.specs?.find((s) => s.k.toLowerCase() === 'size');
      if (sizeSpec) sizes.add(sizeSpec.v);
    });
    return Array.from(sizes);
  });

  minPrice = signal<number>(100);
  maxPrice = signal<number>(5000);

  /** Active color selected from sidebar */
  activeColor = signal<string | null>(null);

  onMinPriceChange(event: Event): void {
    const val = Number((event.target as HTMLInputElement).value);
    if (val <= this.maxPrice() - 100) {
      this.minPrice.set(val);
    } else {
      (event.target as HTMLInputElement).value = String(this.maxPrice() - 100);
    }
  }

  onMaxPriceChange(event: Event): void {
    const val = Number((event.target as HTMLInputElement).value);
    if (val >= this.minPrice() + 100) {
      this.maxPrice.set(val);
    } else {
      (event.target as HTMLInputElement).value = String(this.minPrice() + 100);
    }
  }

  onPriceSliderRelease(): void {
    this.applyPriceFilter();
  }

  get sliderFillStyle() {
    const min = this.minPrice();
    const max = this.maxPrice();
    const percent1 = ((min - 0) / 10000) * 100;
    const percent2 = ((max - 0) / 10000) * 100;
    return `linear-gradient(to right, #e0e0e0 ${percent1}%, #c0392b ${percent1}%, #c0392b ${percent2}%, #e0e0e0 ${percent2}%)`;
  }

  /** Slug of the currently active root category (e.g. 'men' or 'women') */
  activeGender = signal<string | null>(null);

  /** Active sub-category id selected from sidebar (e.g. 'men-apparel') */
  activeCategory = signal<string | null>(null);

  /** The root category node matching activeGender */
  rootCategory = computed<Category | null>(() => {
    const gender = this.activeGender();
    if (!gender) return null;
    return (
      this.categoryService.categories().find((c) => c.slug === gender) ?? null
    );
  });

  ngOnInit(): void {
    this.categoryService.loadCategories();

    // Sync signals from query params
    this.route.queryParamMap.subscribe((params) => {
      this.activeGender.set(params.get('gender'));
      this.activeCategory.set(params.get('category'));
      this.activeColor.set(params.get('color'));
      const min = params.get('minPrice');
      const max = params.get('maxPrice');
      if (min) this.minPrice.set(Number(min));
      if (max) this.maxPrice.set(Number(max));
    });
  }

  /** Navigate back to the "all categories" view */
  clearGender(): void {
    this.router.navigate(['/shop']);
  }

  /** Select a sub-category — updates the URL query param */
  selectCategory(cat: Category): void {
    this.router.navigate(['/shop'], {
      queryParams: { category: cat.id },
      queryParamsHandling: 'merge',
    });
  }

  selectColor(color: string): void {
    const current = this.activeColor();
    const newColor = current === color ? null : color;

    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { color: newColor },
      queryParamsHandling: 'merge',
    });
  }

  applyPriceFilter(): void {
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        minPrice: this.minPrice(),
        maxPrice: this.maxPrice(),
      },
      queryParamsHandling: 'merge',
    });
  }

  isActive(cat: Category): boolean {
    return this.activeCategory() === cat.id;
  }
}
