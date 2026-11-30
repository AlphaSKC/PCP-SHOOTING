using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class OpcionesProductoService(PcpShootingDbContext db,ITransaccionesPersistence tx) : IOpcionesProductoService
{
    public async Task<OpcionesProductoGestion> ConsultarAsync(Guid id,CancellationToken ct)
    {
        var p=await db.Productos.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==id,ct) ?? throw new OperacionException(404,"Producto inexistente.");
        return new(id,p.NombreOpcion,p.VersionOpciones,await ConsultarOpciones(db,id,true,ct));
    }

    public Task<OpcionesProductoGestion> GuardarAsync(Guid id,GuardarOpcionesProducto datos,CancellationToken ct) =>
        tx.EjecutarAsync(async ()=>
        {
            Validator.ValidateObject(datos,new(datos),true);
            Exigir(datos.Opciones is not null && datos.Opciones.Count<=100,400,"La lista admite hasta 100 opciones.");
            foreach(var opcion in datos.Opciones!)
            {
                Exigir(opcion is not null,400,"La opción no puede ser nula.");
                Validator.ValidateObject(opcion!,new(opcion!),true);
                Exigir(!string.IsNullOrWhiteSpace(opcion!.Sku) && !string.IsNullOrWhiteSpace(opcion.Valor) &&
                    opcion.Precio is >0 and <=9999999999.99m && decimal.Round(opcion.Precio,2)==opcion.Precio,400,"SKU, valor y precio positivo de hasta dos decimales son obligatorios.");
            }
            Exigir(datos.Opciones.Select(o=>o.Sku.Trim()).Distinct().Count()==datos.Opciones.Count &&
                datos.Opciones.Select(o=>o.Valor.Trim()).Distinct().Count()==datos.Opciones.Count,400,"No repitas SKU ni valores en la lista.");
            var producto=await db.Productos.SingleOrDefaultAsync(p=>p.Id==id,ct) ?? throw new OperacionException(404,"Producto inexistente.");
            Exigir(producto.Categoria is CategoriaProducto.SinClasificar or CategoriaProducto.Playera or CategoriaProducto.ReplicaDecorativa,400,"Las opciones se configuran en artículos de tienda, ropa y decorativos.");
            var actuales=await db.Set<OpcionProducto>().Where(o=>o.ProductoId==id).ToListAsync(ct);
            Exigir(datos.Version==producto.VersionOpciones || datos.Version is null && producto.NombreOpcion is null && actuales.Count==0,409,"Las opciones cambiaron; recarga antes de guardar.");
            Exigir(datos.Opciones.Count==0 ? string.IsNullOrWhiteSpace(datos.NombreOpcion) : !string.IsNullOrWhiteSpace(datos.NombreOpcion),400,"Indica el nombre de opción, o null junto con una lista vacía para volver a producto simple.");
            if(producto.NombreOpcion is null && datos.Opciones.Count>0)
            {
                Exigir(!await db.MovimientosInventario.Where(m=>m.ProductoId==id).GroupBy(m=>m.Talla).AnyAsync(g=>g.Sum(m=>(long)m.VariacionCantidad)!=0,ct),409,"Deja en cero cada saldo anterior antes de configurar opciones; no se reparte inventario automáticamente.");
                Exigir(!await db.DetallesPedido.AnyAsync(d=>d.ProductoId==id && d.Pedido.Estado==EstadoPedido.PendientePago,ct),409,"Resuelve los pedidos pendientes antes de configurar opciones.");
            }
            var conservar=datos.Opciones.Select(o=>o.Sku.Trim()).ToArray();
            foreach(var retirada in actuales.Where(o=>!conservar.Contains(o.Sku)))
            {
                Exigir(!await db.DetallesPedido.AnyAsync(d=>d.OpcionId==retirada.Id,ct) && !await db.MovimientosInventario.AnyAsync(m=>m.OpcionId==retirada.Id,ct),409,"Una opción con historial no se puede quitar; inclúyela con activa=false.");
                db.Remove(retirada);
            }
            var finales=new List<OpcionProducto>();
            for(var i=0;i<datos.Opciones.Count;i++)
            {
                var datosOpcion=datos.Opciones[i]; var sku=datosOpcion.Sku.Trim();
                Exigir(!await db.Productos.AnyAsync(p=>p.Sku==sku,ct) && !await db.Set<OpcionProducto>().AnyAsync(o=>o.Sku==sku && o.ProductoId!=id,ct),409,"El SKU ya corresponde a un producto u otra opción.");
                var opcion=actuales.SingleOrDefault(o=>o.Sku==sku);
                if(opcion is null) { opcion=new(){Id=Guid.NewGuid(),ProductoId=id,Sku=sku,Valor=datosOpcion.Valor.Trim()}; db.Add(opcion); }
                opcion.Valor=datosOpcion.Valor.Trim(); opcion.Precio=datosOpcion.Precio; opcion.Activa=datosOpcion.Activa; opcion.Orden=i; finales.Add(opcion);
            }
            producto.NombreOpcion=finales.Count==0 ? null : datos.NombreOpcion!.Trim();
            if(finales.Count>0)
            {
                producto.UsaTallas=false;
                producto.Precio=finales.Where(o=>o.Activa).Select(o=>o.Precio).DefaultIfEmpty(finales.Min(o=>o.Precio)).Min();
            }
            producto.VersionOpciones=Guid.NewGuid();
            // Cargar los saldos anteriores dentro de la transacción; las opciones nuevas empiezan en cero.
            var resultados=new List<OpcionProductoConsulta>();
            foreach(var o in finales)
            {
                var stock=await db.MovimientosInventario.Where(m=>m.OpcionId==o.Id).SumAsync(m=>(long?)m.VariacionCantidad,ct)??0;
                resultados.Add(new(o.Id,o.Sku,o.Valor,o.Precio,o.Orden,o.Activa,stock,stock<=0));
            }
            return new OpcionesProductoGestion(id,producto.NombreOpcion,producto.VersionOpciones,resultados);
        },ct);

    public static async Task<IReadOnlyList<OpcionProductoConsulta>> ConsultarOpciones(PcpShootingDbContext db,Guid id,bool incluirInactivas,CancellationToken ct)=>
        await db.Set<OpcionProducto>().AsNoTracking().Where(o=>o.ProductoId==id && (incluirInactivas || o.Activa)).OrderBy(o=>o.Orden).ThenBy(o=>o.Id)
            .Select(o=>new OpcionProductoConsulta(o.Id,o.Sku,o.Valor,o.Precio,o.Orden,o.Activa,
                db.MovimientosInventario.Where(m=>m.OpcionId==o.Id).Sum(m=>(long?)m.VariacionCantidad)??0,
                (db.MovimientosInventario.Where(m=>m.OpcionId==o.Id).Sum(m=>(long?)m.VariacionCantidad)??0)<=0)).ToArrayAsync(ct);

    private static void Exigir(bool condicion,int codigo,string mensaje) { if(!condicion) throw new OperacionException(codigo,mensaje); }
}
