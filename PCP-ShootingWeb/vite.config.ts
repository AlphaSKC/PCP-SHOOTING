import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';
import { sandboxEnabled } from './src/features/clipSandbox/safety';

export default defineConfig(({ mode, command }) => {
  const env = loadEnv(mode, process.cwd(), '');
  const clipSandbox = sandboxEnabled(env.VITE_CLIP_SANDBOX_ENABLED, command, process.env.VERCEL_ENV);
  const clipCheckout = sandboxEnabled(env.VITE_CLIP_CHECKOUT_ENABLED, command, process.env.VERCEL_ENV);
  return {
    define: { __CLIP_SANDBOX_ENABLED__: JSON.stringify(clipSandbox), __CLIP_CHECKOUT_ENABLED__: JSON.stringify(clipCheckout) },
    plugins: [react()],
    resolve: {
      alias: { '@': '/src' },
    },
    build: {
      rollupOptions: {
        input: { main: 'index.html', ...(clipSandbox ? { clipSandbox: 'clip-sandbox.html' } : {}) },
        output: {
          // Librerías grandes en archivos aparte: cambian poco y el navegador las guarda en caché.
          manualChunks: {
            react: ['react', 'react-dom', 'react-router'],
            supabase: ['@supabase/supabase-js'],
          },
        },
      },
    },
    server: {
      // La API C# corre en local en este puerto (launchSettings.json del backend).
      // El proxy evita depender de CORS durante el desarrollo. Se puede cambiar con API_PROXY_TARGET.
      proxy: {
        '/api': { target: env.API_PROXY_TARGET || 'http://localhost:5026', changeOrigin: true, secure: false },
      },
    },
  };
});
