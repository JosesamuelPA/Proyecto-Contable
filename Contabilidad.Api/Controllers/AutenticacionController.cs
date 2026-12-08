using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Contabilidad.Api.Data;
using Contabilidad.Api.Models;
using Contabilidad.Api.Seguridad;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Contabilidad.Api.Controllers;

/// <summary>
/// Inicio de sesión de los usuarios del sistema. Devuelve un token que se envía en el header
/// "Authorization: Bearer {token}" en las demás rutas de la API.
/// </summary>
[ApiController]
[Route("api/autenticacion")]
public class AutenticacionController : ControllerBase
{
    private readonly ContabilidadDbContext _baseDatos;

    public AutenticacionController(ContabilidadDbContext baseDatos)
    {
        _baseDatos = baseDatos;
    }

    public record DatosInicioSesion(string NombreUsuario, string Clave);

    public class DatosRegistro
    {
        [Required(ErrorMessage = "El usuario es obligatorio.")]
        [RegularExpression("^[a-zA-Z0-9._]{3,50}$",
            ErrorMessage = "El usuario debe tener de 3 a 50 caracteres: letras, números, punto o guion bajo.")]
        public string NombreUsuario { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre completo es obligatorio."), MaxLength(100)]
        public string NombreCompleto { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [MinLength(6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
        public string Clave { get; set; } = string.Empty;
    }

    /// <summary>
    /// Verifica usuario y contraseña y devuelve el token de acceso (accessToken).
    /// </summary>
    [HttpPost("iniciar-sesion")]
    [AllowAnonymous]
    public async Task<IActionResult> IniciarSesion(DatosInicioSesion datos)
    {
        var usuario = await _baseDatos.Usuarios
            .FirstOrDefaultAsync(u => u.NombreUsuario == datos.NombreUsuario.Trim().ToLower() && u.Estado);

        if (usuario == null || !Contrasenas.Verificar(datos.Clave, usuario.ClaveHash))
            return Unauthorized(new { mensaje = "Usuario o contraseña incorrectos." });

        var identidad = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, usuario.NombreUsuario),
            new Claim(ClaimTypes.GivenName, usuario.NombreCompleto),
            new Claim(ClaimTypes.Role, usuario.Rol),
        }, BearerTokenDefaults.AuthenticationScheme);

        return SignIn(new ClaimsPrincipal(identidad), BearerTokenDefaults.AuthenticationScheme);
    }

    /// <summary>
    /// Crea una cuenta nueva. Por seguridad, quien se registra queda siempre como Operador (solo consulta);
    /// un Contador puede cambiarle el rol después en /api/usuarios.
    /// </summary>
    [HttpPost("registrarse")]
    [AllowAnonymous]
    public async Task<IActionResult> Registrarse(DatosRegistro datos)
    {
        string nombreUsuario = datos.NombreUsuario.Trim().ToLower();
        if (await _baseDatos.Usuarios.AnyAsync(u => u.NombreUsuario == nombreUsuario))
            return Conflict(new { mensaje = $"El usuario '{nombreUsuario}' ya existe. Elija otro." });

        var usuario = new Usuario
        {
            NombreUsuario = nombreUsuario,
            NombreCompleto = datos.NombreCompleto.Trim(),
            ClaveHash = Contrasenas.Hashear(datos.Clave),
            Rol = Roles.Operador,
        };
        _baseDatos.Usuarios.Add(usuario);
        await _baseDatos.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created,
            new { usuario.Id, usuario.NombreUsuario, usuario.NombreCompleto, usuario.Rol });
    }

    /// <summary>
    /// Datos del usuario dueño del token (sin el hash de la contraseña).
    /// </summary>
    [HttpGet("usuario-actual")]
    [Authorize]
    public async Task<IActionResult> UsuarioActual()
    {
        var usuario = await BuscarUsuarioActual();
        if (usuario == null)
            return Unauthorized(new { mensaje = "El usuario de la sesión ya no existe." });

        return Ok(new { usuario.Id, usuario.NombreUsuario, usuario.NombreCompleto, usuario.Rol });
    }

    public class DatosPerfil
    {
        [Required(ErrorMessage = "El usuario es obligatorio.")]
        [RegularExpression("^[a-zA-Z0-9._]{3,50}$",
            ErrorMessage = "El usuario debe tener de 3 a 50 caracteres: letras, números, punto o guion bajo.")]
        public string NombreUsuario { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre completo es obligatorio."), MaxLength(100)]
        public string NombreCompleto { get; set; } = string.Empty;

        /// <summary>Se pide siempre para confirmar que es el dueño de la cuenta.</summary>
        [Required(ErrorMessage = "Escriba su contraseña actual para guardar los cambios.")]
        public string ClaveActual { get; set; } = string.Empty;

        /// <summary>Opcional: si viene vacía, la contraseña no cambia.</summary>
        [MinLength(6, ErrorMessage = "La contraseña nueva debe tener al menos 6 caracteres.")]
        public string? ClaveNueva { get; set; }
    }

    /// <summary>
    /// El usuario cambia su nombre, su usuario o su contraseña. El rol no se puede cambiar aquí.
    /// </summary>
    [HttpPut("perfil")]
    [Authorize]
    public async Task<IActionResult> ActualizarPerfil(DatosPerfil datos)
    {
        var usuario = await BuscarUsuarioActual();
        if (usuario == null)
            return Unauthorized(new { mensaje = "El usuario de la sesión ya no existe." });

        if (!Contrasenas.Verificar(datos.ClaveActual, usuario.ClaveHash))
            return BadRequest(new { mensaje = "La contraseña actual no es correcta." });

        string nombreUsuario = datos.NombreUsuario.Trim().ToLower();
        if (await _baseDatos.Usuarios.AnyAsync(u => u.NombreUsuario == nombreUsuario && u.Id != usuario.Id))
            return Conflict(new { mensaje = $"El usuario '{nombreUsuario}' ya existe. Elija otro." });

        usuario.NombreUsuario = nombreUsuario;
        usuario.NombreCompleto = datos.NombreCompleto.Trim();
        if (!string.IsNullOrEmpty(datos.ClaveNueva))
            usuario.ClaveHash = Contrasenas.Hashear(datos.ClaveNueva);
        await _baseDatos.SaveChangesAsync();

        return Ok(new { usuario.Id, usuario.NombreUsuario, usuario.NombreCompleto, usuario.Rol });
    }

    private async Task<Usuario?> BuscarUsuarioActual()
    {
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int id);
        return await _baseDatos.Usuarios.FirstOrDefaultAsync(u => u.Id == id && u.Estado);
    }
}
