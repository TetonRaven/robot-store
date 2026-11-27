import { afterEach, describe, expect, it, vi } from 'vitest';
import { ApiError } from '../../services/apiClient';
import { getProducts } from './productService';

vi.hoisted(() => {
  vi.stubEnv('VITE_API_BASE_URL', 'http://api.test/api/');
});

afterEach(() => {
  vi.unstubAllGlobals();
});

describe('getProducts', () => {
  it('requests /products from the configured base URL and returns the products', async () => {
    const products = [{ id: 1, name: 'Robot A', price: 100 }];
    const fetchMock = vi.fn().mockResolvedValue(new Response(JSON.stringify(products)));
    vi.stubGlobal('fetch', fetchMock);

    await expect(getProducts()).resolves.toEqual(products);
    expect(fetchMock).toHaveBeenCalledWith('http://api.test/api/products', expect.anything());
  });

  it('throws an ApiError when the response is not successful', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 500 })));

    await expect(getProducts()).rejects.toMatchObject({ name: 'ApiError', status: 500 });
    await expect(getProducts()).rejects.toBeInstanceOf(ApiError);
  });
});
