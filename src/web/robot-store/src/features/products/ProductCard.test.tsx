// @vitest-environment jsdom
import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { ProductCard } from './ProductCard';
import type { Product } from './types';

function buildProduct(overrides: Partial<Product>): Product {
  return { id: 1, name: 'Test Robot', price: 1, imageUrl: null, isFeatured: false, ...overrides };
}

describe('ProductCard', () => {
  it('shows the product name and the price formatted as US dollars', () => {
    render(<ProductCard product={buildProduct({ name: 'Scout Mini', price: 1234.5 })} />);

    expect(screen.getByRole('heading', { name: 'Scout Mini' })).toBeTruthy();
    expect(screen.getByText('$1,234.50')).toBeTruthy();
  });

  it('shows the product image with the product name as alt text', () => {
    render(
      <ProductCard
        product={buildProduct({ name: 'Scout Mini', imageUrl: 'http://img.test/scout.png' })}
      />,
    );

    const image = screen.getByRole('img', { name: 'Scout Mini' });
    expect(image.getAttribute('src')).toBe('http://img.test/scout.png');
    expect(screen.queryByText('No image available')).toBeNull();
  });

  it('shows a placeholder when the product has no image URL', () => {
    render(<ProductCard product={buildProduct({ name: 'Scout Mini', imageUrl: null })} />);

    expect(screen.queryByRole('img')).toBeNull();
    expect(screen.getByText('No image available')).toBeTruthy();
  });

  it('shows a placeholder when the image URL is empty', () => {
    render(<ProductCard product={buildProduct({ name: 'Scout Mini', imageUrl: '' })} />);

    expect(screen.queryByRole('img')).toBeNull();
    expect(screen.getByText('No image available')).toBeTruthy();
  });

  it('replaces the image with a placeholder when the image fails to load', () => {
    render(
      <ProductCard
        product={buildProduct({ name: 'Rover Explorer', imageUrl: 'http://img.test/missing.png' })}
      />,
    );

    fireEvent.error(screen.getByRole('img', { name: 'Rover Explorer' }));

    expect(screen.queryByRole('img')).toBeNull();
    expect(screen.getByText('No image available')).toBeTruthy();
  });

  it('shows the Featured badge for a featured product', () => {
    render(<ProductCard product={buildProduct({ isFeatured: true })} />);

    expect(screen.getByText('Featured')).toBeTruthy();
  });

  it('does not show the Featured badge for a product that is not featured', () => {
    render(<ProductCard product={buildProduct({ isFeatured: false })} />);

    expect(screen.queryByText('Featured')).toBeNull();
  });
});
