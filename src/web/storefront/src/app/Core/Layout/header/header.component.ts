import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { CartService } from '../../Services/cart.service';
import { AuthService } from '../../Services/auth.service';

@Component({
    selector: 'app-header',
    imports: [CommonModule, RouterModule],
    templateUrl: './header.component.html',
    styleUrl: './header.component.scss'
})
export class HeaderComponent {
  cartService = inject(CartService);
  authService = inject(AuthService);
  currentUser = this.authService.currentUser;
  isLoginOpen = false;

  toggleLogin() {
    this.isLoginOpen = !this.isLoginOpen;
  }


  onLogout() {
    this.authService.logout();
    this.isLoginOpen = false; // Close on logout
  }
}
