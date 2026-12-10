using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class ImportacionProductosService(PcpShootingDbContext db,ITransaccionesPersistence tx,TimeProvider reloj) : IImportacionProductosService
{
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);

    public async Task<ImportacionProductosResultado> EjecutarAsync(Guid actor,IReadOnlyList<FilaImportacionProducto?> filas,bool soloValidar,Guid? idLote,CancellationToken ct)
    {
        Exigir(filas.Count is >0 and <=2000,"Envía entre 1 y 2,000 filas.");
        Exigir(filas.Count+filas.Sum(f=>f?.Opciones?.Count??0)<=2000,"El límite de 2,000 incluye las opciones.");
        Exigir(soloValidar || idLote is not null && idLote!=Guid.Empty,"Falta la clave del lote.");
        var hash=Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(filas,Json)));
        try
        {
            return await tx.EjecutarAsync(async ()=>
            {
                await ExigirAdministrador(actor,ct);
                var anterior=soloValidar ? null : await Recuperar(idLote!.Value,actor,hash,ct);
                if(anterior is not null) return anterior;
                return await PrepararYAplicar(actor,filas,soloValidar,idLote,hash,ct);
            },ct);
        }
        catch(OperacionException e) when(e.Status==409 && !soloValidar)
        {
            // La transacción ya fue revertida; otro intento pudo guardar el mismo recibo.
            await ExigirAdministrador(actor,ct);
            var anterior=await Recuperar(idLote!.Value,actor,hash,ct);
            if(anterior is not null) return anterior;
            throw;
        }
        catch(Exception e) when(e is DbUpdateConcurrencyException || e.GetBaseException() is PostgresException {SqlState:"23503" or "23514"})
        {
            throw new OperacionException(409,"El catálogo cambió durante la importación. Valida de nuevo y reintenta con la misma clave.");
        }
    }

    private async Task ExigirAdministrador(Guid actor,CancellationToken ct)
    {
        if(!await db.PerfilesUsuario.AsNoTracking().AnyAsync(p=>p.Id==actor && p.Activo && p.Rol==RolUsuario.Administrador,ct))
            throw new OperacionException(403,"Solo un administrador activo puede importar.");
    }

    private async Task<ImportacionProductosResultado?> Recuperar(Guid id,Guid actor,string hash,CancellationToken ct)
    {
        var lote=await db.Set<LoteImportacionProductos>().AsNoTracking().SingleOrDefaultAsync(l=>l.Id==id,ct);
        if(lote is null) return null;
        if(lote.ActorId!=actor || lote.SolicitudHash!=hash) throw new OperacionException(409,"La clave del lote ya fue usada con otro contenido o usuario.");
        return lote.Resultado.Deserialize<ImportacionProductosResultado>(Json)!;
    }

    private sealed record Saldo(Guid ProductoId,Guid? OpcionId,TallaPlayera? Talla,long Cantidad);
    private sealed record OpcionPlan(OpcionProducto Valor,long? Stock);
    private sealed record Plan(Producto? Original,Producto Valor,List<OpcionPlan> Opciones,bool CambiaOpciones,long? Stock);

    private async Task<ImportacionProductosResultado> PrepararYAplicar(Guid actor,IReadOnlyList<FilaImportacionProducto?> filas,bool preview,Guid? lote,string hash,CancellationToken ct)
    {
        var ahora=reloj.GetUtcNow().UtcDateTime;
        var categorias=await db.Set<CategoriaTienda>().AsNoTracking().ToListAsync(ct);
        var marcas=await db.MarcasAliadas.AsNoTracking().ToListAsync(ct);
        var categoriasIniciales=categorias.Select(c=>c.Id).ToHashSet(); var marcasIniciales=marcas.Select(m=>m.Id).ToHashSet();
        var skus=filas.Where(f=>f is not null).SelectMany(f=>new[]{f!.Sku?.Trim()??""}.Concat(f.Opciones?.Select(o=>o?.Sku?.Trim()??"")??[])).ToArray();
        var repetidos=skus.GroupBy(s=>s).Where(g=>g.Count()>1).Select(g=>g.Key).ToHashSet();
        var productos=await db.Productos.AsNoTracking().Include(p=>p.Opciones).Where(p=>skus.Contains(p.Sku)).ToListAsync(ct);
        var otrasOpciones=await db.Set<OpcionProducto>().AsNoTracking().Where(o=>skus.Contains(o.Sku)).ToListAsync(ct);
        var ids=productos.Select(p=>p.Id).ToArray();
        var saldos=await db.MovimientosInventario.AsNoTracking().Where(m=>ids.Contains(m.ProductoId))
            .GroupBy(m=>new{m.ProductoId,m.OpcionId,m.Talla}).Select(g=>new Saldo(g.Key.ProductoId,g.Key.OpcionId,g.Key.Talla,g.Sum(m=>(long)m.VariacionCantidad))).ToListAsync(ct);
        var conHistorial=(await db.MovimientosInventario.Where(m=>ids.Contains(m.ProductoId) && m.OpcionId!=null).Select(m=>m.OpcionId!.Value).Distinct().ToListAsync(ct)).ToHashSet();
        conHistorial.UnionWith(await db.DetallesPedido.Where(d=>ids.Contains(d.ProductoId) && d.OpcionId!=null).Select(d=>d.OpcionId!.Value).Distinct().ToListAsync(ct));
        var pendientes=(await db.DetallesPedido.Where(d=>ids.Contains(d.ProductoId) && d.Pedido.Estado==EstadoPedido.PendientePago).Select(d=>d.ProductoId).Distinct().ToListAsync(ct)).ToHashSet();
        var resultados=new List<FilaImportacionResultado>(); var planes=new List<Plan>();
        var numeros=filas.Select((f,i)=>f?.Fila??i+1).ToArray();

        for(var i=0;i<filas.Count;i++)
        {
            var fila=filas[i]; var numero=numeros[i]; var sku=fila?.Sku?.Trim()??"";
            try
            {
                Exigir(fila is not null,"La fila no puede ser nula."); var f=fila!;
                Exigir(numero>0 && numeros.Count(n=>n==numero)==1,"El número de fila debe ser positivo y único.");
                Texto(sku,80,"SKU"); Texto(f.Nombre,200,"nombre");
                Exigir(!repetidos.Contains(sku) && !(f.Opciones??[]).Any(o=>repetidos.Contains(o?.Sku?.Trim()??"")),"Hay SKU repetidos dentro del lote.");
                Exigir((f.Descripcion?.Length??0)<=4000 && (f.NotasMarkdown?.Length??0)<=10000,"Descripción o notas demasiado largas.");
                var original=productos.SingleOrDefault(p=>p.Sku==sku);
                Exigir(!otrasOpciones.Any(o=>o.Sku==sku),"El SKU corresponde a una opción, no a un producto.");
                Exigir(original is null || Permitida(original.Categoria),"Este SKU pertenece a alimentos o consumibles; usa su gestión específica.");
                var categoria=f.CategoriaProducto??original?.Categoria??CategoriaProducto.SinClasificar;
                Exigir(Permitida(categoria),"Solo se importan artículos de tienda, ropa y decorativos inertes.");
                var p=original is null ? new Producto{Id=Guid.NewGuid(),Sku=sku,Nombre=f.Nombre.Trim(),EsVendible=true,Activo=false} : Copiar(original);
                p.Nombre=f.Nombre.Trim(); p.Categoria=categoria; p.Descripcion=f.Descripcion??p.Descripcion; p.NotasMarkdown=f.NotasMarkdown??p.NotasMarkdown;
                p.Activo=f.Publicado??p.Activo; p.EsVendible=f.EsVendible??p.EsVendible;
                if(f.Precio is not null) { Precio(f.Precio.Value,false); p.Precio=f.Precio; }
                Exigir(!p.UsaTallas || categoria==CategoriaProducto.Playera,"Las tallas clásicas solo corresponden a playeras.");
                Exigir(string.IsNullOrWhiteSpace(f.Subcategoria) || !string.IsNullOrWhiteSpace(f.Categoria),"La subcategoría requiere su categoría raíz.");
                if(!string.IsNullOrWhiteSpace(f.Categoria))
                {
                    var raiz=Categoria(f.Categoria,null,categorias,ahora);
                    p.CategoriaTiendaId=string.IsNullOrWhiteSpace(f.Subcategoria) ? raiz.Id : Categoria(f.Subcategoria,raiz.Id,categorias,ahora).Id;
                }
                if(!string.IsNullOrWhiteSpace(f.Marca)) p.MarcaId=Marca(f.Marca,marcas,ahora).Id;
                var cambia=f.Opciones is not null;
                Exigir(cambia || f.NombreOpcion is null,"El nombre de opción requiere la lista completa de opciones.");
                var opciones=new List<OpcionPlan>();
                if(cambia)
                {
                    Exigir(f.Opciones!.Count<=100,"Cada producto admite hasta 100 opciones.");
                    Exigir(f.Opciones.Count==0 ? string.IsNullOrWhiteSpace(f.NombreOpcion) : !string.IsNullOrWhiteSpace(f.NombreOpcion),"Indica un nombre de opción o envía nombre null y lista vacía para producto simple.");
                    if(f.Opciones.Count>0) Texto(f.NombreOpcion!,40,"nombre de opción");
                    Exigir(f.Opciones.Count==0 || f.Existencia is null,"En productos con opciones indica existencias por opción, no en el padre.");
                    if(f.Opciones.Count>0 && p.NombreOpcion is null)
                    {
                        Exigir(!saldos.Any(s=>s.ProductoId==p.Id && s.Cantidad!=0),"Deja cada saldo anterior en cero antes de convertir a opciones.");
                        Exigir(!pendientes.Contains(p.Id),"Resuelve los pedidos pendientes antes de convertir a opciones.");
                    }
                    var valores=new HashSet<string>();
                    for(var n=0;n<f.Opciones.Count;n++)
                    {
                        var o=f.Opciones[n]; Exigir(o is not null,"La opción no puede ser nula.");
                        var osku=o!.Sku?.Trim()??""; Texto(osku,80,"SKU de opción"); Texto(o.Valor,60,"valor de opción"); Precio(o.Precio,true);
                        Exigir(valores.Add(o.Valor.Trim()),"No repitas valores de opción.");
                        Exigir(!productos.Any(x=>x.Sku==osku) && !otrasOpciones.Any(x=>x.Sku==osku && x.ProductoId!=p.Id),"El SKU de opción pertenece a otro artículo.");
                        var anterior=original?.Opciones.SingleOrDefault(x=>x.Sku==osku);
                        opciones.Add(new(new(){Id=anterior?.Id??Guid.NewGuid(),ProductoId=p.Id,Sku=osku,Valor=o.Valor.Trim(),Precio=o.Precio,Orden=n,Activa=o.Activa??anterior?.Activa??true},o.Existencia));
                    }
                    Exigir(original is null || !original.Opciones.Any(o=>!opciones.Any(x=>x.Valor.Id==o.Id) && conHistorial.Contains(o.Id)),"Una opción con historial no se quita; inclúyela con activa=false.");
                    p.NombreOpcion=opciones.Count==0 ? null : f.NombreOpcion!.Trim();
                    if(opciones.Count>0) p.UsaTallas=false;
                    p.VersionOpciones=Guid.NewGuid();
                }
                else if(original is not null) opciones.AddRange(original.Opciones.Select(o=>new OpcionPlan(o,null)));
                if(p.NombreOpcion is not null)
                {
                    Exigir(f.Existencia is null,"Indica las existencias por opción.");
                    p.Precio=opciones.Where(o=>o.Valor.Activa).Select(o=>o.Valor.Precio).DefaultIfEmpty(opciones.Min(o=>o.Valor.Precio)).Min();
                }
                Exigir(!p.EsVendible || p.Precio is >0,"Un producto vendible requiere un precio positivo.");
                Exigir(!p.UsaTallas || f.Existencia is null,"Las tallas clásicas requieren ajustes individuales desde inventario.");
                ValidarStock(p.Id,null,f.Existencia,saldos);
                foreach(var o in opciones) ValidarStock(p.Id,o.Valor.Id,o.Stock,saldos);
                planes.Add(new(original,p,opciones,cambia,f.Existencia));
                resultados.Add(new(numero,sku,original is null ? "creado" : "actualizado","Fila válida; aún no aplicada.",original?.Id));
            }
            catch(OperacionException e) when(e.Status==400)
            {
                resultados.Add(new(numero,sku[..Math.Min(sku.Length,80)],"error",e.Message,null));
            }
        }

        // La jerarquía final se valida antes de adjuntar entidades o generar movimientos.
        var padres=categorias.Where(c=>c.CategoriaPadreId!=null).Select(c=>c.CategoriaPadreId!.Value).ToHashSet();
        foreach(var plan in planes.Where(p=>p.Valor.CategoriaTiendaId is Guid id && padres.Contains(id)))
            Error(plan,"La categoría final tiene subcategorías; asigna el producto a una hoja.");
        var nuevosPadres=categorias.Where(c=>!categoriasIniciales.Contains(c.Id) && c.CategoriaPadreId!=null).Select(c=>c.CategoriaPadreId!.Value).Distinct().ToArray();
        var directos=await db.Productos.AsNoTracking().Where(p=>p.CategoriaTiendaId!=null && nuevosPadres.Contains(p.CategoriaTiendaId.Value)).Select(p=>new{p.Id,p.CategoriaTiendaId}).ToListAsync(ct);
        foreach(var padre in nuevosPadres.Where(p=>directos.Any(d=>d.CategoriaTiendaId==p && !planes.Any(x=>x.Valor.Id==d.Id && x.Valor.CategoriaTiendaId!=p))))
            foreach(var plan in planes.Where(p=>categorias.Any(c=>c.Id==p.Valor.CategoriaTiendaId && c.CategoriaPadreId==padre)))
                Error(plan,"La raíz conserva productos directos. Incluye su traslado a hojas en el mismo lote.");
        var valido=resultados.All(r=>r.Resultado!="error");
        if(preview || !valido) return new(preview,valido,false,filas.Count,lote,resultados);

        // Desvinculación temporal dentro de la misma transacción para respetar el trigger de hojas F28.
        foreach(var plan in planes.Where(p=>p.Original is not null)) db.Attach(plan.Original!);
        foreach(var plan in planes.Where(p=>p.Original?.CategoriaTiendaId is Guid id && nuevosPadres.Contains(id) && p.Valor.CategoriaTiendaId!=id))
            plan.Original!.CategoriaTiendaId=null;
        await db.SaveChangesAsync(ct);
        db.AddRange(categorias.Where(c=>!categoriasIniciales.Contains(c.Id)));
        db.AddRange(marcas.Where(m=>!marcasIniciales.Contains(m.Id)));
        await db.SaveChangesAsync(ct);
        foreach(var plan in planes)
        {
            if(plan.Original is null) db.Add(plan.Valor);
            else db.Entry(plan.Original).CurrentValues.SetValues(plan.Valor);
            if(plan.CambiaOpciones)
            {
                foreach(var anterior in plan.Original?.Opciones.ToArray()??[])
                    if(!plan.Opciones.Any(o=>o.Valor.Id==anterior.Id)) db.Remove(anterior);
                foreach(var o in plan.Opciones)
                {
                    var anterior=plan.Original?.Opciones.SingleOrDefault(x=>x.Id==o.Valor.Id);
                    if(anterior is null) db.Add(o.Valor); else db.Entry(anterior).CurrentValues.SetValues(o.Valor);
                }
            }
        }
        await db.SaveChangesAsync(ct);
        foreach(var plan in planes)
        {
            Movimiento(plan.Valor.Id,null,plan.Stock);
            foreach(var o in plan.Opciones) Movimiento(plan.Valor.Id,o.Valor.Id,o.Stock);
        }
        resultados=resultados.Select(r=>r with{ProductoId=planes.Single(p=>p.Valor.Sku==r.Sku).Valor.Id,Mensaje="Lote aplicado."}).ToList();
        var respuesta=new ImportacionProductosResultado(false,true,true,filas.Count,lote,resultados);
        db.Add(new LoteImportacionProductos{Id=lote!.Value,ActorId=actor,SolicitudHash=hash,CreadoEnUtc=ahora,Resultado=JsonSerializer.SerializeToElement(respuesta,Json)});
        return respuesta;

        void Error(Plan plan,string mensaje)
        {
            var indice=resultados.FindIndex(r=>r.Sku==plan.Valor.Sku);
            resultados[indice]=resultados[indice] with{Resultado="error",Mensaje=mensaje};
        }
        void Movimiento(Guid producto,Guid? opcion,long? objetivo)
        {
            if(objetivo is null) return;
            var delta=objetivo.Value-saldos.Where(s=>s.ProductoId==producto && s.OpcionId==opcion && s.Talla==null).Sum(s=>s.Cantidad);
            if(delta!=0) db.Add(new MovimientoInventario{Id=Guid.NewGuid(),ProductoId=producto,OpcionId=opcion,RegistradoEnUtc=ahora,Tipo=TipoMovimientoInventario.Ajuste,VariacionCantidad=checked((int)delta),Motivo=$"Importación {lote}"});
        }
    }

    private static Producto Copiar(Producto p)=>new(){Id=p.Id,CreadoEnUtc=p.CreadoEnUtc,Sku=p.Sku,Nombre=p.Nombre,Descripcion=p.Descripcion,Categoria=p.Categoria,CategoriaTiendaId=p.CategoriaTiendaId,MarcaId=p.MarcaId,ImagenUrl=p.ImagenUrl,NotasMarkdown=p.NotasMarkdown,Activo=p.Activo,StockMinimo=p.StockMinimo,EsVendible=p.EsVendible,UsaTallas=p.UsaTallas,NombreOpcion=p.NombreOpcion,VersionOpciones=p.VersionOpciones,Precio=p.Precio,EspecificacionesTecnicas=p.EspecificacionesTecnicas?.Clone()};
    private static bool Permitida(CategoriaProducto c)=>c is CategoriaProducto.SinClasificar or CategoriaProducto.Playera or CategoriaProducto.ReplicaDecorativa;
    private static void Exigir(bool condicion,string mensaje) {if(!condicion) throw new OperacionException(400,mensaje);}
    private static void Texto(string? valor,int max,string nombre)=>Exigir(!string.IsNullOrWhiteSpace(valor) && valor.Trim().Length<=max,$"El campo {nombre} es obligatorio y admite hasta {max} caracteres.");
    private static void Precio(decimal p,bool positivo)=>Exigir(p>=(positivo?0.01m:0) && p<=9999999999.99m && decimal.Round(p,2)==p,"Precio inválido: admite hasta dos decimales.");
    private static void ValidarStock(Guid producto,Guid? opcion,long? stock,List<Saldo> saldos)
    {
        if(stock is null) return;
        Exigir(stock is >=0 and <=int.MaxValue,"Existencia fuera de rango.");
        var delta=stock.Value-saldos.Where(s=>s.ProductoId==producto && s.OpcionId==opcion && s.Talla==null).Sum(s=>s.Cantidad);
        Exigir(delta is >=int.MinValue and <=int.MaxValue,"El ajuste de existencias excede el rango admitido.");
    }
    private static string Normalizar(string s)=>string.Concat(s.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)).Normalize(NormalizationForm.FormC);
    private static string Slug(string s,int max)
    {
        var slug=Regex.Replace(Normalizar(s),"[^a-z0-9]+","-").Trim('-');
        Exigir(slug.Length is >0 && slug.Length<=max,"El nombre no permite generar un slug válido; crea el registro desde su gestión y usa su ID.");
        return slug;
    }
    private static CategoriaTienda Categoria(string texto,Guid? padre,List<CategoriaTienda> categorias,DateTime ahora)
    {
        Texto(texto,60,"categoría"); var valor=texto.Trim();
        var candidatas=categorias.Where(c=>c.CategoriaPadreId==padre).ToList();
        var esId=Guid.TryParse(valor,out var id); var porId=esId ? categorias.SingleOrDefault(c=>c.Id==id) : null;
        Exigir(porId is null || porId.CategoriaPadreId==padre,"La categoría no pertenece al nivel/padre indicado.");
        if(porId is not null) return porId;
        var porSlug=candidatas.SingleOrDefault(c=>c.Slug==valor); if(porSlug is not null) return porSlug;
        var porNombre=candidatas.Where(c=>Normalizar(c.Nombre)==Normalizar(valor)).ToArray();
        Exigir(porNombre.Length<=1,"Nombre de categoría ambiguo; usa su ID o slug."); if(porNombre.Length==1) return porNombre[0];
        Exigir(!Guid.TryParse(valor,out _),"Categoría inexistente.");
        var slug=Slug(valor,60);
        Exigir(!new[]{"carrito","checkout","pedido","producto"}.Contains(slug),"El slug está reservado por una ruta de la tienda.");
        Exigir(!candidatas.Any(c=>c.Slug==slug),"El slug de categoría coincide con otro nombre; usa su ID.");
        var nueva=new CategoriaTienda{Id=Guid.NewGuid(),Nombre=valor,Slug=slug,CategoriaPadreId=padre,Activa=true,Version=Guid.NewGuid(),ActualizadoEnUtc=ahora};
        categorias.Add(nueva); return nueva;
    }
    private static MarcaAliada Marca(string texto,List<MarcaAliada> marcas,DateTime ahora)
    {
        Texto(texto,80,"marca"); var valor=texto.Trim();
        var esId=Guid.TryParse(valor,out var id);
        var exacta=esId ? marcas.SingleOrDefault(m=>m.Id==id) : marcas.SingleOrDefault(m=>m.Slug==valor); if(exacta is not null) return exacta;
        var nombres=marcas.Where(m=>Normalizar(m.Nombre)==Normalizar(valor)).ToArray();
        Exigir(nombres.Length<=1,"Nombre de marca ambiguo; usa su ID o slug."); if(nombres.Length==1) return nombres[0];
        Exigir(!Guid.TryParse(valor,out _),"Marca inexistente.");
        var slug=Slug(valor,80); Exigir(!marcas.Any(m=>m.Slug==slug),"El slug de marca coincide con otro nombre; usa su ID.");
        var nueva=new MarcaAliada{Id=Guid.NewGuid(),Nombre=valor,Slug=slug,Activo=true,VisibleEnCarrusel=false,Version=Guid.NewGuid(),CreadoEnUtc=ahora,ActualizadoEnUtc=ahora};
        marcas.Add(nueva); return nueva;
    }
}
