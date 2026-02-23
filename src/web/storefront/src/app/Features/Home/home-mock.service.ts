import { Injectable } from '@angular/core';
import { Observable, of } from 'rxjs';

export interface Testimonial {
  id: number;
  name: string;
  title: string;
  text: string;
  image: string;
  rating: number;
}

export interface Brand {
  id: number;
  name: string;
  image: string;
}

export interface BlogPost {
  id: number;
  title: string;
  excerpt: string;
  image: string;
  date: string;
  comments: number;
}

@Injectable({ providedIn: 'root' })
export class HomeMockService {

  getTestimonials(): Observable<Testimonial[]> {
    return of([
      { id: 1, name: 'Priya S.', title: 'Verified Buyer', text: 'Great quality products and super fast delivery!', image: 'assets/images/home-1/clients/1.jpg', rating: 5 },
      { id: 2, name: 'Rahul M.', title: 'Loyal Customer', text: 'Loved the variety. Will definitely shop again.', image: 'assets/images/home-1/clients/2.jpg', rating: 4 },
      { id: 3, name: 'Anjali K.', title: 'Verified Buyer', text: 'Good experience overall. Packaging was excellent.', image: 'assets/images/home-1/clients/3.jpg', rating: 4 },
    ]);
  }

  getBrands(): Observable<Brand[]> {
    return of([
      { id: 1, name: 'Nike',         image: 'assets/images/home-1/brands/1.png' },
      { id: 2, name: 'Adidas',       image: 'assets/images/home-1/brands/2.png' },
      { id: 3, name: 'Puma',         image: 'assets/images/home-1/brands/3.png' },
      { id: 4, name: 'Reebok',       image: 'assets/images/home-1/brands/4.png' },
      { id: 5, name: 'Under Armour', image: 'assets/images/home-1/brands/5.png' },
    ]);
  }

  getBlogPosts(): Observable<BlogPost[]> {
    return of([
      { id: 1, title: 'Top 10 Summer Fashion Trends', excerpt: 'Discover what\'s hot this season.', image: 'assets/images/home-1/news/1.jpg', date: '2025-05-01', comments: 4 },
      { id: 2, title: 'How to Style Denim',           excerpt: 'Timeless tips for every wardrobe.',  image: 'assets/images/home-1/news/2.jpg', date: '2025-04-20', comments: 2 },
      { id: 3, title: 'Best Running Shoes of 2025',   excerpt: 'A curated guide for every runner.',  image: 'assets/images/home-1/news/3.jpg', date: '2025-04-10', comments: 7 },
    ]);
  }
}
