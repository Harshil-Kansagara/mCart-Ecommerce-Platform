import { Component, OnInit, signal, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { Product, VariantSummary } from '@core/models';
import { ProductService, CartService } from '@core/services';
import { environment } from 'src/environments/environment';

@Component({
  selector: 'app-product-detail',
  imports: [CommonModule, RouterModule],
  templateUrl: './product-detail.component.html',
  styleUrl: './product-detail.component.scss',
})
export class ProductDetailComponent implements OnInit {
  public environment = environment;
  product = signal<Product | undefined>(undefined);
  variants = signal<VariantSummary[]>([]);
  quantity = signal(1);
  isLoading = signal(true);
  hasError = signal(false);

  private route = inject(ActivatedRoute);
  private productService = inject(ProductService);
  private cartService = inject(CartService);

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      const id = params.get('id');
      if (id) {
        this.loadProduct(id);
      }
    });
  }

  loadProduct(id: string): void {
    this.isLoading.set(true);
    this.hasError.set(false);
    this.productService.getProductById(id).subscribe({
      next: (res) => {
        this.product.set(res.mainProduct);
        this.variants.set(res.availableVariants || []);
        this.quantity.set(1); // reset qty when switching variants
        this.isLoading.set(false);
      },
      error: (err) => {
        console.error('Failed to load product detail', err);
        this.hasError.set(true);
        this.isLoading.set(false);
      },
    });
  }

  incrementQty(): void {
    this.quantity.update((q) => q + 1);
  }
  decrementQty(): void {
    this.quantity.update((q) => (q > 1 ? q - 1 : 1));
  }

  addToCart(): void {
    const p = this.product();
    if (p) {
      this.cartService.addToCart(p, this.quantity());
      console.log(`Added to cart: ${p.title}, Qty: ${this.quantity()}`);
    }
  }
}
