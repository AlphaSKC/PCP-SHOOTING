import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { club as inicial } from '@/app/navigation';
import { DATA_SOURCE } from '@/lib/api';
import { leerContenido, type ContenidoSitio } from './api';

type Club = Omit<typeof inicial, 'address' | 'hours' | 'phone' | 'phoneHref' | 'whatsappHref' | 'email' | 'mapsHref' | 'mapsEmbed' | 'social'> & {
  address: string; hours: string; phone: string; phoneHref: string; whatsappHref: string; email: string; mapsHref: string; mapsEmbed: string;
  social: readonly { label: string; href: string }[];
};
const Contexto = createContext<{ contenido: ContenidoSitio | null; club: Club; actualizar: (datos?: ContenidoSitio) => void }>({ contenido: null, club: inicial, actualizar: () => {} });

export function ContenidoProvider({ children }: { children: ReactNode }) {
  const [contenido, setContenido] = useState<ContenidoSitio | null>(null); const revision = useRef(0);
  const actualizar = useCallback((datos?: ContenidoSitio) => {
    const id = ++revision.current;
    if (datos) { setContenido(datos); return; }
    if (DATA_SOURCE === 'api') void leerContenido().then(d => { if (id === revision.current) setContenido(d); }).catch(() => { /* Conservar contenido previo o datos públicos conocidos del sitio. */ });
  }, []);
  useEffect(() => { actualizar(); return () => { revision.current++; }; }, [actualizar]);
  // Cada dato cae al valor conocido del club si la API no lo trae (nunca enlaces «tel:undefined» ni vacíos).
  const club = useMemo<Club>(() => {
    if (!contenido) return inicial;
    const c = contenido;
    const mapa = c.ubicacionMapa?.trim();
    const social = [{ label: 'Instagram', href: c.instagramUrl }, { label: 'Facebook', href: c.facebookUrl },
      { label: 'TikTok', href: c.tikTokUrl }, { label: 'YouTube', href: c.youTubeUrl }].filter((s): s is { label: string; href: string } => Boolean(s.href));
    return {
      ...inicial,
      address: c.direccion?.trim() || inicial.address,
      hours: c.horarioPublico?.trim() || inicial.hours,
      phone: c.telefono?.trim() || inicial.phone,
      phoneHref: c.telefonoMarcacion?.trim() ? `tel:${c.telefonoMarcacion.trim()}` : inicial.phoneHref,
      whatsappHref: c.whatsAppNumero?.trim() ? `https://wa.me/${c.whatsAppNumero.trim()}` : inicial.whatsappHref,
      email: c.correo?.trim() || inicial.email,
      mapsHref: mapa ? `https://maps.google.com/?q=${encodeURIComponent(mapa)}` : inicial.mapsHref,
      mapsEmbed: mapa ? `https://www.google.com/maps?q=${encodeURIComponent(mapa)}&output=embed` : inicial.mapsEmbed,
      social: social.length ? social : inicial.social,
    };
  }, [contenido]);
  return <Contexto.Provider value={{ contenido, club, actualizar }}>{children}</Contexto.Provider>;
}
export const useContenidoSitio = () => useContext(Contexto);
export const useClub = () => useContenidoSitio().club;
