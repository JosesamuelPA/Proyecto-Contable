using System.ComponentModel.DataAnnotations;

namespace Contabilidad.Api.Models;

/// <summary>
/// Entrada contable: un movimiento de débito o crédito sobre una cuenta.
/// Las entradas con el mismo NumeroAsiento forman un asiento (partida doble: débitos = créditos).
/// </summary>
public class EntradaContable
{
    public int Id { get; set; }

    /// <summary>Identificador del asiento al que pertenece la entrada.</summary>
    public int NumeroAsiento { get; set; }

    [Required(ErrorMessage = "Este campo es obligatorio."), MaxLength(200)]
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Sistema que originó la entrada (Contabilidad, Nómina, Facturación...).</summary>
    public int SistemaAuxiliarId { get; set; }
    public SistemaAuxiliar? SistemaAuxiliar { get; set; }

    /// <summary>Cuenta afectada por el movimiento.</summary>
    public int CuentaContableId { get; set; }
    public CuentaContable? CuentaContable { get; set; }

    /// <summary>"DB" (Débito) o "CR" (Crédito).</summary>
    [Required(ErrorMessage = "El tipo de movimiento es obligatorio."), RegularExpression("DB|CR", ErrorMessage = "El tipo de movimiento debe ser DB o CR.")]
    public string TipoMovimiento { get; set; } = "DB";

    public DateOnly FechaAsiento { get; set; }

    [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor que cero.")]
    public decimal Monto { get; set; }

    /// <summary>Solo las entradas activas afectan el balance de la cuenta.</summary>
    public bool Estado { get; set; } = true;
}
