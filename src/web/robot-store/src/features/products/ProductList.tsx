import { useProducts } from './useProducts';

const currency = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });

export function ProductList({ featured }: { featured?: boolean }) {
  const { products, loading, error, reload } = useProducts({ featured });

  if (loading) return <p>Loading products...</p>;

  if (error) {
    return (
      <div role="alert">
        <p>Unable to load products: {error}</p>
        <button type="button" onClick={reload}>Retry</button>
      </div>
    );
  }

  if (products.length === 0) return <p>No products available.</p>;

  return (
    <ul>
      {products.map((product) => (
        <li key={product.id}>
          {product.imageUrl && (
            <img src={product.imageUrl} alt={product.name} width={120} height={120} />
          )}
          <div>{product.name} - {currency.format(product.price)}</div>
        </li>
      ))}
    </ul>
  );
}
