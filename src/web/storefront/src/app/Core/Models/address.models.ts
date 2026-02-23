/** Address label enum (matches backend: Home=1, Office=2) */
export enum AddressLabel {
  Home   = 1,
  Office = 2,
}

/** Address entity returned by GET /api/v1/me/addresses */
export interface Address {
  id: string;
  label: AddressLabel;
  addressLine1: string;
  addressLine2?: string;
  city: string;
  state: string;
  postalCode: string;
  country: string;
  isDefault: boolean;
}

/** Payload for POST /api/v1/me/addresses */
export interface AddressForm {
  label:        AddressLabel;
  addressLine1: string;
  addressLine2: string | null;
  city:         string;
  state:        string;
  postalCode:   string;
  country:      string;
  isDefault:    boolean;
}

/** Payload for PUT /api/v1/me/addresses/{id} */
export interface UpdateAddressRequest extends AddressForm {
  id: string;
}
