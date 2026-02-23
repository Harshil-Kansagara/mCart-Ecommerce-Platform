export interface Product {
    id: number;
    name: string;
    price: number;
    oldPrice?: number;
    imageUrl: string;
    badge?: string;
    rating?: number; // 1-5
    description?: string;
}
