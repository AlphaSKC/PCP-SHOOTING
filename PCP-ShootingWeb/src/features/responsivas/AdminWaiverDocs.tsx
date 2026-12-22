import { MINOR_WAIVER_MARKDOWN, MINOR_WAIVER_TITLE } from './textos';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Button, FormAlert, ListPager, StatusBadge, Switch, TextField } from '@/components/ui';
import { IconEye, IconPlus } from '@/components/icons/icons';
import { when } from '@/features/admin/format';
import { RichTextEditor } from '@/features/admin/RichTextEditor';
import { AdminDrawer, IconAction, RowActions, Section } from '@/features/admin/ui';
import { Markdown } from '@/features/blog/Markdown';
import { ApiError } from '@/lib/api';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import shared from '@/pages/admin/AdminShared.module.css';
import { AUDIENCE_LABEL, createWaiverDoc, getActiveWaiver, listWaiverDocs, setActiveWaiver, type ActiveDoc, type AdminWaiverDoc, type WaiverDoc } from './api';
import styles from './Responsivas.module.css';

const PAGE = 5;
type Audience = 'Adultos' | 'Menores';
type Draft = { code: string; title: string; markdown: string; official: boolean; approvalRef: string; audience: Audience; place: string };
const blankDraft = (audience: Audience = 'Menores'): Draft => ({ code: '', title: '', markdown: '', official: false, approvalRef: '', audience, place: '' });
const DEMO: Draft = {
  code: 'demo-menores-1',
  title: 'Responsiva de demostración (menores)',
  markdown: 'DOCUMENTO DE PRUEBA. Texto pendiente del cliente; no habilita admisión.',
  official: false,
  approvalRef: '',
  audience: 'Menores',
  place: '',
};
/** Activo de cada tipo (F38). */
const activeOf = (a: ActiveDoc | null, audience: Audience): WaiverDoc | null => (audience === 'Adultos' ? (a?.adults ?? null) : (a?.minors ?? null));

/**
 * Configuración → Cartas responsivas (Administrador). Versiones inmutables (no se editan ni borran: una corrección es otra versión),
 * documento activo para nuevas firmas y pausa. Un documento de prueba nunca habilita la llegada.
 */
export function AdminWaiverDocs() {
  const [docs, setDocs] = useState<AdminWaiverDoc[] | null>(null);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [active, setActive] = useState<ActiveDoc | null>(null);
  const [missing, setMissing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [view, setView] = useState<AdminWaiverDoc | null>(null);
  const [draft, setDraft] = useState<Draft | null>(null);
  // Cambia al cargar una plantilla para que el editor muestre el texto nuevo.
  const [editorKey, setEditorKey] = useState(0);
  const [busy, setBusy] = useState(false);
  const [msg, setMsg] = useState<string | null>(null);
  const op = useRef<{ sig: string; id: string } | null>(null);

  const load = useCallback(async (p = page) => {
    setError(null);
    try {
      const [list, a] = await Promise.all([listWaiverDocs(p, PAGE), getActiveWaiver()]);
      setDocs(list.elementos);
      setTotal(list.total);
      setActive(a);
    } catch (e) {
      if (e instanceof ApiError && e.missingRoute) setMissing(true);
      else setError(e instanceof ApiError ? e.message : 'No pudimos cargar las responsivas.');
    }
  }, [page]);

  useEffect(() => {
    void load(page);
  }, [load, page]);

  /** F38: activa el documento de su tipo, o pausa (`d=null`) las firmas de ese tipo. */
  async function activate(audience: Audience, d: AdminWaiverDoc | null) {
    if (!active) return;
    const who = audience === 'Adultos' ? 'los adultos' : 'los menores de edad';
    const ok = await confirmDialog(
      d
        ? {
            title: `¿Usar «${d.title}» para ${who}?`,
            message: d.official
              ? 'Es el texto oficial: las reservas nuevas lo firmarán y, aprobado por Recepción, habilita la llegada. Las reservas que ya firmaron otra versión la conservan.'
              : 'Es un documento DE PRUEBA: sirve para probar la firma, pero nunca habilita la llegada.',
            confirmLabel: 'Usar este documento',
          }
        : {
            title: `¿Pausar las firmas de ${who}?`,
            message: `Ningún participante de ese tipo podrá empezar a firmar hasta que elijas otro documento (y su llegada queda bloqueada). Lo ya firmado se conserva.`,
            confirmLabel: 'Pausar',
            tone: 'danger',
          },
    );
    if (!ok) return;
    try {
      setActive(await setActiveWaiver(active.version, audience, d?.id ?? null));
      toast.success(d ? `«${d.title}» es el documento activo para ${who}.` : `Firmas de ${who} pausadas.`);
    } catch (e) {
      toast.error(e instanceof ApiError ? e.message : 'No pudimos cambiar el documento activo.');
      if (e instanceof ApiError && e.status === 409) void load();
    }
  }

  async function create() {
    if (!draft) return;
    if (!draft.code.trim()) return setMsg('Escribe el código de la versión (por ejemplo oficial-2027-01).');
    if (!draft.title.trim()) return setMsg('Escribe el título.');
    if (draft.markdown.trim().length < 20) return setMsg('El texto debe tener al menos 20 caracteres.');
    if (draft.official && !draft.approvalRef.trim()) return setMsg('Para un texto oficial anota la referencia de la aprobación del cliente (correo, fecha, folio…).');
    if (draft.official) {
      const ok = await confirmDialog({
        title: '¿Registrar como texto OFICIAL?',
        message: 'Solo hazlo con el texto aprobado por el cliente. Las versiones no se pueden editar ni borrar: una corrección será otra versión.',
        confirmLabel: 'Registrar oficial',
      });
      if (!ok) return;
    }
    const sig = JSON.stringify(draft);
    if (op.current?.sig !== sig) op.current = { sig, id: crypto.randomUUID() };
    setBusy(true);
    setMsg(null);
    try {
      const d = await createWaiverDoc({ operationId: op.current.id, ...draft });
      toast.success(`Versión «${d.code}» creada. Elige «Usar» para activarla.`);
      setDraft(null);
      op.current = null;
      setPage(1);
      void load(1);
    } catch (e) {
      setMsg(e instanceof ApiError ? e.message : 'No pudimos crear la versión.');
    } finally {
      setBusy(false);
    }
  }

  const activeIds = new Set([active?.adults?.id, active?.minors?.id].filter(Boolean) as string[]);

  return (
    <Section
      title="Cartas responsivas"
      actions={
        !missing && (
          <Button iconStart={<IconPlus size={16} />} onClick={() => { setMsg(null); setDraft(docs && docs.length === 0 ? { ...DEMO } : blankDraft()); }}>
            Nueva versión
          </Button>
        )
      }
    >
      {missing ? (
        <p className={shared.muted}>Pendiente: la API de responsivas aún no está publicada.</p>
      ) : error ? (
        <>
          <FormAlert inline>{error}</FormAlert>
          <Button variant="secondary" onClick={() => void load()}>
            Reintentar
          </Button>
        </>
      ) : !docs ? (
        <p className={shared.muted}>Cargando…</p>
      ) : (
        <>
          {/* F38: un documento activo por tipo; la edad en la fecha de la actividad decide cuál firma cada participante. */}
          <ul className={shared.list}>
            {(['Menores', 'Adultos'] as const).map((aud) => {
              const a = activeOf(active, aud);
              return (
                <li key={aud} className={shared.row}>
                  <span className={shared.stack}>
                    <strong>{AUDIENCE_LABEL[aud]}</strong>
                    <span>
                      {aud === 'Adultos'
                        ? active?.adultsRequired
                          ? 'El servidor está configurado para exigir carta a los adultos (Responsivas:AdultosRequierenResponsiva = true). El club decidió que no firman: pide a Kevin apagarlo.'
                          : a
                            ? `${a.title} activo, pero los adultos no firman (decisión del club): páusalo.`
                            : 'No firman carta responsiva (decisión del club, 22 dic).'
                        : a
                          ? `${a.title} (${a.code}) · ${a.official ? 'oficial' : 'de prueba: no habilita llegadas'}${a.place ? ` · ${a.place}` : ''}`
                          : 'Sin documento activo: ningún menor puede firmar y su llegada queda bloqueada.'}
                    </span>
                  </span>
                  {a && (
                    <Button variant="text" onClick={() => void activate(aud, null)}>
                      Pausar
                    </Button>
                  )}
                </li>
              );
            })}
          </ul>

          {docs.length === 0 ? (
            <p className={shared.muted}>Aún no hay versiones. Empieza con un documento de prueba mientras llega el texto oficial del cliente.</p>
          ) : (
            <ul className={styles.people}>
              {docs.map((d) => (
                <li key={d.id} className={styles.person}>
                  <div className={styles.personHead}>
                    <span>
                      <strong>{d.title}</strong>
                      <small>
                        {d.code} · {when(d.createdUtc)}
                      </small>
                    </span>
                    <RowActions>
                      <StatusBadge tone="neutral">{AUDIENCE_LABEL[d.audience]}</StatusBadge>
                      <StatusBadge tone={d.official ? 'info' : 'neutral'}>{d.official ? 'Oficial' : 'Prueba'}</StatusBadge>
                      {activeIds.has(d.id) && <StatusBadge tone="success">Activo</StatusBadge>}
                      <IconAction label={`Ver ${d.title}`} icon={<IconEye size={18} />} onClick={() => setView(d)} />
                    </RowActions>
                  </div>
                  {!activeIds.has(d.id) && d.audience === 'Menores' && (
                    <Button variant="secondary" onClick={() => void activate('Menores', d)}>
                      Usar para menores
                    </Button>
                  )}
                </li>
              ))}
            </ul>
          )}
          <ListPager page={page} totalPages={Math.max(1, Math.ceil(total / PAGE))} range={`${(page - 1) * PAGE + 1}–${Math.min(page * PAGE, total)} de ${total}`} onChange={setPage} label="Páginas de versiones" />

        </>
      )}

      <AdminDrawer open={Boolean(view)} eyebrow="Responsiva" title={view?.title ?? ''} resetKey={`resp-${view?.id}`} onClose={() => setView(null)}>
        {view && (
          <>
            <div className={shared.drawerHeadRow}>
              <StatusBadge tone="neutral">{AUDIENCE_LABEL[view.audience]}</StatusBadge>
              <StatusBadge tone={view.official ? 'info' : 'neutral'}>{view.official ? 'Oficial' : 'Prueba'}</StatusBadge>
              {activeIds.has(view.id) && <StatusBadge tone="success">Activo</StatusBadge>}
            </div>
            <dl className={shared.facts}>
              <div>
                <dt>Código</dt>
                <dd>{view.code}</dd>
              </div>
              <div>
                <dt>Creado</dt>
                <dd>{when(view.createdUtc)}</dd>
              </div>
              <div>
                <dt>Lugar</dt>
                <dd>{view.place ?? 'Se pide al firmar'}</dd>
              </div>
              {view.approvalRef && (
                <div>
                  <dt>Aprobación del cliente</dt>
                  <dd>{view.approvalRef}</dd>
                </div>
              )}
            </dl>
            <Markdown className={shared.md}>{view.markdown}</Markdown>
            <p className={styles.hash}>Huella del texto: {view.hash}</p>
          </>
        )}
      </AdminDrawer>

      <AdminDrawer
        open={Boolean(draft)}
        eyebrow="Nueva versión"
        title={draft?.title.trim() || 'Carta responsiva'}
        resetKey="resp-nueva"
        onClose={() => setDraft(null)}
        footer={
          draft && (
            <>
              <Button variant="secondary" disabled={busy} onClick={() => setDraft(null)}>
                Cancelar
              </Button>
              <Button loading={busy} onClick={() => void create()}>
                Crear versión
              </Button>
            </>
          )
        }
      >
        {draft && (
          <>
            <p className={shared.muted}>Las versiones no se editan ni se borran: una corrección se registra como otra versión.</p>
            {msg && <FormAlert>{msg}</FormAlert>}
            <p className={shared.muted}>
              <strong>Para menores de edad</strong> (la firma su madre, padre o tutor). Los adultos no firman carta responsiva (decisión del club, 22 dic).
            </p>
            <TextField label="Código de la versión" hint="Único. Ej. menores-oficial-1, adultos-demo-1." maxLength={80} value={draft.code} onChange={(e) => setDraft({ ...draft, code: e.target.value })} />
            <TextField label="Título" maxLength={200} value={draft.title} onChange={(e) => setDraft({ ...draft, title: e.target.value })} />
            <div className={shared.stack}>
              <Button
                variant="secondary"
                onClick={() => {
                  setDraft({ ...draft, audience: 'Menores', code: draft.code || 'menores-oficial-1', title: MINOR_WAIVER_TITLE, markdown: MINOR_WAIVER_MARKDOWN });
                  setEditorKey((k) => k + 1);
                }}
              >
                Cargar texto del cliente (menores de edad)
              </Button>
              <p className={shared.muted}>
                Texto entregado por el club el 21 dic, solo para menores. Al firmarlo se piden los datos de la carta: alergias o medicamentos, parentesco, teléfono e
                identificación del tutor y un contacto de emergencia. No lo uses como base para la versión de adultos.
              </p>
            </div>
            <RichTextEditor key={editorKey} label="Texto de la carta" hint="Es lo que el cliente lee antes de firmar." minHeight={260} maxLength={60000} value={draft.markdown} onChange={(markdown) => setDraft({ ...draft, markdown })} />
            <TextField
              label="Lugar de la actividad (opcional)"
              hint="Si la sede es siempre la misma, escríbela aquí y no se pedirá al firmar. Vacío = se pide en cada firma. Para cambiarla, crea otra versión."
              maxLength={120}
              value={draft.place}
              onChange={(e) => setDraft({ ...draft, place: e.target.value })}
            />
            <Switch label="Texto oficial aprobado por el cliente" showLabel checked={draft.official} onChange={(official) => setDraft({ ...draft, official })} />
            {draft.official ? (
              <TextField
                label="Referencia de la aprobación del cliente"
                hint="Correo, fecha o folio con el que el cliente aprobó este texto."
                maxLength={500}
                value={draft.approvalRef}
                onChange={(e) => setDraft({ ...draft, approvalRef: e.target.value })}
              />
            ) : (
              <p className={styles.demo}>De prueba: sirve para probar el flujo de firma, pero nunca habilita la llegada.</p>
            )}
          </>
        )}
      </AdminDrawer>
    </Section>
  );
}
