import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { initializeConfig } from '../../config/env';
import { ApiError } from '../../services/apiClient';
import { getProducts } from './productService';

beforeEach(async () => {
  vi.stubGlobal(
    'fetch',
    vi.fn().mockResolvedValue(new Response(JSON.stringify({ apiBaseUrl: 'http://api.test/api/' }))),
  );
  await initializeConfig();
});

afterEach(() => {
  vi.unstubAllGlobals();
});

describe('getProducts', () => {
  it('requests /products from the configured base URL and returns the products', async () => {
    const products = [{ id: 1, name: 'Robot A', price: 100, imageUrl: 'http://img.test/a.png', isFeatured: true }];
    const fetchMock = vi.fn().mockResolvedValue(new Response(JSON.stringify(products)));
    vi.stubGlobal('fetch', fetchMock);

    await expect(getProducts()).resolves.toEqual(products);
    expect(fetchMock).toHaveBeenCalledWith('http://api.test/api/products', expect.anything());
  });

  it('adds the featured filter to the query string when provided', async () => {
    const fetchMock = vi.fn().mockResolvedValue(new Response(JSON.stringify([])));
    vi.stubGlobal('fetch', fetchMock);

    await getProducts({ featured: true });

    expect(fetchMock).toHaveBeenCalledWith('http://api.test/api/products?featured=true', expect.anything());
  });

  it('throws an ApiError when the response is not successful', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 500 })));

    await expect(getProducts()).rejects.toMatchObject({ name: 'ApiError', status: 500 });
    await expect(getProducts()).rejects.toBeInstanceOf(ApiError);
  });
});
