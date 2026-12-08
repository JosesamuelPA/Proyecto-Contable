using Contabilidad.Api.Data;
using Contabilidad.Api.Models;
using Contabilidad.Api.Seguridad;
using Contabilidad.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Contabilidad.Api.Controllers;

/// <summary>
/// Registro de entradas contables por asiento (partida doble): cada asiento agrupa varias entradas
/// con el mismo número y sus débitos deben sumar lo mismo que sus créditos.
/// Cualquier usuario con sesión puede consultar; solo el Contador puede crear, modificar o eliminar.
/// </summary>
[Authorize]
[ApiController]
[Route("api/asientos")]
public class AsientosController : ControllerBase
{
    private readonly ContabilidadDbContext _baseDatos;
    private readonly ServicioAsientos _asientos;

    public AsientosController(ContabilidadDbContext baseDatos, ServicioAsientos asientos)
    {
        _baseDatos = baseDatos;
        _asientos = asientos;
    }

    /// <summary>Consulta un asiento con todos sus movimientos.</summary>
    [HttpGet("{numero:int}")]
    public async Task<ActionResult<AsientoDto>> ObtenerPorNumero(int numero)
    {
        var entradas = await _baseDatos.EntradasContables
            .Where(entrada => entrada.NumeroAsiento == numero)
            .OrderBy(entrada => entrada.Id)
            .ToListAsync();

        if (entradas.Count == 0)
            return NotFound(new { mensaje = "Asiento no encontrado." });

        var primera = entradas[0];
        return new AsientoDto
        {
            NumeroAsiento = numero,
            Descripcion = primera.Descripcion,
            SistemaAuxiliarId = primera.SistemaAuxiliarId,
            FechaAsiento = primera.FechaAsiento,
            Estado = primera.Estado,
            Lineas = entradas.Select(entrada => new LineaAsientoDto
            {
                Id = entrada.Id,
                CuentaContableId = entrada.CuentaContableId,
                TipoMovimiento = entrada.TipoMovimiento,
                Monto = entrada.Monto
            }).ToList()
        };
    }

    /// <summary>Registra un asiento nuevo. Débitos y créditos deben sumar lo mismo.</summary>
    [Authorize(Roles = Roles.Contador)]
    [HttpPost]
    public async Task<IActionResult> Crear(AsientoDto asiento)
    {
        var lineas = ALineas(asiento);
        var errores = await _asientos.ValidarAsync(asiento.SistemaAuxiliarId, lineas, i => $"Movimiento {i + 1}: ");
        if (errores.Count > 0)
            return BadRequest(new { mensaje = string.Join(" ", errores) });

        var entradas = await _asientos.CrearAsync(asiento.SistemaAuxiliarId, asiento.Descripcion, asiento.FechaAsiento,
                                                  asiento.Estado, lineas);
        int numero = entradas[0].NumeroAsiento;

        return CreatedAtAction(nameof(ObtenerPorNumero), new { numero }, new { numeroAsiento = numero });
    }

    /// <summary>Reemplaza todos los movimientos del asiento (se recalculan los balances).</summary>
    [Authorize(Roles = Roles.Contador)]
    [HttpPut("{numero:int}")]
    public async Task<IActionResult> Actualizar(int numero, AsientoDto asiento)
    {
        var lineas = ALineas(asiento);
        var errores = await _asientos.ValidarAsync(asiento.SistemaAuxiliarId, lineas, i => $"Movimiento {i + 1}: ");
        if (errores.Count > 0)
            return BadRequest(new { mensaje = string.Join(" ", errores) });

        var entradas = await _asientos.ReemplazarAsync(numero, asiento.SistemaAuxiliarId, asiento.Descripcion,
                                                       asiento.FechaAsiento, asiento.Estado, lineas);
        if (entradas == null)
            return NotFound(new { mensaje = "Asiento no encontrado." });

        return NoContent();
    }

    /// <summary>Elimina el asiento completo y revierte su efecto en los balances.</summary>
    [Authorize(Roles = Roles.Contador)]
    [HttpDelete("{numero:int}")]
    public async Task<IActionResult> Eliminar(int numero)
    {
        if (!await _asientos.EliminarAsync(numero))
            return NotFound(new { mensaje = "Asiento no encontrado." });

        return NoContent();
    }

    private static List<LineaAsiento> ALineas(AsientoDto asiento) =>
        asiento.Lineas
            .Select(linea => new LineaAsiento(linea.CuentaContableId, linea.TipoMovimiento, linea.Monto))
            .ToList();
}
