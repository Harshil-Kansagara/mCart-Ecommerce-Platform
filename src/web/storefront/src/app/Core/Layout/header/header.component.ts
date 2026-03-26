import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AuthService, CartService, CategoryService } from '@core/services';

@Component({
  selector: 'app-header',
  imports: [CommonModule, RouterModule],
  templateUrl: './header.component.html',
  styleUrl: './header.component.scss',
})
export class HeaderComponent implements OnInit {
  cartService = inject(CartService);
  authService = inject(AuthService);
  categoryService = inject(CategoryService);

  currentUser = this.authService.currentUser;
  isLoginOpen = false;

  /** ID of the currently hovered top-level category (drives mega-menu visibility) */
  activeMenu = signal<string | null>(null);

  ngOnInit(): void {
    this.categoryService.loadCategories();
  }

  openMenu(id: string) {
    this.activeMenu.set(id);
  }
  closeMenu() {
    this.activeMenu.set(null);
  }

  toggleLogin() {
    this.isLoginOpen = !this.isLoginOpen;
  }

  onLogout() {
    this.authService.logout();
    this.isLoginOpen = false;
  }
}
