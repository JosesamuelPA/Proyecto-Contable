using System.ComponentModel.DataAnnotations;

namespace Contabilidad.Api.Models;

/// <summary>
/// Cuenta del catálogo de cuentas contables.
/// </summary>
public class CuentaContable
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Este campo es obligatorio."), MaxLength(150)]
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Relación con la tabla TiposCuenta.</summary>
    public int TipoCuentaId { get; set; }
    public TipoCuenta? TipoCuenta { get; set; }

    public bool PermiteTransacciones { get; set; }

    [Range(1, 3, ErrorMessage = "El nivel debe estar entre 1 y 3.")]
    public int Nivel { get; set; } = 1;

    /// <summary>Cuenta padre dentro del catálogo (opcional, solo para niveles 2 y 3).</summary>
    public int? CuentaMayorId { get; set; }
    public CuentaContable? CuentaMayor { get; set; }

    public decimal Balance { get; set; }

    public bool Estado { get; set; } = true;
}
