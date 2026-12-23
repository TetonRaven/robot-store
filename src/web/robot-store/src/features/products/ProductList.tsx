import './ProductList.css';
import { ProductCard } from './ProductCard';
import { useProducts } from './useProducts';

const SKELETON_COUNT = 4;

export function ProductList({ featured }: { featured?: boolean }) {
  const { products, loading, error, reload } = useProducts({ featured });

  if (loading) {
    return (
      <div role="status" aria-live="polite">
        <span className="visually-hidden">Loading products...</span>
        <ul className="product-grid" aria-hidden="true">
          {Array.from({ length: SKELETON_COUNT }, (_, index) => (
            <li key={index} className="product-card product-card--skeleton">
              <div className="product-card__media" />
              <div className="product-card__body">
                <div className="skeleton-line skeleton-line--wide" />
                <div className="skeleton-line skeleton-line--narrow" />
              </div>
            </li>
          ))}
        </ul>
      </div>
    );
  }

  if (error) {
    return (
      <div role="alert" className="product-message product-message--error">
        <p className="product-message__title">Unable to load products</p>
        <p className="product-message__detail">{error}</p>
        <button type="button" className="button button--secondary" onClick={reload}>
          Try again
        </button>
      </div>
    );
  }

  if (products.length === 0) {
    return (
      <div className="product-message">
        <p className="product-message__title">No products available</p>
        <p className="product-message__detail">Please check back soon.</p>
      </div>
    );
  }

  return (
    <ul className="product-grid">
      {products.map((product) => (
        <li key={product.id}>
          <ProductCard product={product} />
        </li>
      ))}
    </ul>
  );
}
