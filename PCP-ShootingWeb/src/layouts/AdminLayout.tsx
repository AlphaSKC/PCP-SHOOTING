import { useEffect, useState } from 'react';
import { Outlet, useLocation } from 'react-router';
import { adminNav, adminTabBar } from '@/app/navigation';
import { useAuth } from '@/app/auth';
import { AdminSidebar } from '@/components/layout/AdminSidebar';
import { AdminTopBar } from '@/components/layout/AdminTopBar';
import { AdminMenu } from '@/components/layout/AdminMenu';
import { TabBar, type TabBarItem } from '@/components/layout/TabBar';
import { IconGrid } from '@/components/icons/icons';
import { isTranslated } from '@/features/idioma/translate';
import styles from './AdminLayout.module.css';

export default function AdminLayout() {
  const { user, signOut } = useAuth();
  const { pathname } = useLocation();
  const [menuOpen, setMenuOpen] = useState(false);
  // El panel siempre en español: si se llegó desde el sitio traducido por Google, se recarga sin el traductor.
  useEffect(() => {
    if (isTranslated() || document.getElementById('pcp-google-translate')) window.location.reload();
  }, []);
  const handleSignOut = () => {
    // RequireRole lleva al inicio al cerrar sesión (signedOut).
    void signOut();
  };

  // RequireRole ya bloquea el acceso; esto es solo para que TypeScript sepa que hay usuario.
  if (!user) return null;

  const items = adminNav.filter((item) => item.roles.includes(user.role));
  const isPinned = adminTabBar.some((to) => (to === '/admin' ? pathname === to : pathname.startsWith(to)));

  const pinned = items.filter((item) => adminTabBar.includes(item.to));
  const tabs: TabBarItem[] = [
    ...(pinned.length ? pinned : items.slice(0, 3)).map(({ label, to, icon, end }) => ({ label, to, icon, end })),
    { label: 'Más', icon: IconGrid, onClick: () => setMenuOpen(true), active: !isPinned },
  ];

  return (
    <div className={`${styles.shell} notranslate`} translate="no">
      {/* El panel nunca se indexa (también está bloqueado en robots.txt). */}
      <meta name="robots" content="noindex, nofollow" />
      <a href="#contenido" className="skip-link">
        Saltar al contenido
      </a>
      <AdminSidebar items={items} user={user} onSignOut={handleSignOut} />
      <div className={styles.content}>
        <AdminTopBar user={user} menuOpen={menuOpen} onOpenMenu={() => setMenuOpen(true)} />
        <main id="contenido" className={styles.main}>
          <Outlet />
        </main>
        <TabBar label="Panel" items={tabs} />
      </div>
      <AdminMenu
        open={menuOpen}
        onClose={() => setMenuOpen(false)}
        items={items}
        user={user}
        onSignOut={handleSignOut}
      />
    </div>
  );
}
