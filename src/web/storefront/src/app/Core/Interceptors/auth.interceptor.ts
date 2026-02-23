import {
  HttpInterceptorFn,
  HttpErrorResponse,
  HttpEvent,
  HttpRequest,
  HttpHandlerFn,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthService } from '../Services/auth.service';
import { TokenRefreshService } from '../Services/token-refresh.service';
import { catchError, switchMap, throwError, filter, take, Observable } from 'rxjs';

export const authInterceptor: HttpInterceptorFn = (req, next): Observable<HttpEvent<unknown>> => {
  const authService    = inject(AuthService);
  const refreshService = inject(TokenRefreshService);

  // Skip interceptor for auth endpoints to avoid infinite refresh loops
  if (req.url.includes('/auth/refresh-token')
    || req.url.includes('/auth/login')
    || req.url.includes('/auth/register')) {
    return next(req);
  }

  const token = authService.accessToken();
  const authReq = token ? addToken(req, token) : req;

  return next(authReq).pipe(
    catchError(error => {
      if (error instanceof HttpErrorResponse && error.status === 401) {
        return handle401Error(authReq, next, authService, refreshService);
      }
      return throwError(() => error);
    })
  );
};

function addToken(req: HttpRequest<unknown>, token: string): HttpRequest<unknown> {
  return req.clone({
    setHeaders: { Authorization: `Bearer ${token}` },
    withCredentials: true,
  });
}

function handle401Error(
  req: HttpRequest<unknown>,
  next: HttpHandlerFn,
  authService: AuthService,
  refreshService: TokenRefreshService,
): Observable<HttpEvent<unknown>> {

  if (!refreshService.isRefreshing) {
    refreshService.isRefreshing = true;
    refreshService.refreshTokenSubject.next(null);

    return authService.refreshToken().pipe(
      switchMap((response) => {
        refreshService.isRefreshing = false;
        const newToken = response.accessToken;
        refreshService.refreshTokenSubject.next(newToken);
        return next(addToken(req, newToken));
      }),
      catchError((err) => {
        refreshService.isRefreshing = false;
        authService.logout();
        return throwError(() => err);
      })
    );
  }

  // Queue concurrent requests — wait for the refresh to complete
  return refreshService.refreshTokenSubject.pipe(
    filter((token): token is string => token !== null),
    take(1),
    switchMap(token => next(addToken(req, token)))
  );
}
