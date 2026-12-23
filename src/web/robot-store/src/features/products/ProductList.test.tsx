// @vitest-environment jsdom
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ProductList } from './ProductList';
import { getProducts } from './productService';
import type { Product } from './types';

vi.mock('./productService');

const getProductsMock = vi.mocked(getProducts);

afterEach(() => {
  vi.resetAllMocks();
});

function buildProduct(overrides: Partial<Product>): Product {
  return { id: 1, name: 'Test Robot', price: 1, imageUrl: null, isFeatured: false, ...overrides };
}

describe('ProductList', () => {
  it('shows a loading message while products are being fetched', () => {
    getProductsMock.mockReturnValue(new Promise<Product[]>(() => undefined));

    render(<ProductList />);

    expect(screen.getByRole('status').textContent).toContain('Loading products...');
  });

  it('shows a card for each product once loaded', async () => {
    getProductsMock.mockResolvedValue([
      buildProduct({ id: 1, name: 'Scout Mini' }),
      buildProduct({ id: 2, name: 'Nimbus Drone' }),
    ]);

    render(<ProductList />);

    expect(await screen.findByRole('heading', { name: 'Scout Mini' })).toBeTruthy();
    expect(screen.getByRole('heading', { name: 'Nimbus Drone' })).toBeTruthy();
    expect(screen.getAllByRole('article')).toHaveLength(2);
    expect(screen.queryByRole('status')).toBeNull();
  });

  it('requests featured products when the featured filter is set', async () => {
    getProductsMock.mockResolvedValue([]);

    render(<ProductList featured />);

    await screen.findByText('No products available');
    expect(getProductsMock).toHaveBeenCalledTimes(1);
    expect(getProductsMock.mock.calls[0]?.[0]?.featured).toBe(true);
  });

  it('shows an empty-state message when there are no products', async () => {
    getProductsMock.mockResolvedValue([]);

    render(<ProductList />);

    expect(await screen.findByText('No products available')).toBeTruthy();
    expect(screen.queryByRole('article')).toBeNull();
  });

  it('shows the error message when loading fails', async () => {
    getProductsMock.mockRejectedValue(new Error('Network down'));

    render(<ProductList />);

    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toContain('Unable to load products');
    expect(alert.textContent).toContain('Network down');
  });

  it('shows a generic error message when loading fails with a non-Error value', async () => {
    getProductsMock.mockRejectedValue('unexpected');

    render(<ProductList />);

    expect((await screen.findByRole('alert')).textContent).toContain('Failed to load products.');
  });

  it('fetches again and shows the products when Try again is clicked after a failure', async () => {
    const user = userEvent.setup();
    getProductsMock
      .mockRejectedValueOnce(new Error('Network down'))
      .mockResolvedValueOnce([buildProduct({ id: 1, name: 'Scout Mini' })]);

    render(<ProductList />);
    await user.click(await screen.findByRole('button', { name: 'Try again' }));

    expect(await screen.findByRole('heading', { name: 'Scout Mini' })).toBeTruthy();
    expect(screen.queryByRole('alert')).toBeNull();
    expect(getProductsMock).toHaveBeenCalledTimes(2);
  });
});
