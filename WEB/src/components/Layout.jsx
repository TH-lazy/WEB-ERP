import { useState } from 'react';
import Sidebar from './Sidebar';
import Header from './Header';
import { useAppearance } from '../context/AppearanceContext';
import './Layout.css';

function Layout({ children }) {
  const { preferences, resolvedAccent } = useAppearance();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);

  return (
    <div
      className={`layout-container erp-shell ${preferences.sidebarCollapsed ? 'is-collapsed' : ''}`}
      data-shell="admin"
      data-theme={preferences.adminTheme}
      data-accent={resolvedAccent}
      data-density={preferences.density}
    >
      {mobileMenuOpen && (
        <div
          className="erp-mobile-backdrop"
          onClick={() => setMobileMenuOpen(false)}
          aria-hidden="true"
        />
      )}
      <Sidebar mobileOpen={mobileMenuOpen} onCloseMobile={() => setMobileMenuOpen(false)} />
      <main className="main-content">
        <Header onOpenMobileMenu={() => setMobileMenuOpen(true)} />
        <div className="page-wrapper">{children}</div>
      </main>
    </div>
  );
}

export default Layout;
