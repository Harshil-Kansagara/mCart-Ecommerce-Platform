import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { CartService } from '@core/services';

@Component({
  selector: 'app-cart',
  imports: [CommonModule, RouterLink],
  templateUrl: './cart.component.html',
  styleUrl: './cart.component.scss',
})
export class CartComponent {
  cartService = inject(CartService);

  removeItem(id: string) {
    this.cartService.removeFromCart(id);
  }

  updateQty(id: string, qty: number) {
    this.cartService.updateQuantity(id, qty);
  }
}
