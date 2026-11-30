using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Models;

namespace PCP_Shooting.Security;

public sealed class OperacionExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var status = exception switch
        {
            OperacionException operacion => operacion.Status,
            ValidationException => StatusCodes.Status400BadRequest,
            Microsoft.EntityFrameworkCore.DbUpdateException { InnerException: Npgsql.PostgresException
                { ConstraintName: "CK_ImagenProducto_Eliminada" } } => StatusCodes.Status409Conflict,
            Microsoft.EntityFrameworkCore.DbUpdateException { InnerException: Npgsql.PostgresException
                { ConstraintName: "CK_FotoProducto_Principal" } } => StatusCodes.Status409Conflict,
            Microsoft.EntityFrameworkCore.DbUpdateException { InnerException: Npgsql.PostgresException
                { ConstraintName: "CK_CategoriaTienda_Jerarquia" or "CK_CategoriaTienda_Hoja" } } => StatusCodes.Status409Conflict,
            _ => 0
        };
        if (status == 0) return false;
        context.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails { Status = status, Title = exception is Microsoft.EntityFrameworkCore.DbUpdateException
                ? exception.InnerException is Npgsql.PostgresException { ConstraintName: "CK_FotoProducto_Principal" }
                    ? "Conserva una imagen principal o reemplázala; no se puede vaciar la galería."
                    : exception.InnerException is Npgsql.PostgresException { ConstraintName: "CK_CategoriaTienda_Jerarquia" or "CK_CategoriaTienda_Hoja" }
                        ? "La jerarquía cambió o la categoría no es una hoja; recarga y selecciona una categoría final."
                        : "La imagen está compartida o fue eliminada; usa otra imagen u oculta el producto." : exception.Message }
        });
    }
}
