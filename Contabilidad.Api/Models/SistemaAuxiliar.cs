using System.ComponentModel.DataAnnotations;

namespace Contabilidad.Api.Models;

/// <summary>
/// Sistema auxiliar que puede generar entradas contables (Nómina, Facturación, etc.).
/// </summary>
public class SistemaAuxiliar
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Este campo es obligatorio."), MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    public bool Estado { get; set; } = true;
}
