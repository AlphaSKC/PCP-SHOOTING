import { useCallback, useEffect, useRef, useState } from 'react';
import { Button, DataTable, EmptyState, FormAlert, ListPager, Photo, StatusBadge, Switch, TextareaField, TextField, type Column } from '@/components/ui';
import { IconGrid, IconPencil, IconPlus } from '@/components/icons/icons';
import { AdminDrawer, IconAction, RowActions, Section, UploadDrop } from '@/features/admin/ui';
import { ApiError } from '@/lib/api';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import shared from '@/pages/admin/AdminShared.module.css';
import { albumsGestion, crearFoto, fotosGestion, guardarAlbum, guardarFoto, subirFoto, type Album, type Foto } from './api';
import styles from './GaleriaAdmin.module.css';

const PAGE = 20; // tamaño de página de la API (álbumes y fotos)
const errorText = (e: unknown) => (e instanceof ApiError ? e.message : 'No pudimos completar la operación. Intenta de nuevo.');
const vacio = (): Album => ({ id: '', nombre: '', descripcion: '', orden: 0, publicado: false, version: '' });
const rango = (pagina: number, total: number) => (total ? `${(pagina - 1) * PAGE + 1}–${Math.min(pagina * PAGE, total)} de ${total}` : '');
type Carga = { id: string; albumId: string; archivo: File; fotoId?: string; operacion: string; estado: 'pendiente' | 'cargando' | 'error' | 'lista'; error?: string; conflicto?: boolean };

/**
 * Contenido → Galería. Patrón del panel (14 dic): lista de álbumes a todo el ancho; el álbum se edita en un panel lateral
 * y sus fotos (subir, título, texto alternativo, orden, publicar) en otro. La API no borra álbumes ni fotos: se ocultan.
 */
export function AdminGaleria() {
  const [albums, setAlbums] = useState<Album[]>([]);
  const [total, setTotal] = useState(0);
  const [pagina, setPagina] = useState(1);
  const [cargando, setCargando] = useState(true);
  const [error, setError] = useState('');
  const [revision, setRevision] = useState(0);
  const [modo, setModo] = useState<'album' | 'fotos' | null>(null);
  const [album, setAlbum] = useState<Album>(vacio);
  const [base, setBase] = useState('');
  const [guardando, setGuardando] = useState(false);
  const [subiendo, setSubiendo] = useState(false);
  const refrescar = useCallback(() => setRevision((n) => n + 1), []);

  useEffect(() => {
    let viva = true;
    setCargando(true);
    albumsGestion(pagina)
      .then((p) => {
        if (!viva) return;
        setAlbums(p.elementos);
        setTotal(p.total);
        setError('');
      })
      .catch((e) => viva && setError(errorText(e)))
      .finally(() => viva && setCargando(false));
    return () => {
      viva = false;
    };
  }, [pagina, revision]);

  function editar(a: Album) {
    setAlbum(a);
    setBase(JSON.stringify(a));
    setModo('album');
  }

  function verFotos(a: Album) {
    setAlbum(a);
    setModo('fotos');
  }

  /** Pregunta antes de perder cambios del álbum o una carga de fotos en curso. */
  async function puedeSalir() {
    if (modo === 'album' && JSON.stringify(album) !== base) {
      return confirmDialog({ title: '¿Descartar los cambios?', message: 'Hay cambios sin guardar en este álbum.', confirmLabel: 'Descartar', cancelLabel: 'Seguir editando', tone: 'danger' });
    }
    if (modo === 'fotos' && subiendo) {
      return confirmDialog({ title: '¿Salir mientras se suben las fotos?', message: 'Las fotos que falten no se subirán y no podrás reintentarlas desde aquí.', confirmLabel: 'Salir', cancelLabel: 'Esperar', tone: 'danger' });
    }
    return true;
  }

  async function cerrar() {
    if (!(await puedeSalir())) return;
    setModo(null);
  }

  /** Del editor a las fotos: sin cambios guardados se vuelve a la versión guardada. */
  async function irAFotos() {
    if (!(await puedeSalir())) return;
    if (base) setAlbum(JSON.parse(base) as Album);
    setModo('fotos');
  }

  /** De las fotos al editor del álbum. */
  async function editarDesdeFotos() {
    if (!(await puedeSalir())) return;
    editar(album);
  }

  async function guardar() {
    if (guardando) return;
    if (!album.nombre.trim()) return toast.error('Escribe el nombre del álbum.');
    setGuardando(true);
    try {
      const nuevo = !album.id;
      const a = await guardarAlbum({ ...album, id: album.id || undefined });
      refrescar();
      if (nuevo) {
        toast.success('Álbum creado. Ahora sube sus fotos.');
        setAlbum(a);
        setModo('fotos');
      } else {
        toast.success(`«${a.nombre}» se guardó.`);
        setModo(null);
      }
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        refrescar();
        toast.error('El álbum cambió mientras lo editabas. Ábrelo de nuevo desde la lista para ver su versión actual.');
      } else toast.error(errorText(e));
    } finally {
      setGuardando(false);
    }
  }

  const cols: Column<Album>[] = [
    {
      key: 'nombre',
      header: 'Álbum',
      primary: true,
      render: (a) => (
        <span className={shared.stack}>
          <strong className={shared.wrapAny}>{a.nombre}</strong>
          {a.descripcion && <span>{a.descripcion}</span>}
        </span>
      ),
    },
    { key: 'estado', header: 'Estado', render: (a) => (a.publicado ? <StatusBadge tone="success">Publicado</StatusBadge> : <StatusBadge tone="neutral">Oculto</StatusBadge>) },
    { key: 'orden', header: 'Orden', render: (a) => a.orden },
    {
      key: 'acciones',
      header: 'Acciones',
      align: 'end',
      render: (a) => (
        <RowActions>
          <IconAction label={`Fotos de ${a.nombre}`} icon={<IconGrid size={18} />} onClick={() => verFotos(a)} />
          <IconAction label={`Editar ${a.nombre}`} tone="primary" icon={<IconPencil size={18} />} onClick={() => editar(a)} />
        </RowActions>
      ),
    },
  ];

  return (
    <Section
      title="Galería"
      actions={
        <Button iconStart={<IconPlus size={16} />} onClick={() => editar(vacio())}>
          Nuevo álbum
        </Button>
      }
    >
      <p className={shared.muted}>Un álbum aparece en /galeria cuando está publicado y tiene fotos publicadas; la primera por orden es su portada. La API no borra: para quitar algo, ocúltalo.</p>
      {error ? (
        <EmptyState title="No pudimos cargar la galería" description={error} action={<Button onClick={refrescar}>Reintentar</Button>} />
      ) : (
        <div className={shared.tableCard}>
          <DataTable
            caption="Álbumes de la galería"
            columns={cols}
            rows={albums}
            rowKey={(a) => a.id}
            onRowClick={verFotos}
            selectedKey={modo ? album.id || undefined : undefined}
            empty={<p className={shared.empty}>{cargando ? 'Cargando álbumes…' : 'Aún no hay álbumes. Crea el primero con «Nuevo álbum».'}</p>}
          />
          <div className={shared.pager}>
            <ListPager page={pagina} totalPages={Math.max(1, Math.ceil(total / PAGE))} range={rango(pagina, total)} onChange={setPagina} label="Páginas de álbumes" />
          </div>
        </div>
      )}

      <AdminDrawer
        open={modo === 'album'}
        eyebrow={album.id ? 'Editar álbum' : 'Nuevo álbum'}
        title={album.nombre.trim() || (album.id ? 'Álbum' : 'Nuevo álbum')}
        resetKey={`album-${album.id || 'nuevo'}`}
        onClose={() => void cerrar()}
        footer={
          <>
            <Button variant="secondary" disabled={guardando} onClick={() => void cerrar()}>
              Cancelar
            </Button>
            <Button loading={guardando} onClick={() => void guardar()}>
              {album.id ? 'Guardar cambios' : 'Crear álbum'}
            </Button>
          </>
        }
      >
        <TextField label="Nombre" required maxLength={120} value={album.nombre} onChange={(e) => setAlbum((a) => ({ ...a, nombre: e.target.value }))} />
        <TextareaField label="Descripción" maxLength={500} value={album.descripcion ?? ''} onChange={(e) => setAlbum((a) => ({ ...a, descripcion: e.target.value }))} />
        <TextField label="Orden" hint="Los álbumes se muestran de menor a mayor." type="number" min={0} step={1} max={2147483647} value={album.orden} onChange={(e) => setAlbum((a) => ({ ...a, orden: Number(e.target.value) }))} />
        <Switch label="Álbum publicado (visible en /galeria)" showLabel checked={album.publicado} onChange={(v) => setAlbum((a) => ({ ...a, publicado: v }))} />
        {album.id && (
          <Button variant="secondary" iconStart={<IconGrid size={16} />} onClick={() => void irAFotos()}>
            Ver y subir fotos
          </Button>
        )}
      </AdminDrawer>

      <AdminDrawer
        open={modo === 'fotos' && Boolean(album.id)}
        eyebrow={album.publicado ? 'Fotos · álbum publicado' : 'Fotos · álbum oculto'}
        title={album.nombre}
        resetKey={`fotos-${album.id}`}
        onClose={() => void cerrar()}
        headerActions={
          <RowActions>
            <IconAction label="Editar álbum" tone="primary" icon={<IconPencil size={18} />} onClick={() => void editarDesdeFotos()} />
          </RowActions>
        }
      >
        {album.id && <AlbumFotos key={album.id} albumId={album.id} onBusy={setSubiendo} />}
      </AdminDrawer>
    </Section>
  );
}

/** Fotos de un álbum: subir varias (quedan ocultas) y editar cada una. */
function AlbumFotos({ albumId, onBusy }: { albumId: string; onBusy: (busy: boolean) => void }) {
  const [fotos, setFotos] = useState<Foto[] | null>(null);
  const [total, setTotal] = useState(0);
  const [pagina, setPagina] = useState(1);
  const [revision, setRevision] = useState(0);
  const [cargas, setCargas] = useState<Carga[]>([]);
  const [ocupado, setOcupado] = useState(false);
  const bloqueo = useRef(false);
  useEffect(() => {
    onBusy(ocupado);
    return () => onBusy(false);
  }, [ocupado, onBusy]);
  const refrescar = useCallback(() => setRevision((n) => n + 1), []);

  useEffect(() => {
    let viva = true;
    fotosGestion(albumId, pagina).then(
      (p) => {
        if (!viva) return;
        setFotos(p.elementos);
        setTotal(p.total);
      },
      (e) => viva && toast.error(errorText(e)),
    );
    return () => {
      viva = false;
    };
  }, [albumId, pagina, revision]);

  /** Al elegir archivos se suben de inmediato. */
  function agregar(files: File[]) {
    if (!files.length) return;
    const nuevas: Carga[] = files.map((archivo) => ({ id: crypto.randomUUID(), albumId, archivo, operacion: crypto.randomUUID(), estado: 'pendiente' as const }));
    setCargas((a) => [...a, ...nuevas]);
    if (!bloqueo.current) void procesar(nuevas);
  }

  async function procesar(lista: Carga[]) {
    if (bloqueo.current) return;
    bloqueo.current = true;
    setOcupado(true);
    let subidas = 0;
    for (const carga of lista) {
      const actualizar = (datos: Partial<Carga>) => setCargas((a) => a.map((c) => (c.id === carga.id ? { ...c, ...datos } : c)));
      actualizar({ estado: 'cargando', error: undefined });
      try {
        if (carga.archivo.size > 5 * 1024 * 1024 || carga.archivo.size === 0 || !/\.(png|jpe?g|webp)$/i.test(carga.archivo.name)) throw new Error('Usa JPG, PNG o WebP de hasta 5 MB, con contenido válido.');
        let fotoId = carga.fotoId;
        if (!fotoId) {
          const titulo = carga.archivo.name.replace(/\.[^.]+$/, '').trim() || 'Fotografía';
          const foto = await crearFoto(carga.albumId, titulo, carga.id);
          fotoId = foto.id;
          actualizar({ fotoId });
        }
        const operacion = carga.conflicto ? crypto.randomUUID() : carga.operacion;
        actualizar({ operacion, conflicto: false });
        await subirFoto(fotoId, carga.archivo, operacion);
        actualizar({ estado: 'lista' });
        subidas++;
      } catch (e) {
        if (!(e instanceof ApiError)) toast.error(e instanceof Error ? e.message : errorText(e));
        actualizar({ estado: 'error', error: e instanceof ApiError ? e.message : e instanceof Error ? e.message : errorText(e), conflicto: e instanceof ApiError && e.status === 409 });
      }
    }
    refrescar();
    bloqueo.current = false;
    setOcupado(false);
    if (subidas > 0) toast.info(`${subidas === 1 ? 'La foto quedó OCULTA' : `${subidas} fotos quedaron OCULTAS`}. Para que se vea en /galeria: activa «Foto publicada» y pulsa «Guardar foto».`);
  }

  return (
    <>
      {ocupado ? (
        <p role="status" className={shared.muted}>
          Subiendo fotografías… no cierres este panel.
        </p>
      ) : (
        <UploadDrop title="Agregar fotografías" hint="JPG, PNG o WebP · hasta 5 MB cada una · puedes elegir varias" accept="image/jpeg,image/png,image/webp" multiple onFiles={agregar} />
      )}
      {cargas.length > 0 && (
        <ul className={styles.list}>
          {cargas.map((c) => (
            <li key={c.id} className={styles.job}>
              <span>
                {c.archivo.name} — {c.estado === 'lista' ? 'Cargada ✓' : c.estado === 'cargando' ? 'Subiendo…' : c.estado === 'error' ? 'No se completó' : 'En espera'}
              </span>
              {c.error && <p role="alert">{c.error}</p>}
              {c.estado === 'error' && (
                <Button variant="secondary" disabled={ocupado} onClick={() => void procesar([c])}>
                  {c.conflicto ? 'Reintentar con versión actual' : 'Reintentar carga'}
                </Button>
              )}
            </li>
          ))}
        </ul>
      )}
      <div className={shared.subsection}>
        <h3 className={shared.subTitle}>Fotografías {total ? `(${total})` : ''}</h3>
        {fotos === null ? (
          <p className={shared.muted}>Cargando fotos…</p>
        ) : fotos.length === 0 ? (
          <p className={shared.muted}>Este álbum aún no tiene fotos. Agrega las primeras arriba.</p>
        ) : (
          <div className={styles.photos}>
            {fotos.map((f) => (
              <FotoEditor key={f.id + f.version} foto={f} disabled={ocupado} onSaved={refrescar} />
            ))}
          </div>
        )}
        <ListPager page={pagina} totalPages={Math.max(1, Math.ceil(total / PAGE))} range={rango(pagina, total)} onChange={setPagina} label="Páginas de fotos" />
      </div>
    </>
  );
}

function FotoEditor({ foto, disabled, onSaved }: { foto: Foto; disabled: boolean; onSaved: () => void }) {
  const [draft, setDraft] = useState(foto);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const reemplazo = useRef<{ archivo: File; operacion: string } | null>(null);
  const [pendiente, setPendiente] = useState(false);
  const editada = draft.titulo !== foto.titulo || draft.textoAlternativo !== foto.textoAlternativo || draft.descripcion !== foto.descripcion || draft.orden !== foto.orden || draft.publicada !== foto.publicada;

  async function cargarImagen() {
    const carga = reemplazo.current;
    if (!carga || busy) return;
    setBusy(true);
    setError('');
    try {
      await subirFoto(foto.id, carga.archivo, carga.operacion);
      reemplazo.current = null;
      setPendiente(false);
      onSaved();
    } catch (e) {
      setError(errorText(e));
      if (e instanceof ApiError && e.status === 409) {
        reemplazo.current = null;
        setPendiente(false);
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <form
      className={styles.photo}
      onSubmit={async (e) => {
        e.preventDefault();
        if (busy) return;
        setBusy(true);
        setError('');
        try {
          const f = await guardarFoto(draft);
          setDraft(f);
          toast.success(f.publicada ? `«${f.titulo}» guardada y publicada.` : `«${f.titulo}» guardada (oculta).`);
          onSaved();
        } catch (err) {
          setError(err instanceof ApiError && err.status === 409 ? 'La foto cambió. Conservamos lo que escribiste; cierra y vuelve a abrir el álbum para ver la versión actual.' : errorText(err));
        } finally {
          setBusy(false);
        }
      }}
    >
      <div className={shared.drawerHeadRow}>{draft.publicada ? <StatusBadge tone="success">Publicada</StatusBadge> : <StatusBadge tone="neutral">Oculta</StatusBadge>}</div>
      {draft.imagenUrl ? <Photo src={draft.imagenUrl} alt={draft.textoAlternativo} /> : <p className={shared.muted}>Imagen pendiente de carga</p>}
      <label className={styles.fileLabel}>
        {draft.imagenUrl ? 'Reemplazar imagen' : 'Cargar imagen'}
        <input
          type="file"
          accept="image/jpeg,image/png,image/webp"
          disabled={busy || disabled || editada}
          onChange={(e) => {
            const archivo = e.target.files?.[0];
            e.target.value = '';
            if (archivo) {
              reemplazo.current = { archivo, operacion: crypto.randomUUID() };
              setPendiente(true);
              void cargarImagen();
            }
          }}
        />
      </label>
      {editada && <p className={shared.muted}>Guarda los datos antes de cambiar la imagen.</p>}
      {pendiente && !busy && (
        <Button type="button" variant="secondary" disabled={disabled || editada} onClick={() => void cargarImagen()}>
          Reintentar imagen
        </Button>
      )}
      <TextField label="Título" value={draft.titulo} required maxLength={150} disabled={busy || disabled} onChange={(e) => setDraft((d) => ({ ...d, titulo: e.target.value }))} />
      <TextField label="Texto alternativo" hint="Describe la foto para lectores de pantalla." value={draft.textoAlternativo} required maxLength={250} disabled={busy || disabled} onChange={(e) => setDraft((d) => ({ ...d, textoAlternativo: e.target.value }))} />
      <TextareaField label="Descripción" value={draft.descripcion ?? ''} maxLength={1000} disabled={busy || disabled} onChange={(e) => setDraft((d) => ({ ...d, descripcion: e.target.value }))} />
      <TextField label="Orden" type="number" min={0} step={1} max={2147483647} required value={draft.orden} disabled={busy || disabled} onChange={(e) => setDraft((d) => ({ ...d, orden: Number(e.target.value) }))} />
      <Switch label="Foto publicada (visible en /galeria)" showLabel checked={draft.publicada} disabled={busy || disabled || !draft.imagenUrl} onChange={(v) => setDraft((d) => ({ ...d, publicada: v }))} />
      {!draft.imagenUrl && <p className={shared.muted}>Primero sube la imagen; después podrás publicarla.</p>}
      {error && <FormAlert inline>{error}</FormAlert>}
      <Button type="submit" loading={busy} disabled={disabled}>
        Guardar foto
      </Button>
    </form>
  );
}
