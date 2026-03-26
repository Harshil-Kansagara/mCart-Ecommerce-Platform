import { Injectable, inject, signal, computed } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';

import { Router } from '@angular/router';
import { environment } from '../../../environments/environment';
import { tap, Observable, retry, timer, throwError } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { jwtDecode } from 'jwt-decode';
import {
  LoginRequest,
  RegisterRequest,
  LoginResponse,
  CurrentUser,
} from '../Models/auth.models';

import { UserService } from './user.service';

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly userService = inject(UserService);

  // In-memory state
  private readonly accessTokenSignal = signal<string | null>(null);
  private readonly currentUserSignal = signal<CurrentUser | null>(null);

  // Computed values
  isAuthenticated = computed(() => !!this.currentUserSignal());
  accessToken = this.accessTokenSignal.asReadonly();
  currentUser = this.currentUserSignal.asReadonly();

  // URLs from environment
  private readonly authUrl = environment.apiUrls.auth;
  private readonly userUrl = environment.apiUrls.user;

  constructor() {
    // Note: session restoration is handled by APP_INITIALIZER in app.config.ts
  }

  /**
   * Called once at app startup by APP_INITIALIZER.
   * Silently attempts to restore the access token from
   * the HttpOnly refresh-token cookie.  Always resolves
   * (never rejects) so a stale/absent cookie doesn't
   * break the bootstrap.
   */
  initializeAuth(): Promise<void> {
    return new Promise<void>((resolve) => {
      // Already authenticated (e.g. fast-refresh in dev)
      if (this.isAuthenticated()) {
        resolve();
        return;
      }

      if (!localStorage.getItem('has_session')) {
        resolve();
        return;
      }

      this.refreshToken().subscribe({
        next: () => resolve(), // token restored → auth state set
        error: () => resolve(), // no valid cookie → stay anonymous
      });
    });
  }

  setAccessToken(token: string | null) {
    this.accessTokenSignal.set(token);
  }

  loginWithSocial(provider: 'facebook' | 'twitter') {
    // Backend does a Redirect(oauthProviderUrl), so we use window.location.href
    // to let the browser follow the full redirect chain automatically.
    window.location.href = `${this.authUrl}/external-login/${provider}`;
  }

  /**
   * Called when the backend redirects back to /auth-callback#token=<JWT>.
   * Reads the hash fragment, processes the token, then navigates to home (or returnUrl).
   * @returns true if a token was found and handled, false otherwise.
   */
  handleExternalLoginCallback(): boolean {
    const hash = window.location.hash;
    if (!hash.startsWith('#token=')) {
      return false;
    }
    const token = hash.substring('#token='.length);
    if (!token) {
      return false;
    }
    this.handleAuthSuccess({ accessToken: token, user: null });
    // Clean up the hash from the URL so it's not bookmarkable/shareable
    window.history.replaceState(null, '', window.location.pathname);
    return true;
  }

  login(credentials: LoginRequest) {
    return this.http
      .post<LoginResponse>(`${this.authUrl}/login`, credentials, {
        withCredentials: true,
      })
      .pipe(
        tap((response) => {
          this.handleAuthSuccess(response);
        }),
      );
  }

  register(userData: RegisterRequest) {
    return this.http
      .post<LoginResponse>(`${this.authUrl}/register`, userData, {
        withCredentials: true,
      })
      .pipe(
        tap((response) => {
          this.handleAuthSuccess(response);
        }),
      );
  }

  logout() {
    // Revoke refresh token on server
    this.http
      .post(`${this.authUrl}/logout`, {}, { withCredentials: true })
      .subscribe({
        next: () => this.doLogoutCleanup(),
        error: () => this.doLogoutCleanup(),
      });
  }

  refreshToken(): Observable<LoginResponse> {
    const token =
      this.accessTokenSignal() ?? sessionStorage.getItem('access_token');
    const headers = new HttpHeaders(
      token ? { Authorization: `Bearer ${token}` } : {},
    );

    return this.http
      .post<LoginResponse>(
        `${this.authUrl}/refresh-token`,
        {},
        { withCredentials: true, headers },
      )
      .pipe(
        retry({
          count: 3,
          delay: (error, retryCount) => {
            if (
              error instanceof HttpErrorResponse &&
              (error.status === 401 ||
                error.status === 403 ||
                error.status === 400)
            ) {
              return throwError(() => error);
            }
            const delayMs = Math.pow(2, retryCount - 1) * 1000;
            console.log(
              `[AuthService] Refresh failed. Retrying in ${delayMs}ms... (Attempt ${retryCount})`,
            );
            return timer(delayMs);
          },
        }),
        tap((response) => {
          this.handleAuthSuccess(response);
        }),
      );
  }

  private doLogoutCleanup() {
    this.accessTokenSignal.set(null);
    this.currentUserSignal.set(null);
    sessionStorage.removeItem('access_token');
    localStorage.removeItem('has_session');
    this.userService.clearProfile();
    this.router.navigate(['/login']);
  }

  private handleAuthSuccess(response: LoginResponse) {
    if (response.accessToken) {
      this.accessTokenSignal.set(response.accessToken);
      sessionStorage.setItem('access_token', response.accessToken);
      localStorage.setItem('has_session', 'true');

      // Decode token to get user details
      try {
        const decodedToken: any = jwtDecode(response.accessToken);
        const user: CurrentUser = {
          id: decodedToken.nameid || decodedToken.sub || '',
          email: decodedToken.email || decodedToken.unique_name || '',
          name:
            decodedToken.given_name ||
            decodedToken.name ||
            decodedToken.unique_name ||
            '',
          role: decodedToken.role || '',
        };
        this.currentUserSignal.set(user);
      } catch (e) {
        console.error('Failed to decode token', e);
        this.currentUserSignal.set(null);
      }
    }

    // We expect the Refresh Token to be set in a cookie by the server
  }
}
