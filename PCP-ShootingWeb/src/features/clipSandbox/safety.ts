/** Solo compilaciones Preview de Vercel o el servidor local opt-in. Nunca producción. */
export function sandboxEnabled(flag: string | undefined, command: string, deployment: string | undefined) {
  return flag === 'true' && deployment !== 'production' && (command === 'serve' || deployment === 'preview');
}

export function checkoutEnabled(flag: string | undefined, command: string, deployment: string | undefined, environment: string, sandboxOnProduction?: string) {
  if (environment === 'sandbox') return sandboxEnabled(flag, command, deployment)
    || (flag === 'true' && sandboxOnProduction === 'true' && command === 'build' && deployment === 'production');
  return environment === 'production' && flag === 'true' && command === 'build' && deployment === 'production';
}

export function shouldPollPayment(attempt: { estado: string; aplicado: boolean } | null, uncertain: boolean): boolean {
  return attempt ? !attempt.aplicado && attempt.estado !== 'Rechazado' : uncertain;
}

/** No confundir la clave pública con un header Basic, Bearer o API_KEY:SECRET_KEY. */
export function publicKeyError(key: string, environment: 'sandbox' | 'production' = 'sandbox'): string | null {
  if (!key.trim()) return 'Falta configurar VITE_CLIP_PUBLIC_KEY con la API Key pública del entorno seleccionado.';
  if (key !== key.trim() || /\s|:/.test(key)) return 'Configura únicamente la API Key pública, sin Basic, Bearer ni Secret Key.';
  try {
    if (atob(key).includes(':')) return 'El valor parece una credencial Basic. Usa únicamente la API Key pública de Sandbox.';
  } catch { /* Las claves públicas no tienen por qué ser Base64. */ }
  if (environment === 'sandbox' && !key.startsWith('test_')) return 'Esta prueba requiere la API Key pública de Sandbox con prefijo test_.';
  if (environment === 'production' && key.startsWith('test_')) return 'La clave pública no corresponde al entorno configurado.';
  return null;
}

/** Mostrar solo el ID, nunca volcar respuestas que podrían incluir otros datos de la tarjeta. */
export function tokenId(result: unknown): string {
  const id = typeof result === 'object' && result !== null && 'id' in result ? result.id : undefined;
  if (typeof id !== 'string' || !id || id.length > 256 || /\s/.test(id) || /^\d{12,19}$/.test(id)) {
    throw new Error('Clip no devolvió un Card Token ID válido.');
  }
  return id;
}

export function tokenError(error: unknown): string {
  const raw = typeof error === 'object' && error !== null
    ? ('code' in error ? error.code : 'error_code' in error ? error.error_code : undefined)
    : undefined;
  const code = typeof raw === 'string' && /^[A-Z]{2}\d{4}$/.test(raw) ? ` (${raw})` : '';
  // El mensaje/detail crudo del proveedor no se imprime: puede contener información introducida.
  return `No se pudo generar el token${code}. Revisa los campos del formulario y que la tarjeta y la clave sean de Sandbox.`;
}

export function threeDsUrl(value: string): string | null {
  try {
    const url = new URL(value);
    return url.origin === 'https://3ds.payclip.com' && !url.username && !url.password ? url.href : null;
  } catch { return null; }
}

/** La CSP se recibe con el documento, no al cambiar de ruta con React Router. */
export function checkoutDocumentAllowsClip(documentUrl: string): boolean {
  try { return /^\/(?:reservar\/confirmacion|tienda\/pedido|eventos\/inscripcion|membresias\/contratacion|alimentos\/pedido)\/[^/]+\/?$/.test(new URL(documentUrl).pathname); }
  catch { return false; }
}

/** El mensaje solo permite volver a consultar la API; jamás confirma un cobro. */
export function validThreeDsMessage(event: { origin: string; source: unknown; data: unknown }, frame: unknown, paymentId: string): boolean {
  return Boolean(frame) && event.source === frame && event.origin === 'https://3ds.payclip.com'
    && typeof event.data === 'object' && event.data !== null && 'paymentId' in event.data && event.data.paymentId === paymentId;
}
