using Contabilidad.Api.Data;
using Contabilidad.Api.Models;
using Contabilidad.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Contabilidad.Api.Controllers;

// Cualquier usuario con sesión puede consultar; solo el Contador puede crear, modificar o eliminar.
[Authorize]
[ApiController]
[Route("api/cuentas-contables")]
public class CuentasContablesController : ControllerBase
{
    private readonly ContabilidadDbContext _baseDatos;

    public CuentasContablesController(ContabilidadDbContext baseDatos)
    {
        _baseDatos = baseDatos;
    }

    /// <summary>
    /// Devuelve las cuentas junto con la descripción de su tipo y de su cuenta mayor,
    /// para que el frontend pueda mostrarlas sin hacer consultas adicionales.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ObtenerTodas()
    {
        var cuentas = await _baseDatos.CuentasContables
            .OrderBy(cuenta => cuenta.Id)
            .Select(cuenta => new
            {
                cuenta.Id,
                cuenta.Descripcion,
                cuenta.TipoCuentaId,
                TipoCuentaDescripcion = cuenta.TipoCuenta!.Descripcion,
                cuenta.PermiteTransacciones,
                cuenta.Nivel,
                cuenta.CuentaMayorId,
                CuentaMayorDescripcion = cuenta.CuentaMayor != null ? cuenta.CuentaMayor.Descripcion : null,
                cuenta.Balance,
                cuenta.Estado
            })
            .ToListAsync();

        return Ok(cuentas);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CuentaContable>> ObtenerPorId(int id)
    {
        var cuentaContable = await _baseDatos.CuentasContables.FindAsync(id);
        if (cuentaContable == null)
            return NotFound(new { mensaje = "Cuenta contable no encontrada." });

        return cuentaContable;
    }

    [Authorize(Roles = Roles.Contador)]
    [HttpPost]
    public async Task<ActionResult<CuentaContable>> Crear(CuentaContable cuentaContable)
    {
        cuentaContable.Id = 0;

        string? error = await ValidarRelaciones(cuentaContable);
        if (error != null)
            return BadRequest(new { mensaje = error });

        _baseDatos.CuentasContables.Add(cuentaContable);
        await _baseDatos.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = cuentaContable.Id }, cuentaContable);
    }

    [Authorize(Roles = Roles.Contador)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Actualizar(int id, CuentaContable datos)
    {
        var cuentaContable = await _baseDatos.CuentasContables.FindAsync(id);
        if (cuentaContable == null)
            return NotFound(new { mensaje = "Cuenta contable no encontrada." });

        datos.Id = id;
        string? error = await ValidarRelaciones(datos);
        if (error != null)
            return BadRequest(new { mensaje = error });

        cuentaContable.Descripcion = datos.Descripcion;
        cuentaContable.TipoCuentaId = datos.TipoCuentaId;
        cuentaContable.PermiteTransacciones = datos.PermiteTransacciones;
        cuentaContable.Nivel = datos.Nivel;
        cuentaContable.CuentaMayorId = datos.CuentaMayorId;
        cuentaContable.Balance = datos.Balance;
        cuentaContable.Estado = datos.Estado;
        await _baseDatos.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Roles = Roles.Contador)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var cuentaContable = await _baseDatos.CuentasContables.FindAsync(id);
        if (cuentaContable == null)
            return NotFound(new { mensaje = "Cuenta contable no encontrada." });

        bool tieneSubcuentas = await _baseDatos.CuentasContables.AnyAsync(cuenta => cuenta.CuentaMayorId == id);
        if (tieneSubcuentas)
            return Conflict(new { mensaje = "No se puede eliminar: esta cuenta es cuenta mayor de otras cuentas." });

        bool tieneEntradas = await _baseDatos.EntradasContables.AnyAsync(entrada => entrada.CuentaContableId == id);
        if (tieneEntradas)
            return Conflict(new { mensaje = "No se puede eliminar: esta cuenta tiene entradas contables registradas." });

        _baseDatos.CuentasContables.Remove(cuentaContable);
        await _baseDatos.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Verifica que el tipo de cuenta y la cuenta mayor existan.
    /// Devuelve un mensaje de error o null si todo está bien.
    /// </summary>
    private async Task<string?> ValidarRelaciones(CuentaContable cuenta)
    {
        bool tipoExiste = await _baseDatos.TiposCuenta.AnyAsync(tipo => tipo.Id == cuenta.TipoCuentaId);
        if (!tipoExiste)
            return "El tipo de cuenta seleccionado no existe.";

        if (cuenta.CuentaMayorId == null)
            return null;

        if (cuenta.CuentaMayorId == cuenta.Id)
            return "Una cuenta no puede ser su propia cuenta mayor.";

        bool cuentaMayorExiste = await _baseDatos.CuentasContables.AnyAsync(mayor => mayor.Id == cuenta.CuentaMayorId);
        if (!cuentaMayorExiste)
            return "La cuenta mayor seleccionada no existe.";

        return null;
    }
}
