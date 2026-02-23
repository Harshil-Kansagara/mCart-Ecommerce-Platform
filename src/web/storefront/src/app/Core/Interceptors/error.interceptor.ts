import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { ToastrService } from 'ngx-toastr';
import { catchError, throwError } from 'rxjs';

/**
 * Global HTTP error interceptor.
 *
 * Catches 4xx / 5xx responses, extracts the backend `message` field from the
 * ApiResponse envelope (if present), and fires a toastr error notification.
 *
 * 401 is intentionally skipped here — it is handled by authInterceptor which
 * attempts a token refresh before surfacing the error to the user.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const toastr = inject(ToastrService);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      // 401 is owned by authInterceptor — don't double-toast
      if (error.status === 401) {
        return throwError(() => error);
      }

      // Extract backend message from the ApiResponse envelope
      const backendMessage: string | null = error.error?.message ?? null;

      const userMessage = backendMessage || fallbackMessage(error.status);

      toastr.error(userMessage, httpStatusTitle(error.status));

      return throwError(() => error);
    })
  );
};

/** Human-readable title for common HTTP error codes */
function httpStatusTitle(status: number): string {
  switch (status) {
    case 400: return 'Bad Request';
    case 403: return 'Forbidden';
    case 404: return 'Not Found';
    case 409: return 'Conflict';
    case 500: return 'Server Error';
    default:  return 'Error';
  }
}

/** Fallback message when the backend body has no message */
function fallbackMessage(status: number): string {
  switch (status) {
    case 400: return 'The request was invalid. Please check your input.';
    case 403: return 'You do not have permission to perform this action.';
    case 404: return 'The requested resource was not found.';
    case 409: return 'A conflict occurred. The resource may already exist.';
    case 500: return 'An internal server error occurred. Please try again later.';
    default:  return 'Something went wrong. Please try again.';
  }
}
