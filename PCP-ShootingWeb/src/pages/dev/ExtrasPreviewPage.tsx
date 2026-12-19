import { useMemo, useState } from 'react';
import { FormAlert, PageHero, QuantityStepper, TextField } from '@/components/ui';
import { ExtrasPicker } from '@/features/reservas/components/ExtrasPicker';
import { PackageExtrasEditor } from '@/features/reservas/components/PackageExtrasEditor';
import { PriceBreakdown } from '@/features/reservas/components/PriceBreakdown';
import { defaultExtras, extrasCost, extrasProblem, normalizeExtras, stockProblem, takenByOthers, type ExtraPick, type ExtraStock, type PackageExtra } from '@/features/reservas/extrasApi';
import type { ApiReservation } from '@/features/reservas/reservasApi';
import { formatMXN } from '@/lib/format';
import styles from './ExtrasPreviewPage.module.css';

const money = (n: number) => formatMXN(n).replace(' MXN', '');

/** Datos de EJEMPLO tomados de la lista de precios del club (Cal. .22). Solo para esta vista previa. */
const PACKAGE = { name: 'Cal. .22 · Shooting 30', price: 255 };
const SAMPLE: PackageExtra[] = [
  { id: 'x-cerrojo', name: 'Rifle de cerrojo', description: '', price: 0, group: 'Rifle', isDefault: true, order: 0, active: true, productId: null },
  { id: 'x-semi', name: 'Rifle semiautomático', description: '', price: 50, group: 'Rifle', isDefault: false, order: 1, active: true, productId: 'inv-semi' },
  { id: 'x-full', name: 'Rifle full auto (automático)', description: '', price: 100, group: 'Rifle', isDefault: false, order: 2, active: true, productId: 'inv-full' },
  { id: 'x-mira', name: 'Mira telescópica', description: '', price: 100, group: null, isDefault: false, order: 3, active: true, productId: 'inv-mira' },
];
/** Inventario de ejemplo para el tope por turno. */
const PRODUCTS = [
  { id: 'inv-semi', name: 'Rifle semiautomático', stock: 4 },
  { id: 'inv-full', name: 'Rifle full auto', stock: 2 },
  { id: 'inv-mira', name: 'Mira telescópica', stock: 3 },
];

type Person = { name: string; quantity: number; extras: ExtraPick[] };

/**
 * F36 · VISTA PREVIA (solo `npm run dev`): cómo funcionarán los extras con costo mientras Kevin publica el contrato.
 * Usa los mismos componentes que el panel y la reserva, con datos de ejemplo en memoria (no llama a la API).
 */
export default function ExtrasPreviewPage() {
  const [extras, setExtras] = useState<PackageExtra[]>(SAMPLE);
  const active = useMemo(() => extras.filter((e) => e.active), [extras]);
  const [people, setPeople] = useState<Person[]>([
    { name: 'Ana López', quantity: 2, extras: [{ extraId: 'x-semi', quantity: 1 }, { extraId: 'x-cerrojo', quantity: 1 }, { extraId: 'x-mira', quantity: 1 }] },
    { name: 'Luis Pérez', quantity: 1, extras: [{ extraId: 'x-full', quantity: 1 }] },
  ]);
  const problem = extrasProblem(extras);

  // Tope por turno: lo que hay en el inventario ligado a cada extra (aquí, de ejemplo; en el sitio lo da la API por horario).
  const stock: ExtraStock = Object.fromEntries(active.map((e) => [e.id, e.productId ? (PRODUCTS.find((p) => p.id === e.productId)?.stock ?? null) : null]));

  // Si cambian los extras en el editor o los paquetes, cada persona conserva lo que siga existiendo y completa los grupos.
  const rows = people.map((p) => ({ ...p, extras: normalizeExtras(active, p.extras, p.quantity) }));
  const total = rows.reduce((s, p) => s + PACKAGE.price * p.quantity + extrasCost(active, p.extras), 0);
  const noStock = stockProblem(active, rows.map((p) => p.extras), stock);

  const setPerson = (i: number, patch: Partial<Person>) => setPeople((list) => list.map((p, j) => (j === i ? { ...p, ...patch } : p)));
  const setCount = (n: number) =>
    setPeople((list) => (n > list.length ? [...list, ...Array.from({ length: n - list.length }, (_, k) => ({ name: `Invitado ${list.length + k + 1}`, quantity: 1, extras: defaultExtras(active, 1) }))] : list.slice(0, n)));

  // Así llegaría la reserva desde la API (el servidor calcula subtotales y total).
  const reservation = {
    total,
    participantes: rows.map((p, i) => ({
      lineaId: `l${i}`,
      nombre: p.name,
      cantidadPaquetes: p.quantity,
      precioUnitario: PACKAGE.price,
      subtotal: PACKAGE.price * p.quantity + extrasCost(active, p.extras),
      aplicaTarifaCartaq: false,
      extras: p.extras.flatMap((x) => {
        const e = active.find((a) => a.id === x.extraId);
        return e ? [{ extraId: e.id, nombre: e.name, precio: e.price, cantidad: x.quantity }] : [];
      }),
    })),
  } as unknown as ApiReservation;

  return (
    <>
      <title>Vista previa · Extras · PCP Shooting</title>
      <PageHero compact eyebrow="Vista previa (solo desarrollo)" title="Extras con costo al reservar" lead="Datos de ejemplo de la lista de precios del club. Nada de esto se guarda ni llama a la API." />
      <div className={`container ${styles.page}`}>
        <FormAlert inline>
          Así funcionará cuando Kevin publique F36. Mientras tanto, en el sitio real el panel muestra «Extras: pendiente» y al reservar no se ofrecen extras.
        </FormAlert>

        <section className={styles.card}>
          <span className={styles.step}>1 · Panel → Paquetes → Editar «{PACKAGE.name}» → Extras con costo</span>
          <p className={styles.muted}>
            Mismo grupo = el cliente elige <strong>una</strong> opción (la marcada «por defecto» viene elegida). Sin grupo = adicional que puede marcar o no.
          </p>
          <PackageExtrasEditor value={extras} onChange={setExtras} products={PRODUCTS} />
          {problem ? <FormAlert>{problem}</FormAlert> : <p className={styles.ok}>Lista válida: «Guardar extras» la enviaría a la API.</p>}
        </section>

        <section className={styles.card}>
          <span className={styles.step}>2 · Reservar → Participantes (cada persona elige sus extras)</span>
          <p className={styles.muted}>
            {PACKAGE.name} · {money(PACKAGE.price)} por persona
          </p>
          <div className={styles.row}>
            <span>Personas</span>
            <QuantityStepper label="personas" value={people.length} min={1} max={4} onChange={setCount} />
          </div>
          {rows.map((p, i) => (
            <div key={i} className={styles.person}>
              <TextField label={`Participante ${i + 1}`} value={p.name} onChange={(e) => setPerson(i, { name: e.target.value })} />
              <div className={styles.row}>
                <span>Paquetes de {p.name || 'esta persona'}</span>
                <QuantityStepper label={`Paquetes de ${p.name}`} value={p.quantity} min={1} max={4} onChange={(q) => setPerson(i, { quantity: q, extras: normalizeExtras(active, p.extras, q) })} />
              </div>
              <ExtrasPicker
                extras={active}
                value={p.extras}
                packages={p.quantity}
                stock={stock}
                taken={takenByOthers(rows.map((x) => x.extras), i)}
                who={p.name || `participante ${i + 1}`}
                onChange={(next) => setPerson(i, { extras: next })}
              />
            </div>
          ))}
          {noStock && <FormAlert>{noStock}</FormAlert>}
          <p className={styles.total}>
            Total estimado: <strong>{money(total)}</strong>
          </p>
        </section>

        <section className={styles.step3}>
          <span className={styles.step}>3 · Confirmación: el cliente revisa el total antes de pagar con Clip</span>
          <PriceBreakdown r={reservation} onConfirm={() => undefined} />
        </section>

        <section className={styles.card}>
          <span className={styles.step}>4 · En el club (Panel → Reservas → ficha de la reserva pagada)</span>
          <p className={styles.muted}>
            Si al llegar alguien quiere un extra más, Recepción usa <strong>«Agregar extra (se cobra aquí)»</strong>: elige participante, extra y cantidad, cobra con
            terminal o transferencia y anota el folio. Queda en la reserva como «(pagado en el club)». No pasa por Clip y no lleva descuento CARTAQ.
          </p>
        </section>
      </div>
    </>
  );
}
