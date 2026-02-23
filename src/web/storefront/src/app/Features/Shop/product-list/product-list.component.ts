import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MockDataService } from '../../../Shared/Services/mock-data.service';
import { Product } from '../../../Shared/Models/product.model';
import { ShopSidebarComponent } from '../Components/shop-sidebar/shop-sidebar.component';
import { PaginationComponent } from '../../../Shared/Components/pagination/pagination.component';
import { ProductCardComponent } from '../../../Shared/Components/product-card/product-card.component';

@Component({
    selector: 'app-product-list',
    imports: [
        CommonModule,
        RouterLink,
        ShopSidebarComponent,
        PaginationComponent,
        ProductCardComponent
    ],
    templateUrl: './product-list.component.html',
    styleUrl: './product-list.component.scss' // Assuming this exists or is generated
})
export class ProductListComponent implements OnInit {
  products: Product[] = [];
  viewMode = signal<'grid' | 'list'>('grid');

  constructor(private mockDataService: MockDataService) {}

  ngOnInit(): void {
    this.mockDataService.getProductsByCategory('all').subscribe(data => {
      this.products = data;
    });
  }

  setViewMode(mode: 'grid' | 'list'): void {
    this.viewMode.set(mode);
  }

  onPageChange(page: number): void {
    console.log('Page changed to:', page);
    // Logic to fetch next page data would go here
  }
}
