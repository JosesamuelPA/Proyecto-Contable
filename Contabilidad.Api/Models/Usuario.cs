using System.ComponentModel.DataAnnotations;

namespace Contabilidad.Api.Models;

/// <summary>
/// Usuario que entra al sistema. La contraseña nunca se guarda en texto plano: solo su hash (PBKDF2).
/// </summary>
public class Usuario
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string NombreCompleto { get; set; } = string.Empty;

    /// <summary>
    /// Hash de la contraseña con su sal, en el formato de <see cref="Seguridad.Contrasenas"/>.
    /// </summary>
    [Required]
    public string ClaveHash { get; set; } = string.Empty;

    /// <summary>
    /// "Contador" (consulta y modifica) u "Operador" (solo consulta). Ver <see cref="Seguridad.Roles"/>.
    /// </summary>
    [Required, MaxLength(20)]
    public string Rol { get; set; } = Seguridad.Roles.Operador;

    public bool Estado { get; set; } = true;
}
