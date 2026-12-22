import { useCallback, useEffect, useState } from 'react';
import { RichTextEditor } from '@/features/admin/RichTextEditor';
import { AdminPageHeader } from '@/components/layout/AdminPageHeader';
import { Button, DataTable, EmptyState, FormAlert, SelectField, StatusBadge, Switch, TextareaField, TextField, type Column } from '@/components/ui';
import { IconClose, IconEye, IconPencil, IconPlus } from '@/components/icons/icons';
import { Markdown } from '@/features/blog/Markdown';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import { useAuth } from '@/features/auth/AuthProvider';
import { money } from '@/features/admin/format';
import {
  createConsumable,
  emptyPackage,
  listConsumables,
  listPackages,
  parsePrice,
  savePackage,
  suggestCode,
  validatePackage,
  type Consumable,
  type PackageDraft,
} from '@/features/admin/paquetesApi';
import { AdminBody, AdminDrawer, IconAction, RowActions } from '@/features/admin/ui';
import { PackageExtrasSection } from '@/features/reservas/components/PackageExtrasEditor';
import { ApiError } from '@/lib/api';
import styles from './AdminShared.module.css';

type Msg = { tone: 'error' | 'success'; text: string } | null;
const errorText = (e: unknown, fallback: string) =>
  e instanceof ApiError
    ? e.status === 409 && /versi/i.test(e.message)
      ? 'Alguien más editó este paquete. Recargamos los datos: revisa y vuelve a guardar.'
      : e.message
    : fallback;

const priceLabel = (text: string) => {
  const n = parsePrice(text);
  return n == null ? 'Pendiente' : money(n);
};

/** Paquetes y consumibles conectados a la API (R02). Recepción solo consulta. */
export default function AdminPaquetesApi() {
  const { user } = useAuth();
  const canEdit = user?.role === 'admin';
  const [packages, setPackages] = useState<PackageDraft[]>([]);
  const [consumables, setConsumables] = useState<Consumable[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [editing, setEditing] = useState<PackageDraft | null>(null);
  /** Panel lateral: «ver» (solo consulta) o «editar». Cerrado = lista a todo el ancho. */
  const [mode, setMode] = useState<'ver' | 'editar' | null>(null);
  const [viewId, setViewId] = useState<string | null>(null);
  /** Copia al abrir/guardar para avisar de cambios sin guardar. */
  const [baseline, setBaseline] = useState('');
  const [codeTouched, setCodeTouched] = useState(true);
  const [msg, setMsg] = useState<Msg>(null);
  const [saving, setSaving] = useState(false);
  // F36: extras editados y sin guardar (se guardan aparte del paquete).
  const [extrasDirty, setExtrasDirty] = useState(false);
  const [newConsumable, setNewConsumable] = useState('');
  const [creatingConsumable, setCreatingConsumable] = useState(false);

  const load = useCallback(async () => {
    try {
      const [p, c] = await Promise.all([listPackages(), canEdit ? listConsumables() : Promise.resolve([])]);
      setPackages(p);
      setConsumables(c);
      setStatus('ready');
      return p;
    } catch (e) {
      setLoadError(errorText(e, 'No pudimos cargar los paquetes.'));
      setStatus('error');
      return null;
    }
  }, [canEdit]);

  useEffect(() => {
    void load();
  }, [load]);

  function view(p: PackageDraft) {
    setViewId(p.id);
    setMsg(null);
    setMode('ver');
  }

  function open(p: PackageDraft, isNew = false) {
    setEditing(p);
    setBaseline(JSON.stringify(p));
    setCodeTouched(!isNew);
    setMsg(null);
    setViewId(null);
    setMode('editar');
  }

  /** Cierra el panel; si hay cambios sin guardar, pregunta antes. */
  async function closeDrawer(): Promise<boolean> {
    if (mode === 'editar' && editing && (JSON.stringify(editing) !== baseline || extrasDirty)) {
      const ok = await confirmDialog({ title: '¿Descartar los cambios?', message: extrasDirty ? 'Hay extras sin guardar en este paquete.' : 'Hay cambios sin guardar en este paquete.', confirmLabel: 'Descartar', cancelLabel: 'Seguir editando', tone: 'danger' });
      if (!ok) return false;
    }
    setMode(null);
    setViewId(null);
    setEditing(null);
    setMsg(null);
    return true;
  }

  /**
   * La API no borra paquetes (se conservan por las reservas que los usan): se desactivan y dejan de aparecer al reservar.
   * Guarda el paquete completo con `activo=false` (PUT con versión).
   */
  async function deactivate(p: PackageDraft) {
    const ok = await confirmDialog({
      title: `¿Desactivar «${p.name}»?`,
      message: 'Dejará de aparecer al reservar. Las reservas que ya lo usan no cambian y puedes volver a activarlo cuando quieras.',
      confirmLabel: 'Desactivar',
      tone: 'danger',
    });
    if (!ok) return;
    try {
      await savePackage({ ...p, active: false });
      toast.success(`«${p.name}» se desactivó.`);
      const list = await load();
      const fresh = list?.find((x) => x.id === p.id);
      if (fresh && editing?.id === p.id) {
        setEditing(fresh);
        setBaseline(JSON.stringify(fresh));
      }
    } catch (e) {
      toast.error(errorText(e, 'No pudimos desactivar el paquete.'));
      if (e instanceof ApiError && e.status === 409) void load();
    }
  }

  async function onSave() {
    if (!editing) return;
    const problem = validatePackage(editing);
    if (problem) return setMsg({ tone: 'error', text: problem });
    setSaving(true);
    setMsg(null);
    try {
      const id = await savePackage(editing);
      const list = await load();
      const fresh = list?.find((p) => p.id === id);
      if (fresh) {
        setEditing(fresh);
        setBaseline(JSON.stringify(fresh));
      }
      setCodeTouched(true);
      setMsg({
        tone: 'success',
        text: fresh?.visible
          ? 'Paquete guardado. Ya se puede elegir al reservar.'
          : fresh?.active
            ? 'Paquete guardado. Está activo pero aún no aparece al reservar: revisa precios y consumibles.'
            : 'Paquete guardado como inactivo (no aparece al reservar).',
      });
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        const list = await load();
        const fresh = list?.find((p) => p.id === editing.id);
        if (fresh) setEditing(fresh);
      }
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos guardar el paquete.') });
    } finally {
      setSaving(false);
    }
  }

  async function onCreateConsumable() {
    if (!editing || !newConsumable.trim()) return;
    setCreatingConsumable(true);
    setMsg(null);
    try {
      const id = await createConsumable(newConsumable);
      const list = await listConsumables();
      setConsumables(list);
      const c = list.find((x) => x.id === id);
      if (c) setEditing({ ...editing, consumables: [...editing.consumables, { productId: c.id, name: c.name, perPerson: '1', active: c.active }] });
      setNewConsumable('');
    } catch (e) {
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos crear el consumible.') });
    } finally {
      setCreatingConsumable(false);
    }
  }

  const stateBadge = (p: PackageDraft) =>
    p.rewardOnly ? (
      p.active ? <StatusBadge tone="info">Solo premio</StatusBadge> : <StatusBadge status="pausado" />
    ) : p.visible ? (
      <StatusBadge tone="success">Visible al reservar</StatusBadge>
    ) : p.active ? (
      <StatusBadge tone="warning">Activo · oculto</StatusBadge>
    ) : (
      <StatusBadge status="pausado" />
    );

  const cols: Column<PackageDraft>[] = [
    {
      key: 'name',
      header: 'Paquete',
      primary: true,
      render: (p) => (
        <span className={styles.stack}>
          <strong>{p.name}</strong>
          <span>{p.code}</span>
        </span>
      ),
    },
    { key: 'price', header: 'Por persona', strong: true, render: (p) => (p.rewardOnly ? 'Sin precio' : priceLabel(p.price)) },
    { key: 'member', header: 'Socio CARTAQ', render: (p) => (p.rewardOnly ? '—' : p.memberPrice ? priceLabel(p.memberPrice) : 'Precio general') },
    { key: 'cons', header: 'Consumibles', hideOnMobile: true, render: (p) => p.consumables.map((c) => `${c.name} ×${c.perPerson}`).join(', ') || '—' },
    { key: 'status', header: 'Estado', render: stateBadge },
    {
      key: 'actions',
      header: 'Acciones',
      align: 'end',
      render: (p) => (
        <RowActions>
          <IconAction label={`Ver ${p.name}`} icon={<IconEye size={18} />} onClick={() => view(p)} />
          {canEdit && <IconAction label={`Editar ${p.name}`} tone="primary" icon={<IconPencil size={18} />} onClick={() => open(p)} />}
          {canEdit && p.active && <IconAction label={`Desactivar ${p.name}`} tone="danger" icon={<IconClose size={18} />} onClick={() => void deactivate(p)} />}
        </RowActions>
      ),
    },
  ];
  const viewed = viewId ? (packages.find((p) => p.id === viewId) ?? null) : null;

  const available = consumables.filter((c) => !editing?.consumables.some((x) => x.productId === c.id));
  const setLine = (i: number, patch: Partial<PackageDraft['consumables'][number]>) =>
    editing && setEditing({ ...editing, consumables: editing.consumables.map((c, j) => (j === i ? { ...c, ...patch } : c)) });

  return (
    <>
      <title>Paquetes · Panel PCP</title>
      <AdminPageHeader
        title="Paquetes"
        subtitle="Actividades de tiro: precio por persona, qué incluyen y consumibles"
        actions={
          canEdit && (
            <Button iconStart={<IconPlus size={16} />} onClick={() => open(emptyPackage(), true)}>
              Nuevo paquete
            </Button>
          )
        }
      />
      <AdminBody>
        {status === 'error' ? (
          <EmptyState title="No pudimos cargar los paquetes" description={loadError} action={<Button onClick={() => void load()}>Reintentar</Button>} />
        ) : (
          <>
              <div className={styles.tableCard}>
                <DataTable
                  caption="Paquetes"
                  columns={cols}
                  rows={packages}
                  rowKey={(p) => p.id ?? 'nuevo'}
                  onRowClick={view}
                  selectedKey={mode ? (viewId ?? editing?.id ?? undefined) : undefined}
                  empty={
                    <EmptyState
                      title={status === 'loading' ? 'Cargando paquetes…' : 'Aún no hay paquetes'}
                      description={status === 'loading' ? undefined : canEdit ? 'Crea el primero con «Nuevo paquete».' : undefined}
                    />
                  }
                />
              </div>

            <AdminDrawer
              open={mode === 'ver' && Boolean(viewed)}
              eyebrow="Ver paquete"
              title={viewed?.name ?? ''}
              resetKey={`ver-${viewId}`}
              onClose={() => void closeDrawer()}
              footer={
                viewed && (
                  <>
                    <Button variant="secondary" onClick={() => void closeDrawer()}>
                      Cerrar
                    </Button>
                    {canEdit && (
                      <Button iconStart={<IconPencil size={16} />} onClick={() => open(viewed)}>
                        Editar
                      </Button>
                    )}
                  </>
                )
              }
            >
              {viewed && (
                <>
                  <div className={styles.drawerHeadRow}>{stateBadge(viewed)}</div>
                  <dl className={styles.facts}>
                    <div>
                      <dt>Código</dt>
                      <dd>{viewed.code}</dd>
                    </div>
                    <div>
                      <dt>Precio por persona</dt>
                      <dd>{viewed.rewardOnly ? 'Solo premio (sin precio)' : priceLabel(viewed.price)}</dd>
                    </div>
                    <div>
                      <dt>Socio CARTAQ</dt>
                      <dd>{viewed.memberPrice ? priceLabel(viewed.memberPrice) : 'Precio general'}</dd>
                    </div>
                  </dl>
                  {viewed.description && <p className={styles.preLine}>{viewed.description}</p>}
                  <div className={styles.subsection}>
                    <h3 className={styles.subTitle}>Qué incluye</h3>
                    {viewed.includes ? <Markdown className={styles.md}>{viewed.includes}</Markdown> : <p className={styles.muted}>Sin definir.</p>}
                  </div>
                  <div className={styles.subsection}>
                    <h3 className={styles.subTitle}>Requisitos</h3>
                    {viewed.requirements ? <Markdown className={styles.md}>{viewed.requirements}</Markdown> : <p className={styles.muted}>Sin requisitos.</p>}
                  </div>
                  <div className={styles.subsection}>
                    <h3 className={styles.subTitle}>Consumibles por persona</h3>
                    {viewed.consumables.length === 0 ? (
                      <p className={styles.muted}>Sin consumibles.</p>
                    ) : (
                      <ul className={styles.list}>
                        {viewed.consumables.map((c) => (
                          <li key={c.productId} className={styles.row}>
                            <span>{c.name}{c.active ? '' : ' (inactivo)'}</span>
                            <strong>× {c.perPerson}</strong>
                          </li>
                        ))}
                      </ul>
                    )}
                  </div>
                  {!canEdit && <p className={styles.muted}>Recepción puede consultar los paquetes; solo un Administrador los edita.</p>}
                </>
              )}
            </AdminDrawer>

            <AdminDrawer
              open={mode === 'editar' && Boolean(editing)}
              eyebrow={editing?.id ? 'Editar paquete' : 'Nuevo paquete'}
              title={editing?.name.trim() || (editing?.id ? 'Paquete' : 'Nuevo paquete')}
              resetKey={`editar-${editing?.id ?? 'nuevo'}`}
              onClose={() => void closeDrawer()}
              footer={
                editing && (
                  <>
                    <Button variant="secondary" onClick={() => void closeDrawer()}>
                      Cerrar
                    </Button>
                    {canEdit && (
                      <Button loading={saving} onClick={() => void onSave()}>
                        {editing.id ? 'Guardar paquete' : 'Crear paquete'}
                      </Button>
                    )}
                  </>
                )
              }
            >
              {editing && (
                <>
                  {editing.id && <div className={styles.drawerHeadRow}>{stateBadge(editing)}</div>}
                  {!canEdit && <p className={styles.muted}>Recepción puede consultar los paquetes; solo un Administrador los edita.</p>}
                  <fieldset disabled={!canEdit} className={styles.fieldset}>
                    <TextField
                      label="Nombre"
                      maxLength={200}
                      value={editing.name}
                      onChange={(e) => {
                        const name = e.target.value;
                        setEditing({ ...editing, name, code: codeTouched ? editing.code : suggestCode(name) });
                      }}
                    />
                    <TextField
                      label="Código"
                      hint="Único. Letras, números y guiones (ej. TIRADA-BASICA)."
                      maxLength={80}
                      value={editing.code}
                      onChange={(e) => {
                        setCodeTouched(true);
                        setEditing({ ...editing, code: e.target.value.toUpperCase() });
                      }}
                    />
                    <TextareaField label="Descripción" rows={2} maxLength={4000} value={editing.description} onChange={(e) => setEditing({ ...editing, description: e.target.value })} />
                    <RichTextEditor
                      label="Qué incluye"
                      hint="Se muestra al reservar en lugar de la duración. Usa la lista con viñetas: un punto por cosa incluida."
                      minHeight={120}
                      maxLength={10000}
                      placeholder="Ej. 30 diábolos, renta de rifle, acompañamiento del personal…"
                      value={editing.includes}
                      onChange={(includes) => setEditing((e) => e && { ...e, includes })}
                    />
                    <RichTextEditor
                      label="Requisitos (opcional)"
                      minHeight={90}
                      maxLength={10000}
                      placeholder="Ej. Responsiva firmada por participante"
                      value={editing.requirements}
                      onChange={(requirements) => setEditing((e) => e && { ...e, requirements })}
                    />
                    <Switch
                      label="Solo para premios (no se vende)"
                      showLabel
                      checked={editing.rewardOnly}
                      disabled={!canEdit}
                      onChange={(rewardOnly) => setEditing({ ...editing, rewardOnly, ...(rewardOnly ? { price: '', memberPrice: '' } : {}) })}
                    />
                    {editing.rewardOnly ? (
                      <p className={styles.muted}>
                        No aparece en Reservar, en la portada ni en el mostrador y no lleva precio: solo se usa como premio de la tarjeta de fidelidad (elígelo en Configuración → Tarjeta de fidelidad). Al canjearlo, el cliente elige día, hora y línea.
                      </p>
                    ) : (
                    <div className={styles.grid2}>
                      <TextField
                        label="Precio por persona"
                        hint="Vacío = pendiente."
                        inputMode="decimal"
                        value={editing.price}
                        onChange={(e) => setEditing({ ...editing, price: e.target.value.replace(/[^\d.,]/g, '') })}
                      />
                      <TextField
                        label="Precio socio CARTAQ"
                        hint="Vacío = paga el general."
                        inputMode="decimal"
                        value={editing.memberPrice}
                        onChange={(e) => setEditing({ ...editing, memberPrice: e.target.value.replace(/[^\d.,]/g, '') })}
                      />
                    </div>
                    )}

                    <div>
                      <p className={styles.muted}>Consumibles por persona (se descontarán del inventario al registrar la llegada)</p>
                      <ul className={styles.list}>
                        {editing.consumables.map((c, i) => (
                          <li key={c.productId} className={styles.row}>
                            <span className={styles.stack}>
                              <strong>{c.name}</strong>
                              {!c.active && <span>Inactivo: actívalo en Inventario</span>}
                            </span>
                            <span className={styles.row}>
                              <TextField
                                label={`Cantidad por persona de ${c.name}`}
                                hideLabel
                                inputMode="numeric"
                                value={c.perPerson}
                                onChange={(e) => setLine(i, { perPerson: e.target.value.replace(/\D/g, '') })}
                              />
                              <Button
                                variant="text"
                                aria-label={`Quitar ${c.name}`}
                                onClick={() => setEditing({ ...editing, consumables: editing.consumables.filter((_, j) => j !== i) })}
                              >
                                <IconClose size={16} />
                              </Button>
                            </span>
                          </li>
                        ))}
                      </ul>
                      {available.length > 0 && (
                        <SelectField
                          label="Agregar consumible"
                          value=""
                          placeholder="Elige un consumible…"
                          onChange={(e) => {
                            const c = consumables.find((x) => x.id === e.target.value);
                            if (c) setEditing({ ...editing, consumables: [...editing.consumables, { productId: c.id, name: c.name, perPerson: '1', active: c.active }] });
                          }}
                          options={available.map((c) => ({ value: c.id, label: c.active ? c.name : `${c.name} (inactivo)` }))}
                        />
                      )}
                      <div className={styles.grid2}>
                        <TextField
                          label="Nuevo consumible"
                          placeholder="Ej. Diábolos .22, Blanco de papel"
                          maxLength={200}
                          value={newConsumable}
                          onChange={(e) => setNewConsumable(e.target.value)}
                        />
                        <Button variant="secondary" iconStart={<IconPlus size={16} />} loading={creatingConsumable} disabled={!newConsumable.trim()} onClick={() => void onCreateConsumable()}>
                          Crear y agregar
                        </Button>
                      </div>
                      <p className={styles.muted}>Los consumibles son internos (no se venden). Sus existencias se cargan en Inventario.</p>
                    </div>

                    <Switch
                      label={editing.rewardOnly ? 'Activo (se puede elegir como premio)' : 'Activo (se puede elegir al reservar)'}
                      showLabel
                      checked={editing.active}
                      disabled={!canEdit}
                      onChange={(active) => setEditing({ ...editing, active })}
                    />
                  </fieldset>
                  {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}
                  {/* F36: los extras se guardan aparte (lista completa con su versión); requieren el paquete creado. */}
                  {editing.rewardOnly ? null : editing.id ? (
                    // La versión de los extras es la del paquete: al guardar el paquete se recargan con la versión nueva.
                    <PackageExtrasSection key={editing.version ?? 'nuevo'} packageId={editing.id} canEdit={canEdit}
                      onDirtyChange={setExtrasDirty}
                      onVersion={(version) => {
                        setEditing((e) => e && { ...e, version });
                        setBaseline((b) => (b ? JSON.stringify({ ...JSON.parse(b), version }) : b));
                        void load();
                      }}
                    />
                  ) : (
                    <p className={styles.muted}>Crea el paquete para agregarle extras con costo (tipo de rifle, mira, etc.).</p>
                  )}
                  <p className={styles.muted}>Pendiente con el cliente: nombres, precios y consumibles exactos de cada paquete. Los paquetes no se borran (los usan las reservas): desactívalos.</p>
                </>
              )}
            </AdminDrawer>
          </>
        )}
      </AdminBody>
    </>
  );
}
