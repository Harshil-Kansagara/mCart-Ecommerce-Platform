import { Component, OnInit, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../../Core/Services/auth.service';
import { ToastrService } from 'ngx-toastr';

/**
 * Landing page for the OAuth social login callback.
 * The backend redirects here as: /auth-callback#token=<JWT>
 * This component reads the hash fragment, stores the token, and redirects home.
 */
@Component({
  selector: 'app-auth-callback',
  standalone: true,
  template: `
    <div style="display:flex;align-items:center;justify-content:center;height:100vh;font-family:sans-serif;color:#555;">
      <p>Signing you in&hellip;</p>
    </div>
  `
})
export class AuthCallbackComponent implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toastr = inject(ToastrService);

  ngOnInit(): void {
    const handled = this.authService.handleExternalLoginCallback();
    if (handled) {
      this.toastr.success('Logged in successfully!', 'Welcome');
      this.router.navigateByUrl('/');
    } else {
      this.toastr.error('Social login failed. Please try again.', 'Login Error');
      this.router.navigateByUrl('/login');
    }
  }
}
