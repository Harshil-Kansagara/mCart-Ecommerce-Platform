import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { CartService } from '../../Core/Services/cart.service';

@Component({
    selector: 'app-cart',
    imports: [CommonModule, RouterLink],
    templateUrl: './cart.component.html',
    styleUrl: './cart.component.scss'
})
export class CartComponent {
  cartService = inject(CartService);

  removeItem(id: number) {
    this.cartService.removeFromCart(id);
  }

  updateQty(id: number, qty: number) {
    this.cartService.updateQuantity(id, qty);
  }
}
