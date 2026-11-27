import { apiGet } from '../../services/apiClient';
import type { Product } from './types';

export function getProducts(signal?: AbortSignal): Promise<Product[]> {
  return apiGet<Product[]>('/products', signal);
}
