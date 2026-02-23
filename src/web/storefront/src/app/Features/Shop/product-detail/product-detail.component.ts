import { Component, OnInit, signal, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { MockDataService } from '../../../Shared/Services/mock-data.service';
import { Product } from '../../../Shared/Models/product.model';
import { CartService } from '../../../Core/Services/cart.service';

@Component({
    selector: 'app-product-detail',
    imports: [CommonModule],
    templateUrl: './product-detail.component.html',
    styleUrl: './product-detail.component.scss'
})
export class ProductDetailComponent implements OnInit {
  product: Product | undefined;
  quantity = signal(1);
  private route = inject(ActivatedRoute);
  private mockDataService = inject(MockDataService);
  private cartService = inject(CartService);

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (id) {
      this.mockDataService.getProductById(id).subscribe(p => {
        this.product = p;
      });
    }
  }

  incrementQty(): void {
    this.quantity.update(q => q + 1);
  }

  decrementQty(): void {
    this.quantity.update(q => (q > 1 ? q - 1 : 1));
  }

  addToCart(): void {
    if (this.product) {
      this.cartService.addToCart(this.product, this.quantity());
      console.log(`Added to cart: ${this.product.name}, Qty: ${this.quantity()}`);
      // Optional: Show a notification or navigate to cart
      // alert('Added to cart!');
    }
  }
}
