import './SiteFooter.css';

export function SiteFooter() {
  const year = new Date().getUTCFullYear();

  return (
    <footer className="site-footer">
      <div className="container site-footer__inner">
        <div className="site-footer__brand">
          <img src="/favicon.svg" alt="" width={24} height={24} />
          <span>Robot Store</span>
        </div>
        <p className="site-footer__copy">&copy; {year} Robot Store. All rights reserved.</p>
      </div>
    </footer>
  );
}
