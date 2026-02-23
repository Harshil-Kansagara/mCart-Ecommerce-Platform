/** Standard API envelope returned by every /me endpoint */
export interface ApiResponse<T> {
  success: boolean;
  data: T;
  message: string | null;
  traceId: string;
}
