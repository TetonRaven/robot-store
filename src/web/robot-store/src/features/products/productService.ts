import { apiGet } from '../../services/apiClient';
import type { Product } from './types';

export interface GetProductsOptions {
  featured?: boolean;
  signal?: AbortSignal;
}

export function getProducts({ featured, signal }: GetProductsOptions = {}): Promise<Product[]> {
  const query = featured === undefined ? '' : `?featured=${String(featured)}`;
  return apiGet<Product[]>(`/products${query}`, signal);
}
