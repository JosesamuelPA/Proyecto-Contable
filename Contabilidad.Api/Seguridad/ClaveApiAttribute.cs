using System.Security.Cryptography;
using System.Text;
using Contabilidad.Api.Models.Publico;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Contabilidad.Api.Seguridad;

/// <summary>
/// Protege un controlador del WS público: exige el header X-Api-Key con la clave única del WS.
/// La clave se configura fuera del repositorio (user-secrets o variable de entorno) en "WsPublico:ApiKey".
/// Si la clave no está configurada, el WS rechaza todas las peticiones.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class ClaveApiAttribute : Attribute, IAuthorizationFilter
{
    public const string NombreHeader = "X-Api-Key";

    public void OnAuthorization(AuthorizationFilterContext contexto)
    {
        var configuracion = contexto.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        string? claveConfigurada = configuracion["WsPublico:ApiKey"];
        string claveRecibida = contexto.HttpContext.Request.Headers[NombreHeader].ToString();

        if (string.IsNullOrWhiteSpace(claveConfigurada))
        {
            contexto.Result = Respuesta(StatusCodes.Status503ServiceUnavailable,
                "El WS público no está habilitado: falta configurar la clave WsPublico:ApiKey en la API.");
            return;
        }

        if (string.IsNullOrWhiteSpace(claveRecibida))
        {
            contexto.Result = Respuesta(StatusCodes.Status401Unauthorized, $"Falta el header {NombreHeader}.");
            return;
        }

        // Comparación de tiempo constante: no revela por el tiempo de respuesta cuántos caracteres coinciden.
        bool claveCorrecta = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(claveRecibida), Encoding.UTF8.GetBytes(claveConfigurada));

        if (!claveCorrecta)
            contexto.Result = Respuesta(StatusCodes.Status401Unauthorized, "La clave de API no es válida.");
    }

    private static ObjectResult Respuesta(int codigo, string mensaje) =>
        new(new ErrorPublicoDto { Mensaje = mensaje }) { StatusCode = codigo };
}
