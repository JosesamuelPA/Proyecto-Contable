namespace Contabilidad.Api.Seguridad;

/// <summary>
/// Roles de los usuarios del sistema.
/// </summary>
public static class Roles
{
    /// <summary>Puede consultar, crear, modificar y eliminar.</summary>
    public const string Contador = "Contador";

    /// <summary>Solo puede consultar.</summary>
    public const string Operador = "Operador";
}
