using Microsoft.EntityFrameworkCore;
using System.Data;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Persistence.Services;

public sealed class ProductosPersistence(PcpShootingDbContext db) : IProductosPersistence
{
    public async Task<IReadOnlyList<OpcionProductoConsulta>> ConsultarOpcionesAsync(Guid id,CancellationToken ct)=>
        (await ConsultasOpciones.CargarAsync(db,[id],false,ct)).GetValueOrDefault(id)??Array.Empty<OpcionProductoConsulta>();
    public Task<Producto?> BuscarPorSkuAsync(string sku, CancellationToken cancellationToken = default) =>
        db.Productos.AsNoTracking().Include(p => p.Fotos).Include(p => p.CategoriaTienda).ThenInclude(c=>c!.CategoriaPadre).Include(p => p.Marca).SingleOrDefaultAsync(producto => producto.Sku == sku, cancellationToken);

    public Task<IReadOnlyList<ExistenciaTalla>> ConsultarTallasAsync(Guid productoId, CancellationToken ct) => TallasProducto(productoId, ct);
    private async Task<IReadOnlyList<ExistenciaTalla>> TallasProducto(Guid id, CancellationToken ct) => (await ConsultasTallas.CargarAsync(db, [id], ct))[id];

    public async Task<PaginaConsulta<ProductoCatalogo>> ListarCatalogoAsync(FiltroProductos filtro, CancellationToken ct)
    {
        await using var lectura = db.Database.IsRelational() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct) : null;
        var consulta = Filtrar(filtro).Where(p => p.Activo && p.Categoria != CategoriaProducto.Consumible);
        var ordenada = filtro.OrdenarPorCarta
            ? consulta.OrderBy(p => p.OrdenCarta == null).ThenBy(p => p.OrdenCarta).ThenBy(p => p.Nombre)
            : consulta.OrderBy(p => p.Nombre);
        var pagina = await PaginacionConsulta.CrearAsync(ProyectarCatalogo(ordenada.ThenBy(p => p.Sku).ThenBy(p => p.Id)), filtro, ct);
        var tallas = await ConsultasTallas.CargarAsync(db, pagina.Elementos.Where(p => p.UsaTallas && p.EsVendible).Select(p => p.Id).ToArray(), ct);
        var opciones=await ConsultasOpciones.CargarAsync(db,pagina.Elementos.Select(p=>p.Id).ToArray(),false,ct);
        return pagina with { Elementos = pagina.Elementos.Select(p => p with { Tallas = tallas.GetValueOrDefault(p.Id),
            Opciones=opciones.GetValueOrDefault(p.Id)??Array.Empty<OpcionProductoConsulta>(),
            Precio=p.NombreOpcion is null ? p.Precio : opciones.GetValueOrDefault(p.Id)?.Select(o=>(decimal?)o.Precio).Min(),
            Existencia=p.NombreOpcion is null || !p.EsVendible ? p.Existencia : opciones.GetValueOrDefault(p.Id)?.Sum(o=>o.Existencia)??0,
            Agotado=p.NombreOpcion is null || !p.EsVendible ? p.Agotado : !(opciones.GetValueOrDefault(p.Id)?.Any(o=>o.Existencia>0)??false)
        }).ToArray() };
    }

    public Task<ProductoCatalogo?> ConsultarAlimentoAsync(string sku, CancellationToken ct) =>
        ProyectarCatalogo(db.Productos.AsNoTracking().Where(p => p.Sku == sku && p.Activo && p.EsVendible && p.Categoria == CategoriaProducto.Alimento))
            .SingleOrDefaultAsync(ct);

    private IQueryable<ProductoCatalogo> ProyectarCatalogo(IQueryable<Producto> consulta) =>
        consulta.Select(p => new ProductoCatalogo(p.Id, p.Sku, p.Nombre, p.Descripcion,
            p.EsVendible, p.Precio, p.EspecificacionesTecnicas, p.Categoria, p.ImagenUrl, p.NotasMarkdown,
            p.EsVendible ? (db.MovimientosInventario.Where(m => m.ProductoId == p.Id).Sum(m => (long?)m.VariacionCantidad) ?? 0)-(db.Set<DetalleOrdenAlimentos>().Where(d=>d.ProductoId==p.Id).Sum(d=>(long?)d.CantidadApartada)??0) : null,
            p.EsVendible ? (db.MovimientosInventario.Where(m => m.ProductoId == p.Id).Sum(m => (long?)m.VariacionCantidad) ?? 0)-(db.Set<DetalleOrdenAlimentos>().Where(d=>d.ProductoId==p.Id).Sum(d=>(long?)d.CantidadApartada)??0) <= 0 : null,
            p.UsaTallas, null,
            p.CategoriaTienda != null && p.CategoriaTienda.Activa && (p.CategoriaTienda.CategoriaPadreId==null || p.CategoriaTienda.CategoriaPadre!.Activa)
                ? new CategoriaTiendaReferencia(p.CategoriaTienda.Id, p.CategoriaTienda.Nombre, p.CategoriaTienda.Slug)
                    {Padre=p.CategoriaTienda.CategoriaPadre==null ? null : new CategoriaTiendaReferencia(p.CategoriaTienda.CategoriaPadre.Id,p.CategoriaTienda.CategoriaPadre.Nombre,p.CategoriaTienda.CategoriaPadre.Slug)} : null,
            p.Marca != null && p.Marca.Activo ? new MarcaTiendaReferencia(p.Marca.Id, p.Marca.Nombre, p.Marca.Slug, p.Marca.LogoUrl, p.Marca.Orden) : null)
            { Seccion=p.Seccion, OrdenCarta=p.OrdenCarta, SoloMayores=p.SoloMayores, CreadoEnUtc=p.CreadoEnUtc,NombreOpcion=p.NombreOpcion,VersionOpciones=p.VersionOpciones,Imagenes=p.Fotos.OrderBy(f=>f.Orden).ThenBy(f=>f.Id).Select(f=>new FotoProductoResultado(f.Id,f.Url,f.Orden)).ToArray() });

    public async Task<PaginaConsulta<ProductoGestion>> ListarGestionAsync(FiltroProductosAdministrativo filtro, CancellationToken ct)
    {
        await using var lectura = db.Database.IsRelational() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct) : null;
        var consulta = Filtrar(filtro,true);
        if (filtro.Activo.HasValue)
            consulta = consulta.Where(p => p.Activo == filtro.Activo.Value);

        var pagina = await PaginacionConsulta.CrearAsync(consulta.OrderBy(p => p.Nombre).ThenBy(p => p.Sku).ThenBy(p => p.Id)
            .Select(p => new ProductoGestion(p.Id, p.Sku, p.Nombre, p.Descripcion,
                p.EsVendible, p.Precio, p.Activo, p.StockMinimo, p.Categoria, p.ImagenUrl, p.NotasMarkdown, p.UsaTallas, null, p.CategoriaTiendaId, p.MarcaId)
                { Seccion=p.Seccion, OrdenCarta=p.OrdenCarta, SoloMayores=p.SoloMayores, CreadoEnUtc=p.CreadoEnUtc,NombreOpcion=p.NombreOpcion,VersionOpciones=p.VersionOpciones,Imagenes=p.Fotos.OrderBy(f=>f.Orden).ThenBy(f=>f.Id).Select(f=>new FotoProductoResultado(f.Id,f.Url,f.Orden)).ToArray() }), filtro, ct);
        var tallas = await ConsultasTallas.CargarAsync(db, pagina.Elementos.Where(p => p.UsaTallas).Select(p => p.Id).ToArray(), ct);
        var opciones=await ConsultasOpciones.CargarAsync(db,pagina.Elementos.Select(p=>p.Id).ToArray(),true,ct);
        return pagina with { Elementos = pagina.Elementos.Select(p => p with { Tallas = tallas.GetValueOrDefault(p.Id),Opciones=opciones.GetValueOrDefault(p.Id)??Array.Empty<OpcionProductoConsulta>() }).ToArray() };
    }

    private IQueryable<Producto> Filtrar(FiltroProductos filtro,bool gestion=false)
    {
        var consulta = db.Productos.AsNoTracking();
        var busqueda = filtro.Busqueda?.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(busqueda))
            consulta = consulta.Where(p => p.Sku.ToUpper().Contains(busqueda) ||
                p.Opciones.Any(o=>o.Activa && (o.Sku.ToUpper().Contains(busqueda) || o.Valor.ToUpper().Contains(busqueda))) ||
                p.Nombre.ToUpper().Contains(busqueda) ||
                (p.Descripcion != null && p.Descripcion.ToUpper().Contains(busqueda)));
        if (filtro.Categoria.HasValue)
            consulta = consulta.Where(p => p.Categoria == filtro.Categoria.Value);
        if (filtro.CategoriaTienda is not null)
            consulta = consulta.Where(p => p.CategoriaTienda != null &&
                (gestion || p.CategoriaTienda.Activa && (p.CategoriaTienda.CategoriaPadreId==null || p.CategoriaTienda.CategoriaPadre!.Activa)) &&
                (p.CategoriaTienda.CategoriaPadreId==null && p.CategoriaTienda.Slug==filtro.CategoriaTienda ||
                    p.CategoriaTienda.CategoriaPadre!=null && p.CategoriaTienda.CategoriaPadre.Slug==filtro.CategoriaTienda));
        if(filtro.Subcategoria is not null)
            consulta=consulta.Where(p=>p.CategoriaTienda!=null && p.CategoriaTienda.CategoriaPadreId!=null && p.CategoriaTienda.Slug==filtro.Subcategoria);
        if (filtro.Marca is not null)
            consulta = consulta.Where(p => p.Marca != null && p.Marca.Activo && p.Marca.Slug == filtro.Marca);
        if (filtro.EsVendible.HasValue)
            consulta = consulta.Where(p => p.EsVendible == filtro.EsVendible.Value);
        if (filtro.PrecioMinimo.HasValue)
            consulta = consulta.Where(p => (p.NombreOpcion==null ? p.Precio : p.Opciones.Where(o=>o.Activa).Select(o=>(decimal?)o.Precio).Min()) >= filtro.PrecioMinimo.Value);
        if (filtro.PrecioMaximo.HasValue)
            consulta = consulta.Where(p => (p.NombreOpcion==null ? p.Precio : p.Opciones.Where(o=>o.Activa).Select(o=>(decimal?)o.Precio).Min()) <= filtro.PrecioMaximo.Value);
        return consulta;
    }

    public void Agregar(Producto producto) => db.Productos.Add(producto);
}
