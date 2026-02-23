import { Gender } from './auth.models';

export interface UserProfile {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  phone: string | null;
  gender: Gender;
  status: string;
  createdAt: string;
}

/** Payload for PUT /api/v1/me */
export interface UpdateProfileRequest {
  firstName: string;
  lastName: string;
  phone: string | null;
  gender: Gender;
}
