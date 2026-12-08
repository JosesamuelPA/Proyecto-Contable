using System.ComponentModel.DataAnnotations;

namespace Contabilidad.Api.Models;

/// <summary>
/// Tipo de moneda (Peso, Dólar, Euro...) con su última tasa cambiaria.
/// </summary>
public class TipoMoneda
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Este campo es obligatorio."), MaxLength(100)]
    public string Descripcion { get; set; } = string.Empty;

    [Range(0, double.MaxValue, ErrorMessage = "La tasa cambiaria no puede ser negativa.")]
    public decimal UltimaTasaCambiaria { get; set; }

    /// <summary>
    /// Fecha y hora en que la tasa se actualizó por última vez desde el WS de tasa de cambio.
    /// </summary>
    public DateTime? FechaActualizacionTasa { get; set; }

    public bool Estado { get; set; } = true;
}
