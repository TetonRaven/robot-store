// @vitest-environment jsdom
import { renderHook, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { getProducts, type GetProductsOptions } from './productService';
import type { Product } from './types';
import { useProducts } from './useProducts';

vi.mock('./productService');

const getProductsMock = vi.mocked(getProducts);

afterEach(() => {
  vi.resetAllMocks();
});

// Mirrors fetch: the request stays pending until its signal is aborted, then rejects.
function pendingUntilAborted({ signal }: GetProductsOptions = {}): Promise<Product[]> {
  return new Promise((_, reject) => {
    signal?.addEventListener('abort', () => {
      reject(new DOMException('The operation was aborted.', 'AbortError'));
    });
  });
}

function signalOfCall(callIndex: number): AbortSignal | undefined {
  return getProductsMock.mock.calls[callIndex]?.[0]?.signal;
}

describe('useProducts', () => {
  it('cancels the in-flight request when the component unmounts', () => {
    getProductsMock.mockImplementation(pendingUntilAborted);

    const { unmount } = renderHook(() => useProducts());
    const signal = signalOfCall(0);
    expect(signal?.aborted).toBe(false);

    unmount();

    expect(signal?.aborted).toBe(true);
  });

  it('cancels the previous request and ignores its failure when the featured filter changes', async () => {
    const nonFeaturedProduct: Product = {
      id: 3,
      name: 'Workshop Arm',
      price: 499,
      imageUrl: null,
      isFeatured: false,
    };
    getProductsMock
      .mockImplementationOnce(pendingUntilAborted)
      .mockResolvedValueOnce([nonFeaturedProduct]);

    const { result, rerender } = renderHook(
      ({ featured }: { featured: boolean }) => useProducts({ featured }),
      { initialProps: { featured: true } },
    );
    rerender({ featured: false });

    expect(signalOfCall(0)?.aborted).toBe(true);
    expect(getProductsMock).toHaveBeenCalledTimes(2);
    expect(getProductsMock.mock.calls[1]?.[0]?.featured).toBe(false);
    expect(signalOfCall(1)?.aborted).toBe(false);
    await waitFor(() => {
      expect(result.current.loading).toBe(false);
    });
    expect(result.current.products).toEqual([nonFeaturedProduct]);
    expect(result.current.error).toBeNull();
  });
});
