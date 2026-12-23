import { useState } from 'react';
import type { Product } from './types';

const currency = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });

export function ProductCard({ product }: { product: Product }) {
  const [imageFailed, setImageFailed] = useState(false);
  const imageUrl = imageFailed ? null : product.imageUrl;

  return (
    <article className="product-card">
      <div className="product-card__media">
        {imageUrl ? (
          <img
            src={imageUrl}
            alt={product.name}
            className="product-card__image"
            loading="lazy"
            width={400}
            height={400}
            onError={() => {
              setImageFailed(true);
            }}
          />
        ) : (
          <ImagePlaceholder />
        )}
        {product.isFeatured && <span className="product-card__badge">Featured</span>}
      </div>
      <div className="product-card__body">
        <h3 className="product-card__name">{product.name}</h3>
        <p className="product-card__price">{currency.format(product.price)}</p>
      </div>
    </article>
  );
}

function ImagePlaceholder() {
  return (
    <div className="product-card__placeholder">
      <svg viewBox="0 0 64 64" aria-hidden="true" focusable="false">
        <path d="M32 10v10" stroke="currentColor" strokeWidth="3" strokeLinecap="round" />
        <circle cx="32" cy="9" r="4" fill="currentColor" />
        <rect x="14" y="20" width="36" height="28" rx="8" fill="none" stroke="currentColor" strokeWidth="3" />
        <circle cx="25" cy="33" r="3.5" fill="currentColor" />
        <circle cx="39" cy="33" r="3.5" fill="currentColor" />
        <path d="M26 41h12" stroke="currentColor" strokeWidth="3" strokeLinecap="round" />
      </svg>
      <span className="visually-hidden">No image available</span>
    </div>
  );
}
