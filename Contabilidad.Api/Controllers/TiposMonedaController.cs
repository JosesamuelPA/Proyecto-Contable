using Contabilidad.Api.Data;
using Contabilidad.Api.Models;
using Contabilidad.Api.Services;
using Contabilidad.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Contabilidad.Api.Controllers;

// Cualquier usuario con sesión puede consultar; solo el Contador puede crear, modificar o eliminar.
[Authorize]
[ApiController]
[Route("api/tipos-moneda")]
public class TiposMonedaController : ControllerBase
{
    private readonly ContabilidadDbContext _baseDatos;

    public TiposMonedaController(ContabilidadDbContext baseDatos)
    {
        _baseDatos = baseDatos;
    }

    [HttpGet]
    public async Task<ActionResult<List<TipoMoneda>>> ObtenerTodos()
    {
        return await _baseDatos.TiposMoneda.OrderBy(moneda => moneda.Id).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<TipoMoneda>> ObtenerPorId(int id)
    {
        var tipoMoneda = await _baseDatos.TiposMoneda.FindAsync(id);
        if (tipoMoneda == null)
            return NotFound(new { mensaje = "Tipo de moneda no encontrado." });

        return tipoMoneda;
    }

    [Authorize(Roles = Roles.Contador)]
    [HttpPost]
    public async Task<ActionResult<TipoMoneda>> Crear(TipoMoneda tipoMoneda)
    {
        tipoMoneda.Id = 0;
        _baseDatos.TiposMoneda.Add(tipoMoneda);
        await _baseDatos.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = tipoMoneda.Id }, tipoMoneda);
    }

    [Authorize(Roles = Roles.Contador)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Actualizar(int id, TipoMoneda datos)
    {
        var tipoMoneda = await _baseDatos.TiposMoneda.FindAsync(id);
        if (tipoMoneda == null)
            return NotFound(new { mensaje = "Tipo de moneda no encontrado." });

        tipoMoneda.Descripcion = datos.Descripcion;
        tipoMoneda.UltimaTasaCambiaria = datos.UltimaTasaCambiaria;
        tipoMoneda.Estado = datos.Estado;
        await _baseDatos.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Consulta el WS de tasa de cambio y actualiza las tasas de las monedas configuradas.
    /// Devuelve, por moneda, si se actualizó o si se mantuvo la última tasa guardada.
    /// </summary>
    [Authorize(Roles = Roles.Contador)]
    [HttpPost("actualizar-tasas")]
    public async Task<ActionResult<List<ResultadoTasa>>> ActualizarTasas([FromServices] ServicioTasaCambio servicioTasas)
    {
        return await servicioTasas.ActualizarTasasAsync();
    }

    [Authorize(Roles = Roles.Contador)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var tipoMoneda = await _baseDatos.TiposMoneda.FindAsync(id);
        if (tipoMoneda == null)
            return NotFound(new { mensaje = "Tipo de moneda no encontrado." });

        _baseDatos.TiposMoneda.Remove(tipoMoneda);
        await _baseDatos.SaveChangesAsync();

        return NoContent();
    }
}
