/// <reference types="vite/client" />

declare const __CLIP_SANDBOX_ENABLED__: boolean;
declare const __CLIP_CHECKOUT_ENABLED__: boolean;
declare const __CLIP_ENVIRONMENT__: 'sandbox' | 'production';

interface ImportMetaEnv {
  readonly VITE_CLIP_SANDBOX_ENABLED?: string;
  readonly VITE_CLIP_CHECKOUT_ENABLED?: string;
  readonly VITE_CLIP_SANDBOX_ON_PRODUCTION?: string;
  readonly VITE_CLIP_ENVIRONMENT?: 'sandbox' | 'production';
  readonly VITE_CLIP_PUBLIC_KEY?: string;
  readonly VITE_CLIP_SANDBOX_PUBLIC_KEY?: string;
  readonly VITE_SUPABASE_URL?: string;
  readonly VITE_SUPABASE_PUBLISHABLE_KEY?: string;
  /** "true" para mostrar "Continuar con Google" (requiere activar el proveedor en Supabase). */
  readonly VITE_AUTH_GOOGLE?: string;
  readonly VITE_DATA_SOURCE?: 'api' | 'demo';
  /** URL pública del sitio para canonical, sitemap y vistas previas (p. ej. https://pcpshooting.com). */
  readonly VITE_SITE_URL?: string;
  readonly VITE_API_URL?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
