import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { sandboxEnabled, publicKeyError, tokenId, tokenError, threeDsUrl, validThreeDsMessage, checkoutDocumentAllowsClip, checkoutEnabled, shouldPollPayment } from '../src/features/clipSandbox/safety.ts';

test('checkout permite Sandbox en Production solo con autorización explícita adicional', () => {
  assert.equal(checkoutEnabled('true', 'build', 'production', 'sandbox'), false);
  assert.equal(checkoutEnabled('true', 'build', 'production', 'sandbox', 'true'), true);
  assert.equal(checkoutEnabled('true', 'build', 'production', 'sandbox', 'false'), false);
  assert.equal(checkoutEnabled('false', 'build', 'production', 'sandbox', 'true'), false);
  assert.equal(checkoutEnabled('true', 'serve', 'production', 'sandbox', 'true'), false);
  assert.equal(checkoutEnabled('true', 'build', undefined, 'sandbox', 'true'), false);
  assert.equal(checkoutEnabled('true', 'build', 'preview', 'sandbox'), true);
  assert.equal(checkoutEnabled('true', 'build', 'production', 'production'), true);
  assert.equal(checkoutEnabled('true', 'build', 'preview', 'production'), false);
  assert.equal(checkoutEnabled('true', 'build', 'production', 'desconocido'), false);
  assert.equal(checkoutEnabled('false', 'build', 'production', 'production'), false);
});

test('consulta automática continúa tras desconexión y termina al confirmar o rechazar', () => {
  assert.equal(shouldPollPayment(null, true), true);
  assert.equal(shouldPollPayment({ estado: 'Pendiente', aplicado: false }, false), true);
  assert.equal(shouldPollPayment({ estado: 'Revision', aplicado: false }, false), true);
  assert.equal(shouldPollPayment({ estado: 'Rechazado', aplicado: false }, false), false);
  assert.equal(shouldPollPayment({ estado: 'Aprobado', aplicado: true }, false), false);
});

test('navegar dentro de la SPA no cambia la CSP del documento inicial', () => {
  assert.equal(checkoutDocumentAllowsClip('https://example.test/perfil'), false);
  assert.equal(checkoutDocumentAllowsClip('https://example.test/tienda/checkout'), false);
  assert.equal(checkoutDocumentAllowsClip('https://example.test/tienda/pedido/123'), true);
  assert.equal(checkoutDocumentAllowsClip('https://example.test/reservar/confirmacion/123?test=1'), true);
  assert.equal(checkoutDocumentAllowsClip('https://example.test/eventos/inscripcion/123'), true);
  assert.equal(checkoutDocumentAllowsClip('https://example.test/eventos/torneo'), false);
  assert.equal(checkoutDocumentAllowsClip('https://example.test/membresias/contratacion/123'), true);
  assert.equal(checkoutDocumentAllowsClip('https://example.test/membresias'), false);
  assert.equal(checkoutDocumentAllowsClip(''), false);
});

test('3DS rechaza destinos ajenos y mensajes de otro iframe o pago', () => {
  assert.equal(threeDsUrl('https://3ds.payclip.com?transaction=test'), 'https://3ds.payclip.com/?transaction=test');
  for (const url of ['http://3ds.payclip.com', 'https://3ds.payclip.com.evil.test', 'https://user@3ds.payclip.com', 'https://3ds.payclip.com:444']) assert.equal(threeDsUrl(url), null);
  const frame = {}; const event = { origin: 'https://3ds.payclip.com', source: frame, data: { paymentId: 'expected' } };
  assert.equal(validThreeDsMessage(event, frame, 'expected'), true);
  assert.equal(validThreeDsMessage({ ...event, source: {} }, frame, 'expected'), false);
  assert.equal(validThreeDsMessage({ ...event, origin: 'https://evil.test' }, frame, 'expected'), false);
  assert.equal(validThreeDsMessage(event, frame, 'other'), false);
});

test('la herramienta de tokenización nunca se incluye en Production', () => {
  assert.equal(sandboxEnabled('true', 'build', 'production'), false);
  assert.equal(sandboxEnabled('true', 'serve', 'production'), false);
  assert.equal(sandboxEnabled('true', 'build', undefined), false);
  assert.equal(sandboxEnabled(undefined, 'build', 'preview'), false);
  assert.equal(sandboxEnabled('true', 'build', 'preview'), true);
});
test('no acepta headers privados en lugar de la clave pública', () => {
  for (const key of ['', 'Basic abc', 'Bearer abc', 'api:secret', btoa('api:secret')]) assert.ok(publicKeyError(key));
  assert.ok(publicKeyError('production-public-placeholder'));
  assert.equal(publicKeyError('test_public-placeholder'), null);
  assert.ok(publicKeyError('test_public-placeholder', 'production'));
  assert.equal(publicKeyError('production-public-placeholder', 'production'), null);
});
test('el resultado exportado contiene solo un identificador, sin datos del tarjetahabiente', () => {
  assert.equal(tokenId({ id: 'token-de-prueba', card: { number: 'dato-sensible' }, secret: 'privado' }), 'token-de-prueba');
  for (const value of [null, {}, { id: '' }, { id: '4766944332216006' }, { id: 'id con espacios' }]) assert.throws(() => tokenId(value));
});
test('errores del SDK no filtran message, detail ni credenciales', () => {
  const result = tokenError({ code: 'CL2200', message: 'dato-sensible', detail: ['secreto'] });
  assert.ok(result.includes('CL2200')); assert.ok(!result.includes('dato-sensible')); assert.ok(!result.includes('secreto'));
  assert.ok(!tokenError({ code: 'CL2200 secreto' }).includes('secreto'));
});
test('la excepción CSP de Clip no se superpone a la del sitio ni altera la reescritura de reservas', async () => {
  const config = JSON.parse(await readFile(new URL('../vercel.json', import.meta.url), 'utf8'));
  const headersFor = path => config.headers.filter(h => new RegExp(`^${h.source}$`).test(path)).flatMap(h => h.headers);
  for (const path of ['/clip-sandbox', '/clip-sandbox.html', '/clip-sandbox/', '/reservar/confirmacion/00000000-0000-4000-8000-000000000001', '/tienda/pedido/00000000-0000-4000-8000-000000000001']) {
    const csp = headersFor(path).filter(h => h.key === 'Content-Security-Policy');
    assert.equal(csp.length, 1); assert.ok(csp[0].value.includes('https://sdk.clip.mx')); assert.ok(csp[0].value.includes('https://elements.clip.mx'));
    assert.ok(csp[0].value.split(';').find(d => d.trim().startsWith('script-src ')).includes('https://tools.clip.mx'));
    assert.ok(csp[0].value.split(';').find(d => d.trim().startsWith('frame-src ')).includes('https://3ds.payclip.com'));
    assert.equal(headersFor(path).find(h => h.key === 'Cache-Control')?.value, 'no-store');
    assert.equal(new RegExp(`^${config.rewrites[0].source}$`).test(path), !path.startsWith('/clip-sandbox'));
  }
  for (const path of ['/', '/reservar', '/admin', '/tienda', '/clip-sandbox-otro']) {
    const csp = headersFor(path).filter(h => h.key === 'Content-Security-Policy');
    assert.equal(csp.length, 1); assert.ok(!csp[0].value.includes('clip.mx'));
    assert.equal(new RegExp(`^${config.rewrites[0].source}$`).test(path), true);
  }
});
