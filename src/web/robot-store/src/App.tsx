import './App.css';
import { SiteFooter } from './components/layout/SiteFooter';
import { SiteHeader } from './components/layout/SiteHeader';
import { ProductList } from './features/products/ProductList';

function App() {
  return (
    <>
      <a href="#main" className="skip-link">Skip to content</a>
      <SiteHeader />
      <main id="main">
        <section id="top" className="hero">
          <div className="container hero__inner">
            <p className="hero__eyebrow">The future, delivered</p>
            <h1 className="hero__title">Welcome to Robot Store</h1>
            <p className="hero__lead">
              Discover robots built to help around the home, the workshop, and beyond.
            </p>
            <div className="hero__actions">
              <a href="#featured" className="button button--primary">Shop featured robots</a>
            </div>
          </div>
        </section>

        <section id="featured" className="section" aria-labelledby="featured-heading">
          <div className="container">
            <header className="section__header">
              <h2 id="featured-heading" className="section__title">Featured Robots</h2>
              <p className="section__subtitle">Hand-picked favorites from our catalog.</p>
            </header>
            <ProductList featured />
          </div>
        </section>
      </main>
      <SiteFooter />
    </>
  );
}

export default App;
