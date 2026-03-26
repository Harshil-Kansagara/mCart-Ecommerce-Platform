import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { Product } from '@core/models';

@Component({
  selector: 'app-product-card',
  imports: [CommonModule, RouterModule],
  templateUrl: './product-card.component.html',
  styleUrl: './product-card.component.scss',
})
export class ProductCardComponent {
  @Input() product!: Product;

  /** Pull the "Color" spec value for display */
  get colorSpec(): string | undefined {
    return this.product?.specs?.find((s) => s.k === 'Color')?.v;
  }

  /** Pull the "Type" spec value to show as a badge */
  get typeSpec(): string | undefined {
    return this.product?.specs?.find((s) => s.k === 'Type')?.v;
  }
}
