using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Contabilidad.Api.Models.Publico;

/// <summary>
/// Asiento completo en un solo envío (lote). Comparten sistema auxiliar, descripción y fecha;
/// cada movimiento lleva su cuenta, tipo y monto. Débitos y créditos deben sumar lo mismo (partida doble).
/// Se guardan todas las entradas con el mismo número de asiento, o ninguna.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class LoteEntradasPublicasDto
{
    /// <summary>Id del sistema auxiliar que origina el asiento (ver GET /sistemas-auxiliares).</summary>
    /// <example>2</example>
    [Required(ErrorMessage = "El sistema auxiliar es obligatorio."),
     Range(1, int.MaxValue, ErrorMessage = "El sistema auxiliar no es válido.")]
    public int? SistemaAuxiliarId { get; set; }

    /// <summary>Descripción del asiento, máximo 200 caracteres. Se usa en todos los movimientos que no traigan la suya.</summary>
    /// <example>Pago de nómina diciembre</example>
    [Required(ErrorMessage = "La descripción es obligatoria."),
     MaxLength(200, ErrorMessage = "La descripción no puede tener más de 200 caracteres.")]
    public string? Descripcion { get; set; }

    /// <summary>Fecha del asiento (AAAA-MM-DD). Opcional: si no se envía se usa la fecha de hoy.</summary>
    /// <example>2026-12-07</example>
    public DateOnly? FechaAsiento { get; set; }

    /// <summary>Movimientos del asiento: entre 2 y 100 (al menos un débito y un crédito).</summary>
    [Required(ErrorMessage = "Debe enviar la lista de movimientos."),
     MinLength(2, ErrorMessage = "El asiento debe tener al menos 2 movimientos (un débito y un crédito)."),
     MaxLength(100, ErrorMessage = "No se pueden enviar más de 100 movimientos a la vez.")]
    public List<MovimientoPublicoDto>? Movimientos { get; set; }
}

/// <summary>Un movimiento (débito o crédito) sobre una cuenta dentro de un lote.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class MovimientoPublicoDto
{
    /// <summary>Id de la cuenta contable (ver GET /cuentas-contables). Debe permitir transacciones.</summary>
    /// <example>12</example>
    [Required(ErrorMessage = "La cuenta contable es obligatoria."),
     Range(1, int.MaxValue, ErrorMessage = "La cuenta contable no es válida.")]
    public int? CuentaContableId { get; set; }

    /// <summary>"DB" (débito) o "CR" (crédito).</summary>
    /// <example>DB</example>
    [Required(ErrorMessage = "El tipo de movimiento es obligatorio."),
     RegularExpression("^(DB|CR)$", ErrorMessage = "El tipo de movimiento debe ser DB o CR.")]
    public string? TipoMovimiento { get; set; }

    /// <summary>Monto en pesos dominicanos, mayor que cero y con 2 decimales como máximo.</summary>
    /// <example>1700</example>
    [Required(ErrorMessage = "El monto es obligatorio."),
     Range(typeof(decimal), "0.01", "999999999999.99", ErrorMessage = "El monto debe ser mayor que cero.")]
    public decimal? Monto { get; set; }

    /// <summary>Opcional: descripción propia de este movimiento. Si no se envía se usa la del asiento.</summary>
    /// <example>Nómina departamento de ventas</example>
    [MaxLength(200, ErrorMessage = "La descripción no puede tener más de 200 caracteres.")]
    public string? Descripcion { get; set; }
}
