using Contabilidad.Api.Data;
using Contabilidad.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Contabilidad.Api.Controllers;

// Consulta de entradas. Se registran, modifican y eliminan por asiento en /api/asientos (AsientosController).
[Authorize]
[ApiController]
[Route("api/entradas-contables")]
public class EntradasContablesController : ControllerBase
{
    private readonly ContabilidadDbContext _baseDatos;

    public EntradasContablesController(ContabilidadDbContext baseDatos)
    {
        _baseDatos = baseDatos;
    }

    /// <summary>
    /// Lista las entradas. Todos los filtros son opcionales:
    /// /api/entradas-contables?cuentaId=4&amp;sistemaAuxiliarId=1&amp;tipoMovimiento=DB&amp;desde=2026-10-01&amp;hasta=2026-10-31&amp;numeroAsiento=3
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ObtenerTodas(int? cuentaId, int? sistemaAuxiliarId, string? tipoMovimiento,
                                                  DateOnly? desde, DateOnly? hasta, int? numeroAsiento)
    {
        var consulta = _baseDatos.EntradasContables.AsQueryable();

        if (numeroAsiento != null)
            consulta = consulta.Where(entrada => entrada.NumeroAsiento == numeroAsiento);

        if (cuentaId != null)
            consulta = consulta.Where(entrada => entrada.CuentaContableId == cuentaId);
        if (sistemaAuxiliarId != null)
            consulta = consulta.Where(entrada => entrada.SistemaAuxiliarId == sistemaAuxiliarId);
        if (!string.IsNullOrEmpty(tipoMovimiento))
            consulta = consulta.Where(entrada => entrada.TipoMovimiento == tipoMovimiento);
        if (desde != null)
            consulta = consulta.Where(entrada => entrada.FechaAsiento >= desde);
        if (hasta != null)
            consulta = consulta.Where(entrada => entrada.FechaAsiento <= hasta);

        var entradas = await consulta
            .OrderByDescending(entrada => entrada.FechaAsiento)
            .ThenByDescending(entrada => entrada.NumeroAsiento)
            .ThenBy(entrada => entrada.Id)
            .Select(entrada => new
            {
                entrada.Id,
                entrada.NumeroAsiento,
                entrada.Descripcion,
                entrada.SistemaAuxiliarId,
                SistemaAuxiliarNombre = entrada.SistemaAuxiliar!.Nombre,
                entrada.CuentaContableId,
                CuentaContableDescripcion = entrada.CuentaContable!.Descripcion,
                entrada.TipoMovimiento,
                entrada.FechaAsiento,
                entrada.Monto,
                entrada.Estado
            })
            .ToListAsync();

        return Ok(entradas);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<EntradaContable>> ObtenerPorId(int id)
    {
        var entrada = await _baseDatos.EntradasContables.FindAsync(id);
        if (entrada == null)
            return NotFound(new { mensaje = "Entrada contable no encontrada." });

        return entrada;
    }

    // Las entradas se crean, modifican y eliminan por asiento (partida doble): ver AsientosController.
}
