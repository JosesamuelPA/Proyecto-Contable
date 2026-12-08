using System.Text.Json.Serialization;

namespace Contabilidad.Api.Models.Publico;

/// <summary>Una entrada contable tal como la devuelve el WS público.</summary>
public class EntradaPublicaDto
{
    /// <summary>Id de la entrada.</summary>
    public int Id { get; set; }

    /// <summary>Número del asiento al que pertenece (agrupa sus débitos y créditos).</summary>
    public int NumeroAsiento { get; set; }

    public string Descripcion { get; set; } = string.Empty;
    public int SistemaAuxiliarId { get; set; }
    public string SistemaAuxiliarNombre { get; set; } = string.Empty;
    public int CuentaContableId { get; set; }
    public string CuentaContableDescripcion { get; set; } = string.Empty;

    /// <summary>"DB" (débito) o "CR" (crédito).</summary>
    public string TipoMovimiento { get; set; } = string.Empty;

    public DateOnly FechaAsiento { get; set; }
    public decimal Monto { get; set; }

    /// <summary>true = activa; false = anulada (no afecta el balance).</summary>
    public bool Estado { get; set; }

    /// <summary>Balance de la cuenta después de aplicar la entrada (solo en la respuesta del POST).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? BalanceCuenta { get; set; }
}

/// <summary>Cuenta del catálogo que acepta movimientos.</summary>
public class CuentaPublicaDto
{
    public int Id { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public string TipoCuenta { get; set; } = string.Empty;

    /// <summary>Movimiento que aumenta el balance de la cuenta: DB o CR.</summary>
    public string Origen { get; set; } = string.Empty;

    public decimal Balance { get; set; }
}

/// <summary>Sistema auxiliar activo que puede enviar entradas.</summary>
public class SistemaPublicoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

/// <summary>Formato de todos los errores del WS público.</summary>
public class ErrorPublicoDto
{
    /// <summary>Resumen del error.</summary>
    public string Mensaje { get; set; } = string.Empty;

    /// <summary>Detalle de cada problema encontrado (campo y motivo).</summary>
    public List<string> Errores { get; set; } = new();
}

/// <summary>Respuesta 201 al registrar un asiento (lote de entradas).</summary>
public class LoteRegistradoDto
{
    public string Mensaje { get; set; } = string.Empty;

    /// <summary>Número asignado al asiento. Úselo para consultarlo: GET /entradas-contables?numeroAsiento=...</summary>
    public int NumeroAsiento { get; set; }

    /// <summary>Cantidad de entradas (movimientos) guardadas.</summary>
    public int Cantidad { get; set; }
    public decimal TotalDebitos { get; set; }
    public decimal TotalCreditos { get; set; }
    public List<EntradaPublicaDto> Entradas { get; set; } = new();
}
