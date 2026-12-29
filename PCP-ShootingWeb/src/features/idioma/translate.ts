/*
 * Traducción automática del sitio público con Google Translate (como el GTranslate del sitio anterior, 28 dic).
 * - Idioma original: español. Opción: inglés.
 * - La preferencia vive en la cookie `googtrans` que usa Google ("/es/en" = inglés). Sin cookie = español y NO se
 *   carga ningún script de Google (privacidad y velocidad).
 * - No se carga en el panel ni en las páginas de pago con Clip (CSP estricta y formularios sensibles).
 * - Google cambia textos en el DOM; React puede fallar al quitar nodos que Google envolvió. `patchDomForTranslation`
 *   hace tolerantes `removeChild`/`insertBefore` (solución conocida, issue de React #11538).
 * - Límite conocido: Google no vuelve a traducir un texto que React cambia después (paso del asistente, un contador).
 *   Para no dejar datos viejos en pantalla, el texto nuevo se muestra con su valor real, aunque quede en español.
 */
export type Lang = 'es' | 'en';

const SCRIPT_ID = 'pcp-google-translate';
const HOLDER_ID = 'google_translate_element';

export const LANG_LABEL: Record<Lang, string> = { es: 'Español', en: 'English' };

/** Aviso interno al cambiar de idioma (botón flotante y menú lateral se mantienen iguales). */
export const LANG_EVENT = 'pcp:lang';

/** Idioma actual que se actualiza al cambiarlo desde cualquier lugar. */
export function onLangChange(cb: (lang: Lang) => void) {
  const h = (e: Event) => cb((e as CustomEvent<Lang>).detail);
  window.addEventListener(LANG_EVENT, h);
  return () => window.removeEventListener(LANG_EVENT, h);
}

export function currentLang(): Lang {
  return /(?:^|;\s*)googtrans=\/es\/en(?:;|$)/.test(document.cookie) ? 'en' : 'es';
}

/** Dominios donde Google puede haber dejado la cookie (host y dominio padre). */
function cookieDomains(): string[] {
  const host = window.location.hostname;
  const parts = host.split('.');
  // Google guarda su cookie con `domain` explícito: hay que borrarla también así.
  const out = ['', host];
  if (parts.length > 1 && !/^\d+$/.test(parts[parts.length - 1]!)) {
    out.push(`.${host}`);
    if (parts.length > 2) out.push(`.${parts.slice(-2).join('.')}`);
  }
  return out;
}

/** Guarda la preferencia (cookie que también lee Google al cargar). */
function saveLang(lang: Lang) {
  for (const d of cookieDomains()) {
    const domain = d ? `; domain=${d}` : '';
    document.cookie = `googtrans=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/${domain}`;
  }
  if (lang === 'en') document.cookie = 'googtrans=/es/en; path=/; max-age=31536000; SameSite=Lax';
}

const sleep = (ms: number) => new Promise((r) => window.setTimeout(r, ms));

/** Espera hasta `ms` a que se cumpla `ok` (revisa cada 150 ms). */
async function waitFor(ok: () => boolean, ms: number) {
  for (let t = 0; t < ms; t += 150) {
    if (ok()) return true;
    await sleep(150);
  }
  return ok();
}

/** Selector interno de Google (oculto): cambiarlo traduce o regresa al original sin recargar. */
function pickInGoogle(lang: Lang) {
  const combo = document.querySelector<HTMLSelectElement>('.goog-te-combo');
  if (!combo) return false;
  combo.value = lang;
  combo.dispatchEvent(new Event('change'));
  return true;
}

let restoredOnce = false;

/**
 * Cambia el idioma SIN recargar, como el sitio anterior:
 * - a inglés: carga Google (la primera vez traduce solo al iniciar, por la cookie) o se lo pide a su selector;
 * - a español: le pide a Google regresar al original.
 * Respaldo: si en unos segundos la página no quedó en el idioma pedido (p. ej. volver a inglés después de regresar a
 * español en la misma visita, que Google no siempre hace), se recarga y Google traduce al cargar.
 */
export async function setLang(lang: Lang): Promise<void> {
  saveLang(lang);
  window.dispatchEvent(new CustomEvent(LANG_EVENT, { detail: lang }));
  if (lang === 'en') {
    const fresh = !document.getElementById(SCRIPT_ID);
    if (fresh) loadTranslator();
    else if (restoredOnce || !pickInGoogle('en')) return window.location.reload();
    if (await waitFor(showsTranslation, fresh ? 8000 : 4000)) return;
    return window.location.reload();
  }
  if (!showsTranslation()) return;
  if (!pickInGoogle('es')) return window.location.reload();
  const ok = await waitFor(() => !showsTranslation(), 3000);
  restoredOnce = true;
  // Google deja su propia cookie («/es/es»): se borra para que la próxima visita sea en español sin cargar a Google.
  saveLang('es');
  window.setTimeout(() => currentLang() === 'es' && saveLang('es'), 800);
  if (!ok) return window.location.reload();
}

/** Lo que se ve está en inglés: Google cambia `<html lang>` a «en» al traducir y a «es» al regresar al original
 *  (la clase `translated-ltr` y algunos <font> se quedan aunque ya se vea el original). */
const showsTranslation = () => document.documentElement.lang === 'en';

let patched = false;

/**
 * Google Translate cambia cada texto por un <font> con la traducción. React sigue apuntando al texto original
 * (ya fuera de la página), así que cuando lo actualiza (paso 2 de 4, una fecha, un contador) el cambio no se veía.
 * Aquí se recuerda qué <font> reemplazó a cada texto y:
 *  - al actualizar un texto reemplazado, se devuelve a la página (Google lo vuelve a traducir);
 *  - al quitar o insertar junto a un texto reemplazado, se usa su <font> (evita textos viejos y el error de React #11538).
 */
const replacedBy = new WeakMap<Node, Node>();

function watchReplacements() {
  // Google inserta su <font> junto al texto y luego quita el texto (o al revés, o en un solo cambio):
  // se emparejan por lugar en cualquiera de esos órdenes.
  const pendingText = new WeakMap<Node, Map<Node | null, Node>>();
  new MutationObserver((records) => {
    for (const r of records) {
      if (r.type !== 'childList') continue;
      const removed = [...r.removedNodes].filter((n) => n.nodeType === Node.TEXT_NODE);
      const added = [...r.addedNodes].filter((n): n is Element => n instanceof Element && n.tagName === 'FONT');
      // Reemplazo en un solo cambio: se emparejan por orden.
      if (removed.length && added.length) {
        removed.forEach((t, i) => added[i] && replacedBy.set(t, added[i]!));
        continue;
      }
      // <font> insertado justo antes del texto original.
      for (const f of added) {
        if (r.nextSibling && r.nextSibling.nodeType === Node.TEXT_NODE) replacedBy.set(r.nextSibling, f);
        const t = pendingText.get(r.target)?.get(r.nextSibling);
        if (t) replacedBy.set(t, f);
      }
      // Texto quitado después de que se insertó su <font>, o antes (se guarda para emparejar).
      for (const t of removed) {
        if (replacedBy.has(t)) continue;
        const prev = r.previousSibling;
        if (prev instanceof Element && prev.tagName === 'FONT') {
          replacedBy.set(t, prev);
          continue;
        }
        let byNext = pendingText.get(r.target);
        if (!byNext) pendingText.set(r.target, (byNext = new Map()));
        byNext.set(r.nextSibling, t);
      }
    }
  }).observe(document.body, { childList: true, subtree: true });
}

/** El nodo visible que corresponde a `node`: sigue la cadena texto → <font> → texto nuevo → <font>… */
function visibleOf(node: Node): Node {
  let cur: Node = node;
  for (let i = 0; i < 8 && !cur.isConnected; i++) {
    const next = replacedBy.get(cur);
    if (!next) break;
    cur = next;
  }
  return cur.isConnected ? cur : node;
}

/** Prepara la página para Google Translate sin romper React. */
export function patchDomForTranslation() {
  if (patched || typeof Node === 'undefined') return;
  patched = true;
  watchReplacements();

  const removeChild = Node.prototype.removeChild;
  Node.prototype.removeChild = function <T extends Node>(this: Node, child: T): T {
    const target = visibleOf(child);
    if (target.parentNode === this) removeChild.call(this, target);
    else if (child.parentNode === this) removeChild.call(this, child);
    return child;
  };

  const insertBefore = Node.prototype.insertBefore;
  Node.prototype.insertBefore = function <T extends Node>(this: Node, node: T, ref: Node | null): T {
    const target = ref ? visibleOf(ref) : null;
    return insertBefore.call(this, node, target && target.parentNode === this ? target : null) as T;
  };

  // React actualiza textos con `nodeValue`: si Google lo había reemplazado, el texto nuevo vuelve a la página.
  const desc = Object.getOwnPropertyDescriptor(Node.prototype, 'nodeValue');
  if (desc?.set && desc.get) {
    Object.defineProperty(Node.prototype, 'nodeValue', {
      configurable: true,
      enumerable: desc.enumerable,
      get(this: Node) {
        return desc.get!.call(this);
      },
      set(this: Node, value: string | null) {
        desc.set!.call(this, value);
        if (this.nodeType === Node.TEXT_NODE && !this.isConnected) {
          const shown = visibleOf(this);
          // Un nodo NUEVO (Google ignora los que ya tradujo) en lugar de la traducción vieja; Google lo traduce.
          if (shown !== this && shown.parentNode) {
            // Dentro de un <span> nuevo: Google traduce los elementos que aparecen (no los textos sueltos).
            const fresh = document.createElement('span');
            fresh.textContent = value ?? '';
            shown.parentNode.replaceChild(fresh, shown);
            replacedBy.set(this, fresh);
          }
        }
      },
    });
  }
}

type GoogleTranslate = { translate?: { TranslateElement?: new (opts: object, id: string) => unknown } };

/** Carga el traductor de Google una sola vez (solo si el idioma elegido no es español). */
export function loadTranslator() {
  if (document.getElementById(SCRIPT_ID)) return;
  patchDomForTranslation();
  if (!document.getElementById(HOLDER_ID)) {
    const holder = document.createElement('div');
    holder.id = HOLDER_ID;
    holder.hidden = true;
    document.body.appendChild(holder);
  }
  const w = window as unknown as { google?: GoogleTranslate; pcpTranslateInit?: () => void };
  w.pcpTranslateInit = () => {
    const Element = w.google?.translate?.TranslateElement;
    if (Element) new Element({ pageLanguage: 'es', includedLanguages: 'en,es', autoDisplay: false }, HOLDER_ID);
  };
  const s = document.createElement('script');
  s.id = SCRIPT_ID;
  s.src = 'https://translate.google.com/translate_a/element.js?cb=pcpTranslateInit';
  s.async = true;
  document.head.appendChild(s);
}

/** La página ya fue traducida por Google (clases que pone en <html>). */
export const isTranslated = () => /\btranslated-(?:ltr|rtl)\b/.test(document.documentElement.className);

/** Rutas donde NO se traduce: pago con Clip (CSP propia) y su prueba. */
export const NO_TRANSLATE_PATH = /^\/(?:clip-sandbox|reservar\/confirmacion\/|tienda\/pedido\/|eventos\/inscripcion\/|membresias\/contratacion\/|alimentos\/pedido\/)/;
