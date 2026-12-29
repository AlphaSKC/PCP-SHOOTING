import { useEffect, useState } from 'react';
import { currentLang, onLangChange, type Lang } from './translate';

/**
 * Idioma actual (se actualiza al cambiarlo). Para textos que el sitio pone en el idioma elegido y marca
 * `translate="no"`: fechas, horas y textos que cambian mientras se usa la página (Google no los vuelve a traducir)
 * o que Google traduce mal («mar» = martes → «sea»; «Apartar» → «Step aside»).
 */
export function useLang(): Lang {
  const [lang, setLang] = useState<Lang>(currentLang);
  useEffect(() => onLangChange(setLang), []);
  return lang;
}

/** Inglés de textos fijos de la interfaz que Google traduce mal o no actualiza. Lo que no está aquí se deja igual. */
const EN: Record<string, string> = {
  // Pasos del asistente de reservas.
  Actividad: 'Activity',
  'Fecha y líneas': 'Date and lines',
  Participantes: 'Participants',
  Pago: 'Payment',
  // Botones del asistente.
  'Apartar y continuar': 'Hold lines and continue',
  'Iniciar sesión para apartar': 'Sign in to hold lines',
  'Continuar: fecha y líneas': 'Continue: date and lines',
  'Continuar: pago': 'Continue: payment',
  Atrás: 'Back',
  // Avisos para deslizar.
  'Desliza para elegir tu línea': 'Scroll to choose your line',
  'Desliza para elegir tus líneas': 'Scroll to choose your lines',
  'Desliza para ver personas y extras': 'Scroll to see people and extras',
  // Horarios no disponibles.
  Lleno: 'Full',
  Bloqueado: 'Blocked',
  'No disponible': 'Unavailable',
};

/** Texto en el idioma actual: el inglés del diccionario si existe; si no, el español original. */
export function tr(es: string, lang: Lang): string {
  if (lang !== 'en') return es;
  const fixed = EN[es];
  if (fixed) return fixed;
  const only = /^Solo (\d+) (?:libre|libres)$/.exec(es);
  if (only) return `Only ${only[1]} left`;
  return es;
}

/** Locale para fechas y horas según el idioma. */
export const localeOf = (lang: Lang) => (lang === 'en' ? 'en-US' : 'es-MX');
