using System.ComponentModel.DataAnnotations;

namespace Contabilidad.Api.Models;

/// <summary>
/// Asiento contable que se registra o edita desde la web: datos comunes y sus movimientos.
/// Cada movimiento se guarda como una entrada contable con el mismo número de asiento.
/// </summary>
public class AsientoDto
{
    /// <summary>Solo en las respuestas: número del asiento.</summary>
    public int NumeroAsiento { get; set; }

    [Required(ErrorMessage = "La descripción es obligatoria."), MaxLength(200)]
    public string Descripcion { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione el sistema auxiliar.")]
    public int SistemaAuxiliarId { get; set; }

    public DateOnly FechaAsiento { get; set; }

    /// <summary>Si es false el asiento queda anulado: sus entradas no afectan los balances.</summary>
    public bool Estado { get; set; } = true;

    [Required(ErrorMessage = "Agregue los movimientos del asiento."),
     MinLength(2, ErrorMessage = "El asiento debe tener al menos 2 movimientos (un débito y un crédito).")]
    public List<LineaAsientoDto> Lineas { get; set; } = new();
}

/// <summary>Un movimiento del asiento.</summary>
public class LineaAsientoDto
{
    /// <summary>Solo en las respuestas: Id de la entrada contable.</summary>
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione la cuenta de cada movimiento.")]
    public int CuentaContableId { get; set; }

    [Required, RegularExpression("DB|CR", ErrorMessage = "El tipo de movimiento debe ser DB o CR.")]
    public string TipoMovimiento { get; set; } = "DB";

    [Range(0.01, double.MaxValue, ErrorMessage = "El monto de cada movimiento debe ser mayor que cero.")]
    public decimal Monto { get; set; }
}
