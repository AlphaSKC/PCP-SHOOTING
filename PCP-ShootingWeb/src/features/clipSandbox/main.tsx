import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import ClipSandboxPage from './ClipSandboxPage';
import '@/styles/tokens.css';
import '@/styles/base.css';

const root = document.getElementById('root');
if (!root) throw new Error('Missing React root element.');
createRoot(root).render(<StrictMode>{__CLIP_SANDBOX_ENABLED__ ? <ClipSandboxPage /> : <main style={{ padding: 32 }}>Página de pruebas desactivada.</main>}</StrictMode>);
