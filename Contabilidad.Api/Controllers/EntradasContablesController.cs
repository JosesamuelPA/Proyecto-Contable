using Contabilidad.Api.Data;
using Contabilidad.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Contabilidad.Api.Controllers;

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
    /// /api/entradas-contables?cuentaId=4&amp;sistemaAuxiliarId=1&amp;tipoMovimiento=DB&amp;desde=2026-10-01&amp;hasta=2026-10-31
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ObtenerTodas(int? cuentaId, int? sistemaAuxiliarId, string? tipoMovimiento,
                                                  DateOnly? desde, DateOnly? hasta)
    {
        var consulta = _baseDatos.EntradasContables.AsQueryable();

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
            .ThenByDescending(entrada => entrada.Id)
            .Select(entrada => new
            {
                entrada.Id,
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

    [HttpPost]
    public async Task<ActionResult<EntradaContable>> Crear(EntradaContable entrada)
    {
        entrada.Id = 0;

        string? error = await ValidarRelaciones(entrada);
        if (error != null)
            return BadRequest(new { mensaje = error });

        _baseDatos.EntradasContables.Add(entrada);
        await AplicarAlBalance(entrada, 1);
        await _baseDatos.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = entrada.Id }, entrada);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Actualizar(int id, EntradaContable datos)
    {
        var entrada = await _baseDatos.EntradasContables.FindAsync(id);
        if (entrada == null)
            return NotFound(new { mensaje = "Entrada contable no encontrada." });

        string? error = await ValidarRelaciones(datos);
        if (error != null)
            return BadRequest(new { mensaje = error });

        // Se deshace el efecto anterior en el balance y luego se aplica el nuevo.
        await AplicarAlBalance(entrada, -1);

        entrada.Descripcion = datos.Descripcion;
        entrada.SistemaAuxiliarId = datos.SistemaAuxiliarId;
        entrada.CuentaContableId = datos.CuentaContableId;
        entrada.TipoMovimiento = datos.TipoMovimiento;
        entrada.FechaAsiento = datos.FechaAsiento;
        entrada.Monto = datos.Monto;
        entrada.Estado = datos.Estado;

        await AplicarAlBalance(entrada, 1);
        await _baseDatos.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var entrada = await _baseDatos.EntradasContables.FindAsync(id);
        if (entrada == null)
            return NotFound(new { mensaje = "Entrada contable no encontrada." });

        await AplicarAlBalance(entrada, -1);
        _baseDatos.EntradasContables.Remove(entrada);
        await _baseDatos.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Suma (signo = 1) o resta (signo = -1) el monto de la entrada al balance de su cuenta.
    /// Si el movimiento coincide con el origen del tipo de cuenta (ej: DB en un Activo) el balance aumenta;
    /// si es contrario (ej: CR en un Activo) el balance disminuye. Las entradas inactivas no afectan el balance.
    /// </summary>
    private async Task AplicarAlBalance(EntradaContable entrada, int signo)
    {
        if (!entrada.Estado)
            return;

        var cuenta = await _baseDatos.CuentasContables
            .Include(cuentaContable => cuentaContable.TipoCuenta)
            .FirstAsync(cuentaContable => cuentaContable.Id == entrada.CuentaContableId);

        bool aumentaBalance = entrada.TipoMovimiento == cuenta.TipoCuenta!.Origen;
        decimal efecto = aumentaBalance ? entrada.Monto : -entrada.Monto;

        cuenta.Balance += efecto * signo;
    }

    /// <summary>
    /// Verifica que la cuenta y el sistema auxiliar existan y que la cuenta acepte movimientos.
    /// </summary>
    private async Task<string?> ValidarRelaciones(EntradaContable entrada)
    {
        bool sistemaExiste = await _baseDatos.SistemasAuxiliares.AnyAsync(sistema => sistema.Id == entrada.SistemaAuxiliarId);
        if (!sistemaExiste)
            return "El sistema auxiliar seleccionado no existe.";

        var cuenta = await _baseDatos.CuentasContables.FindAsync(entrada.CuentaContableId);
        if (cuenta == null)
            return "La cuenta seleccionada no existe.";

        if (!cuenta.PermiteTransacciones)
            return $"La cuenta \"{cuenta.Descripcion}\" no permite transacciones.";

        return null;
    }
}
