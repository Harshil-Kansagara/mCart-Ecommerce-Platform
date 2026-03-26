export interface Category {
  id: string;
  name: string;
  slug: string;
  path: string;
  level: number;
  children: Category[];
}
