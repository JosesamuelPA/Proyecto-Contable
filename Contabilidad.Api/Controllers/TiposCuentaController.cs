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
[Route("api/tipos-cuenta")]
public class TiposCuentaController : ControllerBase
{
    private readonly ContabilidadDbContext _baseDatos;

    public TiposCuentaController(ContabilidadDbContext baseDatos)
    {
        _baseDatos = baseDatos;
    }

    [HttpGet]
    public async Task<ActionResult<List<TipoCuenta>>> ObtenerTodos()
    {
        return await _baseDatos.TiposCuenta.OrderBy(tipo => tipo.Id).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<TipoCuenta>> ObtenerPorId(int id)
    {
        var tipoCuenta = await _baseDatos.TiposCuenta.FindAsync(id);
        if (tipoCuenta == null)
            return NotFound(new { mensaje = "Tipo de cuenta no encontrado." });

        return tipoCuenta;
    }

    [Authorize(Roles = Roles.Contador)]
    [HttpPost]
    public async Task<ActionResult<TipoCuenta>> Crear(TipoCuenta tipoCuenta)
    {
        tipoCuenta.Id = 0;
        _baseDatos.TiposCuenta.Add(tipoCuenta);
        await _baseDatos.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = tipoCuenta.Id }, tipoCuenta);
    }

    [Authorize(Roles = Roles.Contador)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Actualizar(int id, TipoCuenta datos)
    {
        var tipoCuenta = await _baseDatos.TiposCuenta.FindAsync(id);
        if (tipoCuenta == null)
            return NotFound(new { mensaje = "Tipo de cuenta no encontrado." });

        tipoCuenta.Descripcion = datos.Descripcion;
        tipoCuenta.Origen = datos.Origen;
        tipoCuenta.Estado = datos.Estado;
        await _baseDatos.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Roles = Roles.Contador)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var tipoCuenta = await _baseDatos.TiposCuenta.FindAsync(id);
        if (tipoCuenta == null)
            return NotFound(new { mensaje = "Tipo de cuenta no encontrado." });

        bool estaEnUso = await _baseDatos.CuentasContables.AnyAsync(cuenta => cuenta.TipoCuentaId == id);
        if (estaEnUso)
            return Conflict(new { mensaje = "No se puede eliminar: hay cuentas contables que usan este tipo de cuenta." });

        _baseDatos.TiposCuenta.Remove(tipoCuenta);
        await _baseDatos.SaveChangesAsync();

        return NoContent();
    }
}
