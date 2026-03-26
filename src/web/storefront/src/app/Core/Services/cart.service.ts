import { Injectable, computed, effect, signal } from '@angular/core';
import { Product } from '@core/models';

export interface CartItem {
  product: Product;
  quantity: number;
}

@Injectable({ providedIn: 'root' })
export class CartService {
  private readonly _items = signal<CartItem[]>([]);

  // Public read-only views
  readonly items = this._items.asReadonly();
  readonly cartTotal = computed(() =>
    this._items().reduce(
      (total, item) => total + item.product.price * item.quantity,
      0,
    ),
  );
  readonly itemCount = computed(() =>
    this._items().reduce((count, item) => count + item.quantity, 0),
  );

  constructor() {
    this.loadCart();

    // Auto-persist any state change to localStorage
    effect(() => this.saveCart());
  }

  addToCart(product: Product, quantity: number = 1): void {
    this._items.update((items) => {
      const existing = items.find((i) => i.product.id === product.id);
      if (existing) {
        return items.map((i) =>
          i.product.id === product.id
            ? { ...i, quantity: i.quantity + quantity }
            : i,
        );
      }
      return [...items, { product, quantity }];
    });
  }

  removeFromCart(productId: string): void {
    this._items.update((items) =>
      items.filter((i) => i.product.id !== productId),
    );
  }

  updateQuantity(productId: string, quantity: number): void {
    if (quantity <= 0) {
      this.removeFromCart(productId);
      return;
    }
    this._items.update((items) =>
      items.map((i) => (i.product.id === productId ? { ...i, quantity } : i)),
    );
  }

  clearCart(): void {
    this._items.set([]);
  }

  private saveCart(): void {
    localStorage.setItem('cart', JSON.stringify(this._items()));
  }

  private loadCart(): void {
    try {
      const saved = localStorage.getItem('cart');
      if (saved) {
        this._items.set(JSON.parse(saved) as CartItem[]);
      }
    } catch {
      // Corrupted localStorage — start fresh
      localStorage.removeItem('cart');
    }
  }
}
