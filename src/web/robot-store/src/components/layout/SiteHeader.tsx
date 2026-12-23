import './SiteHeader.css';

export function SiteHeader() {
  return (
    <header className="site-header">
      <div className="container site-header__inner">
        <a href="#top" className="site-header__brand">
          <img src="/favicon.svg" alt="" width={32} height={32} />
          <span>Robot Store</span>
        </a>
        <nav aria-label="Primary">
          <ul className="site-header__nav">
            <li>
              <a href="#featured">Featured</a>
            </li>
          </ul>
        </nav>
      </div>
    </header>
  );
}
