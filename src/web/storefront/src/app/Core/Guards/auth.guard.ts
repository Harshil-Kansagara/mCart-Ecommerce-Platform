import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../Services/auth.service';
import { map, catchError, of } from 'rxjs';

export const authGuard: CanActivateFn = (route, state) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (authService.isAuthenticated()) {
    return true;
  }

  // If not authenticated (no access token), try to refresh
  // This handles "Auto Login" on page refresh
  return authService.refreshToken().pipe(
    map(() => true), // Refresh success -> Allow access
    catchError(() => {
      // Refresh failed -> Redirect to login
      router.navigate(['/login'], { queryParams: { returnUrl: state.url }});
      return of(false);
    })
  );
};
