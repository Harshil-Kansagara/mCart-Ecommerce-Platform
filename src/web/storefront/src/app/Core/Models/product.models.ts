/** Single product item from GET /api/v1/products */
export interface ProductSpec {
  k: string; // key e.g. "Color"
  v: string; // value e.g. "Pink"
}

export interface Product {
  id: string;
  sku: string;
  title: string;
  gender: string;
  price: number;
  thumbnailUrl: string;
  imageUrls: string[];
  specs: ProductSpec[];
  status: string;
  version: number;
}

/** Paginated products list returned inside ApiResponse.data */
export interface ProductList {
  items: Product[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
}

/** Query params sent to GET /api/v1/products */
export interface ProductQuery {
  SearchTerm?: string;
  Gender?: string;
  CategoryId?: string;
  MinPrice?: number;
  MaxPrice?: number;
  PageNumber?: number;
  PageSize?: number;
  SortBy?: string;
  Filters?: Record<string, string>;
}

export interface VariantSummary {
  id: string;
  sku: string;
  thumbnailUrl: string | null;
  displayValue: string;
}

export interface ProductDetailResponse {
  mainProduct: Product;
  availableVariants: VariantSummary[];
}
