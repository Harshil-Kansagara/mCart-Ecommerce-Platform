import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { UserProfile, UpdateProfileRequest } from '../Models/user.models';
import { ApiResponse } from '../Models/api.models';

/**
 * UserService – manages current user profile data.
 *
 * Calls GET /api/v1/me and caches the result in a signal so components
 * can react to data changes without re-fetching.
 */
@Injectable({ providedIn: 'root' })
export class UserService {
  private readonly http = inject(HttpClient);
  private readonly meUrl = environment.apiUrls.user; // '/api/v1/me'

  /** Cached profile signal – null until first fetch */
  readonly profile   = signal<UserProfile | null>(null);
  readonly isLoading = signal(false);

  /**
   * Fetches the current user profile from GET /api/v1/me.
   * Caches the result in the `profile` signal.
   * Returns the Observable so the caller can subscribe and react.
   */
  getMe(): Observable<UserProfile> {
    this.isLoading.set(true);

    return this.http
      .get<ApiResponse<UserProfile>>(this.meUrl, { withCredentials: true })
      .pipe(
        map(res => res.data),
        tap({
          next: (data) => {
            this.profile.set(data);
            this.isLoading.set(false);
          },
          error: () => {
            // errorInterceptor shows the toastr; just reset loading state
            this.isLoading.set(false);
          }
        })
      );
  }

  /** Clears the cached profile (call on logout) */
  clearProfile(): void {
    this.profile.set(null);
  }

  /**
   * Sends updated profile data via PUT /api/v1/me.
   * On success, patches the cached profile signal so the UI updates instantly.
   * HTTP errors are handled globally by errorInterceptor.
   */
  updateProfile(payload: UpdateProfileRequest): Observable<boolean> {
    return this.http
      .put<ApiResponse<boolean>>(this.meUrl, payload, { withCredentials: true })
      .pipe(
        map(res => res.data),
        tap({
          next: (success) => {
            if (success) {
              const current = this.profile();
              if (current) {
                this.profile.set({
                  ...current,
                  firstName: payload.firstName,
                  lastName:  payload.lastName,
                  phone:     payload.phone,
                  gender:    payload.gender,
                });
              }
            }
          }
          // error handled globally by errorInterceptor
        })
      );
  }
}
