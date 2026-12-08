using System.Security.Claims;
using Contabilidad.Api.Data;
using Contabilidad.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Contabilidad.Api.Controllers;

/// <summary>
/// Administración de usuarios: solo el Contador puede ver la lista y cambiar el rol de un usuario.
/// </summary>
[Authorize(Roles = Roles.Contador)]
[ApiController]
[Route("api/usuarios")]
public class UsuariosController : ControllerBase
{
    private readonly ContabilidadDbContext _baseDatos;

    public UsuariosController(ContabilidadDbContext baseDatos)
    {
        _baseDatos = baseDatos;
    }

    public record DatosRol(string Rol);

    /// <summary>
    /// Lista de usuarios (sin el hash de la contraseña).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ObtenerTodos()
    {
        var usuarios = await _baseDatos.Usuarios
            .OrderBy(u => u.Id)
            .Select(u => new { u.Id, u.NombreUsuario, u.NombreCompleto, u.Rol, u.Estado })
            .ToListAsync();
        return Ok(usuarios);
    }

    /// <summary>
    /// Cambia el rol de un usuario a "Contador" u "Operador".
    /// </summary>
    [HttpPut("{id}/rol")]
    public async Task<IActionResult> CambiarRol(int id, DatosRol datos)
    {
        if (datos.Rol != Roles.Contador && datos.Rol != Roles.Operador)
            return BadRequest(new { mensaje = "El rol debe ser Contador u Operador." });

        var usuario = await _baseDatos.Usuarios.FindAsync(id);
        if (usuario == null)
            return NotFound(new { mensaje = "Usuario no encontrado." });

        // Evita que el Contador se quite a sí mismo el permiso y el sistema quede sin administrador.
        if (usuario.Id.ToString() == User.FindFirstValue(ClaimTypes.NameIdentifier))
            return BadRequest(new { mensaje = "No puede cambiar su propio rol." });

        usuario.Rol = datos.Rol;
        await _baseDatos.SaveChangesAsync();
        return NoContent();
    }
}
