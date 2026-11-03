using System.ComponentModel.DataAnnotations;

namespace Contabilidad.Api.Models;

/// <summary>
/// Tipo de cuenta contable (Activo, Pasivo, Capital, Ingresos, Gastos...).
/// </summary>
public class TipoCuenta
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Este campo es obligatorio."), MaxLength(100)]
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Origen del tipo de cuenta: "DB" (Débito) o "CR" (Crédito).</summary>
    [Required(ErrorMessage = "El origen es obligatorio."), RegularExpression("DB|CR", ErrorMessage = "El origen debe ser DB o CR.")]
    public string Origen { get; set; } = "DB";

    public bool Estado { get; set; } = true;
}
