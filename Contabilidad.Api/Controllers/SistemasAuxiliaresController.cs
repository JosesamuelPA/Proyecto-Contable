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
[Route("api/sistemas-auxiliares")]
public class SistemasAuxiliaresController : ControllerBase
{
    private readonly ContabilidadDbContext _baseDatos;

    public SistemasAuxiliaresController(ContabilidadDbContext baseDatos)
    {
        _baseDatos = baseDatos;
    }

    [HttpGet]
    public async Task<ActionResult<List<SistemaAuxiliar>>> ObtenerTodos()
    {
        return await _baseDatos.SistemasAuxiliares.OrderBy(sistema => sistema.Id).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<SistemaAuxiliar>> ObtenerPorId(int id)
    {
        var sistemaAuxiliar = await _baseDatos.SistemasAuxiliares.FindAsync(id);
        if (sistemaAuxiliar == null)
            return NotFound(new { mensaje = "Sistema auxiliar no encontrado." });

        return sistemaAuxiliar;
    }

    [Authorize(Roles = Roles.Contador)]
    [HttpPost]
    public async Task<ActionResult<SistemaAuxiliar>> Crear(SistemaAuxiliar sistemaAuxiliar)
    {
        sistemaAuxiliar.Id = 0;
        _baseDatos.SistemasAuxiliares.Add(sistemaAuxiliar);
        await _baseDatos.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = sistemaAuxiliar.Id }, sistemaAuxiliar);
    }

    [Authorize(Roles = Roles.Contador)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Actualizar(int id, SistemaAuxiliar datos)
    {
        var sistemaAuxiliar = await _baseDatos.SistemasAuxiliares.FindAsync(id);
        if (sistemaAuxiliar == null)
            return NotFound(new { mensaje = "Sistema auxiliar no encontrado." });

        sistemaAuxiliar.Nombre = datos.Nombre;
        sistemaAuxiliar.Estado = datos.Estado;
        await _baseDatos.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Roles = Roles.Contador)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var sistemaAuxiliar = await _baseDatos.SistemasAuxiliares.FindAsync(id);
        if (sistemaAuxiliar == null)
            return NotFound(new { mensaje = "Sistema auxiliar no encontrado." });

        bool tieneEntradas = await _baseDatos.EntradasContables.AnyAsync(entrada => entrada.SistemaAuxiliarId == id);
        if (tieneEntradas)
            return Conflict(new { mensaje = "No se puede eliminar: este sistema tiene entradas contables registradas." });

        _baseDatos.SistemasAuxiliares.Remove(sistemaAuxiliar);
        await _baseDatos.SaveChangesAsync();

        return NoContent();
    }
}
