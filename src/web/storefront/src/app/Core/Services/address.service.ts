import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { map, Observable, tap } from 'rxjs';
import { ToastrService } from 'ngx-toastr';
import { environment } from '../../../environments/environment';
import {
  Address,
  AddressForm,
  AddressLabel,
  ApiResponse,
  UpdateAddressRequest,
} from '@core/models';

@Injectable({ providedIn: 'root' })
export class AddressService {
  private readonly http = inject(HttpClient);
  private readonly toastr = inject(ToastrService);
  private readonly addressesUrl = `${environment.apiUrls.user}/addresses`;

  // ── Shared state signals ───────────────────────────────────────
  readonly addresses = signal<Address[]>([]);
  readonly isLoading = signal(false);
  readonly error = signal<string | null>(null);

  // ── API methods ────────────────────────────────────────────────

  /** Loads all addresses for the current user */
  loadAddresses(): Observable<Address[]> {
    this.isLoading.set(true);
    this.error.set(null);

    return this.http
      .get<ApiResponse<Address[]>>(this.addressesUrl, { withCredentials: true })
      .pipe(
        map((res) => res.data ?? []),
        tap({
          next: (data) => {
            this.addresses.set(data);
            this.isLoading.set(false);
          },
          error: () => {
            // errorInterceptor already shows the toastr
            this.isLoading.set(false);
          },
        }),
      );
  }

  /** Creates a new address and reloads the list from the server */
  addAddress(form: AddressForm): Observable<string> {
    return this.http
      .post<
        ApiResponse<string>
      >(this.addressesUrl, form, { withCredentials: true })
      .pipe(
        map((res) => res.data),
        tap({
          next: () => {
            this.loadAddresses().subscribe();
          },
          // error handled globally by errorInterceptor
        }),
      );
  }

  /** Updates an existing address via PUT /api/v1/me/addresses/{id} */
  updateAddress(payload: UpdateAddressRequest): Observable<boolean> {
    return this.http
      .put<
        ApiResponse<boolean>
      >(`${this.addressesUrl}/${payload.id}`, payload, { withCredentials: true })
      .pipe(
        map((res) => res.data),
        tap({
          next: (success) => {
            if (success) {
              this.toastr.success('Address updated successfully!', 'Success');
              this.loadAddresses().subscribe();
            }
            // success === false: errorInterceptor will show back-end message
          },
          // HTTP error: handled globally by errorInterceptor
        }),
      );
  }

  /** Removes an address by id (optimistic update, reverts on error) */
  deleteAddress(id: string): Observable<boolean> {
    const snapshot = this.addresses();
    // Optimistic remove
    this.addresses.update((list) => list.filter((a) => a.id !== id));

    return this.http
      .delete<
        ApiResponse<boolean>
      >(`${this.addressesUrl}/${id}`, { withCredentials: true })
      .pipe(
        map((res) => res.data),
        tap({
          next: (success) => {
            if (success) {
              this.toastr.success('Address deleted successfully!', 'Success');
            } else {
              // Revert optimistic remove; errorInterceptor shows the message
              this.addresses.set(snapshot);
            }
          },
          error: () => {
            // Revert optimistic remove; errorInterceptor shows the toastr
            this.addresses.set(snapshot);
          },
        }),
      );
  }

  /** Helper: display label as string */
  labelName(label: AddressLabel): string {
    return label === AddressLabel.Home ? 'Home' : 'Office';
  }
}
