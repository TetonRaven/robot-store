import './App.css';
import { ProductList } from './features/products/ProductList';

function App() {
  return (
    <>
      <h1>Welcome to Robot Store</h1>
      <h2>Featured Robots</h2>
      <ProductList featured />
    </>
  )
}

export default App;
