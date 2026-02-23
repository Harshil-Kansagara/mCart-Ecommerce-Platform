import { Injectable } from '@angular/core';
import { BehaviorSubject } from 'rxjs';

/**
 * Holds the token-refresh mutex so the state is managed by Angular's DI
 * rather than as a module-level variable.
 *
 * Using a singleton service means:
 * - State is properly scoped/reset between tests
 * - No shared state leakage across test runs
 * - Follows Angular's DI pattern for shared synchronization primitives
 */
@Injectable({ providedIn: 'root' })
export class TokenRefreshService {
  isRefreshing = false;
  readonly refreshTokenSubject = new BehaviorSubject<string | null>(null);
}
