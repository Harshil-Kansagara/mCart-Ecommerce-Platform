import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Observable } from 'rxjs';
import { RouterLink } from '@angular/router';
import { Product } from '@core/models';
import { ProductCardComponent } from '@shared/Components/product-card/product-card.component';
import { ProductService } from '@core/services';

@Component({
  selector: 'app-home',
  imports: [CommonModule, ProductCardComponent, RouterLink],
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
