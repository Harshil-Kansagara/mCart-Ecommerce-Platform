import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ProductCardComponent } from '../../Shared/Components/product-card/product-card.component';
import { MockDataService } from '../../Shared/Services/mock-data.service';
import { Product } from '../../Shared/Models/product.model';
import { Observable } from 'rxjs';
import { HomeMockService, Testimonial, Brand, BlogPost } from './home-mock.service';


@Component({
    selector: 'app-home',
    imports: [CommonModule, ProductCardComponent],
    templateUrl: './home.component.html',
    styleUrl: './home.component.scss'
})
export class HomeComponent implements OnInit {
  products$!: Observable<Product[]>;
  featuredProducts$!: Observable<Product[]>;
  specialProducts$!: Observable<Product[]>;
  bestsellerProducts$!: Observable<Product[]>;
  
  testimonials$!: Observable<Testimonial[]>;
  brands$!: Observable<Brand[]>;
  posts$!: Observable<BlogPost[]>;

  constructor(
    private mockDataService: MockDataService,
    private homeMockService: HomeMockService
  ) {}

  ngOnInit(): void {
    this.products$ = this.mockDataService.getProducts();
    // For POC, we just reuse the same products or slice them
    this.featuredProducts$ = this.mockDataService.getProducts(); 
    this.specialProducts$ = this.mockDataService.getProducts();
    this.bestsellerProducts$ = this.mockDataService.getProducts();

    this.testimonials$ = this.homeMockService.getTestimonials();
    this.brands$ = this.homeMockService.getBrands();
    this.posts$ = this.homeMockService.getBlogPosts();
  }
}
