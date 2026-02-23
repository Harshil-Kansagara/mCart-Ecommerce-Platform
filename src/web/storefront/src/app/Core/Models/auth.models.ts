export enum Gender {
  Male = 1,
  Female = 2,
  Other = 3,
}

export interface RegisterRequest {
  email: string;
  password: string;
  firstName: string;
  lastName: string;
  phone: string;
  gender: Gender;
}

export interface LoginRequest {
  email: string;
  password?: string;
  rememberMe?: boolean;
}

export interface LoginResponse {
  accessToken: string;
  user: CurrentUser | null;
}

/** Shape of the decoded JWT / user claims stored in-memory */
export interface CurrentUser {
  id: string;
  email: string;
  name: string;
  role: string;
}
