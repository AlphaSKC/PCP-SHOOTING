const SDK_URL = 'https://sdk.clip.mx/js/clip-sdk.js';
export interface ClipCard {
  mount(id: string): void;
  unmount?(): void;
  cardToken(): Promise<unknown>;
}
interface ClipClient { element: { create(type: 'Card', options: { theme: 'light'; locale: 'es' }): ClipCard } }
declare global { interface Window { ClipSDK?: new (publicKey: string) => ClipClient } }
let loading: Promise<void> | null = null;

/** Siempre remoto, como requiere Clip; no se copia ni empaqueta su SDK. */
export function loadClipSdk(): Promise<void> {
  if (window.ClipSDK) return Promise.resolve();
  if (loading) return loading;
  const pending = new Promise<void>((resolve, reject) => {
    const script = document.createElement('script');
    script.src = SDK_URL; script.async = true; script.referrerPolicy = 'no-referrer';
    const finish = (error?: Error) => {
      window.clearTimeout(timeout); script.onload = null; script.onerror = null;
      if (error) { script.remove(); reject(error); } else resolve();
    };
    const timeout = window.setTimeout(() => finish(new Error('Clip no respondió al cargar el SDK.')), 20_000);
    script.onload = () => finish(window.ClipSDK ? undefined : new Error('El SDK no expuso ClipSDK.'));
    script.onerror = () => finish(new Error('No se pudo cargar el SDK de Clip.'));
    document.head.append(script);
  });
  loading = pending.catch(error => { loading = null; throw error; });
  return loading;
}
