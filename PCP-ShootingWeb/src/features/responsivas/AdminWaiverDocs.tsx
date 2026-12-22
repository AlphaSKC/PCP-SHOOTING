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
import { createWaiverDoc, getActiveWaiver, listWaiverDocs, setActiveWaiver, type ActiveDoc, type AdminWaiverDoc } from './api';
import styles from './Responsivas.module.css';

const PAGE = 5;
type Draft = { code: string; title: string; markdown: string; official: boolean; approvalRef: string };
const DEMO: Draft = {
  code: 'demo-1',
  title: 'Responsiva de demostración',
  markdown: 'DOCUMENTO DE PRUEBA. Texto pendiente del cliente; no habilita admisión.',
  official: false,
  approvalRef: '',
};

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

  async function activate(d: AdminWaiverDoc | null) {
    if (!active) return;
    const ok = await confirmDialog(
      d
        ? {
            title: `¿Usar «${d.title}» para nuevas firmas?`,
            message: d.official
              ? 'Es el texto oficial: las reservas nuevas lo firmarán y, aprobado por Recepción, habilita la llegada. Las reservas que ya firmaron otra versión la conservan.'
              : 'Es un documento DE PRUEBA: sirve para probar la firma, pero nunca habilita la llegada.',
            confirmLabel: 'Usar este documento',
          }
        : {
            title: '¿Pausar las firmas en línea?',
            message: 'Nadie podrá empezar a firmar en reservas nuevas hasta que elijas otro documento. Lo ya firmado se conserva.',
            confirmLabel: 'Pausar',
            tone: 'danger',
          },
    );
    if (!ok) return;
    try {
      setActive(await setActiveWaiver(active.version, d?.id ?? null));
      toast.success(d ? `«${d.title}» es el documento activo.` : 'Firmas en línea pausadas.');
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

  const activeId = active?.doc?.id ?? null;

  return (
    <Section
      title="Cartas responsivas"
      actions={
        !missing && (
          <Button iconStart={<IconPlus size={16} />} onClick={() => { setMsg(null); setDraft(docs && docs.length === 0 ? { ...DEMO } : { code: '', title: '', markdown: '', official: false, approvalRef: '' }); }}>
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
          <p className={shared.muted}>
            {active?.doc ? (
              <>
                Activo para nuevas firmas: <strong>{active.doc.title}</strong> ({active.doc.code}) ·{' '}
                {active.doc.official ? 'oficial' : 'de prueba: no habilita llegadas'}
              </>
            ) : (
              'Ningún documento activo: nadie puede firmar en línea.'
            )}
          </p>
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
                      <StatusBadge tone={d.official ? 'info' : 'neutral'}>{d.official ? 'Oficial' : 'Prueba'}</StatusBadge>
                      {d.id === activeId && <StatusBadge tone="success">Activo</StatusBadge>}
                      <IconAction label={`Ver ${d.title}`} icon={<IconEye size={18} />} onClick={() => setView(d)} />
                    </RowActions>
                  </div>
                  {d.id !== activeId && (
                    <Button variant="secondary" onClick={() => void activate(d)}>
                      Usar para nuevas firmas
                    </Button>
                  )}
                </li>
              ))}
            </ul>
          )}
          <ListPager page={page} totalPages={Math.max(1, Math.ceil(total / PAGE))} range={`${(page - 1) * PAGE + 1}–${Math.min(page * PAGE, total)} de ${total}`} onChange={setPage} label="Páginas de versiones" />
          {activeId && (
            <Button variant="text" onClick={() => void activate(null)}>
              Pausar firmas en línea
            </Button>
          )}
        </>
      )}

      <AdminDrawer open={Boolean(view)} eyebrow="Responsiva" title={view?.title ?? ''} resetKey={`resp-${view?.id}`} onClose={() => setView(null)}>
        {view && (
          <>
            <div className={shared.drawerHeadRow}>
              <StatusBadge tone={view.official ? 'info' : 'neutral'}>{view.official ? 'Oficial' : 'Prueba'}</StatusBadge>
              {view.id === activeId && <StatusBadge tone="success">Activo</StatusBadge>}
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
            <TextField label="Código de la versión" hint="Único. Ej. demo-1, oficial-2027-01." maxLength={80} value={draft.code} onChange={(e) => setDraft({ ...draft, code: e.target.value })} />
            <TextField label="Título" maxLength={200} value={draft.title} onChange={(e) => setDraft({ ...draft, title: e.target.value })} />
            <div className={shared.stack}>
              <Button
                variant="secondary"
                onClick={() => {
                  setDraft({ ...draft, code: draft.code || 'menores-oficial-1', title: MINOR_WAIVER_TITLE, markdown: MINOR_WAIVER_MARKDOWN });
                  setEditorKey((k) => k + 1);
                }}
              >
                Cargar texto del cliente (menores de edad)
              </Button>
              <p className={shared.muted}>
                Texto entregado por el club el 21 dic. Es solo para menores: mientras la API tenga un único documento activo para todos (F38 pendiente), activarlo
                haría que los adultos también firmen la carta de menores.
              </p>
            </div>
            <RichTextEditor key={editorKey} label="Texto de la carta" hint="Es lo que el cliente lee antes de firmar." minHeight={260} maxLength={60000} value={draft.markdown} onChange={(markdown) => setDraft({ ...draft, markdown })} />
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
