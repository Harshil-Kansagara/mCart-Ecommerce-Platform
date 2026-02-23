import { Injectable } from '@angular/core';
import { Product } from '../Models/product.model';
import { Observable, of } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class MockDataService {

  constructor() { }

  getProducts(): Observable<Product[]> {
    return of(this.getDummyProducts());
  }

  getProductsByCategory(category: string): Observable<Product[]> {
    // For now, return the same dummy data or specific subset
    return of(this.getDummyProducts());
  }

  getProductById(id: number): Observable<Product | undefined> {
    const product = this.getDummyProducts().find(p => p.id === id);
    return of(product);
  }

  private getDummyProducts(): Product[] {
    return [
      { id: 1, name: 'Pure Cotton Shirt', price: 900, oldPrice: 950, imageUrl: 'images/products/thumbs/1.jpg', badge: 'NEW' },
      { id: 2, name: 'Velvet Sweater', price: 700, imageUrl: 'images/products/thumbs/2.jpg', badge: '-50%' },
      { id: 3, name: 'Winter Jacket', price: 1200, imageUrl: 'images/products/thumbs/3.jpg' },
      { id: 4, name: 'Leather Bag', price: 350, imageUrl: 'images/products/thumbs/4.jpg' },
      { id: 5, name: 'Casual Jeans', price: 450, imageUrl: 'images/products/thumbs/5.jpg' },
      { id: 6, name: 'Summer Dress', price: 550, oldPrice: 600, imageUrl: 'images/products/thumbs/6.jpg' },
      { id: 7, name: 'Sports Shoes', price: 300, imageUrl: 'images/products/thumbs/7.jpg' },
      { id: 8, name: 'Watch', price: 2500, imageUrl: 'images/products/thumbs/8.jpg' },
    ];
  }

}
