import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ProductCardComponent } from '../../Shared/Components/product-card/product-card.component';
import { Observable } from 'rxjs';
import { ProductService } from '@core/services';
import { Product } from '@core/models';

@Component({
  selector: 'app-home',
  imports: [CommonModule, ProductCardComponent],
  templateUrl: './home.component.html',
  styleUrl: './home.component.scss',
})
export class HomeComponent implements OnInit {
  popularProducts$!: Observable<Product[]>;
  readonly productService = inject(ProductService);

  ngOnInit(): void {
    this.popularProducts$ = this.productService.getPopularProducts();
  }
}
