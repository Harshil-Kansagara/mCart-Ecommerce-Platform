import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../Core/Services/auth.service';
import { Router, RouterModule, ActivatedRoute } from '@angular/router';
import { Gender } from '../../../Core/Models/auth.models';
import { ToastrService } from 'ngx-toastr';

@Component({
    selector: 'app-login',
    imports: [CommonModule, RouterModule],
    templateUrl: './login.component.html',
    styleUrl: './login.component.scss'
})
export class LoginComponent {
  authService = inject(AuthService);
  router = inject(Router);
  activatedRoute = inject(ActivatedRoute);
  toastr = inject(ToastrService);

  onLogin(email: string, pass: string, rememberMe: boolean) {
    if (email && pass) {
      this.authService.login({ email, password: pass, rememberMe }).subscribe({
        next: () => {
           // Smart Redirect
           const returnUrl = this.activatedRoute.snapshot.queryParams['returnUrl'] || '/';
           this.router.navigateByUrl(returnUrl);
        },
        error: (err) => {
          console.error('Login error', err);
          this.toastr.error('Login failed: ' + (err.error?.message || 'Server not reachable'), 'Login Error');
        }
      });
    }
  }

  onRegister(firstName: string, lastName: string, email: string, phone: string, pass: string, gender: string) {
    if (firstName && lastName && email && pass) {
      // Map gender string to Enum value
      const genderValue = Gender[gender as keyof typeof Gender] || Gender.Other;

      this.authService.register({
        firstName,
        lastName,
        email,
        phone,
        password: pass,
        gender: genderValue
      }).subscribe({
         next: () => {
            this.toastr.success('User is registered successfully', 'Registration Success');
            const returnUrl = this.activatedRoute.snapshot.queryParams['returnUrl'] || '/';
            this.router.navigateByUrl(returnUrl);
         },
         error: (err) => {
            console.error('Registration error', err);
            this.toastr.error('Registration failed: ' + (err.error?.message || 'Server not reachable'), 'Registration Error');
         }
      });
    } else {
      this.toastr.warning('Please fill in all required fields.', 'Validation Error');
    }
  }

  loginWithFacebook() {
    this.authService.loginWithSocial('facebook');
  }

  loginWithTwitter() {
    this.authService.loginWithSocial('twitter');
  }
}
