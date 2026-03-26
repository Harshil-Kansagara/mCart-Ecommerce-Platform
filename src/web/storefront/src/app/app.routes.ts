import { Routes } from '@angular/router';
import { MainLayoutComponent } from './Core/Layout/main-layout/main-layout.component';
import { authGuard } from './Core/Guards/auth.guard';
import { AuthCallbackComponent } from './Features/Auth/Callback/auth-callback.component';

export const routes: Routes = [
  // OAuth social login callback — outside the main layout shell
  { path: 'auth-callback', component: AuthCallbackComponent },

  {
    path: '',
    component: MainLayoutComponent,
    children: [
      { path: '', redirectTo: 'home', pathMatch: 'full' },
      {
        path: 'home',
        loadComponent: () =>
          import('./Features/Home/home.component').then((m) => m.HomeComponent),
      },
      {
        path: 'shop',
        loadComponent: () =>
          import('./Features/Shop/product-list/product-list.component').then(
            (m) => m.ProductListComponent,
          ),
      },
      {
        path: 'product/:id',
        loadComponent: () =>
          import('./Features/Shop/product-detail/product-detail.component').then(
            (m) => m.ProductDetailComponent,
          ),
      },
      {
        path: 'cart',
        loadComponent: () =>
          import('./Features/Cart/cart.component').then((m) => m.CartComponent),
      },
      {
        path: 'checkout',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./Features/Checkout/checkout.component').then(
            (m) => m.CheckoutComponent,
          ),
      },
      {
        path: 'profile',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./Features/Profile/profile.component').then(
            (m) => m.ProfileComponent,
          ),
      },
      {
        path: 'profile/addresses',
        canActivate: [authGuard],
        loadComponent: () =>
          import('./Features/Addresses/addresses.component').then(
            (m) => m.AddressesComponent,
          ),
      },
      {
        path: 'login',
        loadComponent: () =>
          import('./Features/Auth/login/login.component').then(
            (m) => m.LoginComponent,
          ),
      },
    ],
  },

  { path: '**', redirectTo: 'home' },
];
