export interface Product {
  id: number;
  code: string;
  name: string;
  minimumStock: number;
  currentStock: number;
  price: number;
  costPrice?: number | null;
  status: 'Available' | 'OutOfStock';
  isActive: boolean;
  category: string;
  expirationDate: string | null; // ISO date (yyyy-MM-dd), or null if not perishable
}

export interface ProductCreate {
  code: string;
  name: string;
  minimumStock: number;
  currentStock: number;
  price: number;
  costPrice?: number | null;
  category: string;
  expirationDate: string | null;
}

export interface ProductUpdate {
  name: string;
  minimumStock: number;
  currentStock: number;
  price: number;
  costPrice?: number | null;
  category: string;
  expirationDate: string | null;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

// A fixed, practical starting list for a minimarket. The dropdown always includes
// whatever categories already exist in the database too (fetched from the API),
// so this is just a sensible baseline, not a hard limit.
export const DEFAULT_CATEGORIES = [
  'Abarrotes', 'Bebidas', 'Snacks', 'Limpieza', 'Panadería y lácteos', 'Otros'
];
