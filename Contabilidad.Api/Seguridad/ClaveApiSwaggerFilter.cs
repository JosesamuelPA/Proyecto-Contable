using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Contabilidad.Api.Seguridad;

/// <summary>
/// Marca en Swagger (con el candado) solo las rutas protegidas con [ClaveApi],
/// para que el botón "Authorize" envíe el header X-Api-Key en esas rutas.
/// </summary>
public class ClaveApiSwaggerFilter : IOperationFilter
{
    public const string NombreEsquema = "ClaveApi";

    public void Apply(OpenApiOperation operacion, OperationFilterContext contexto)
    {
        var atributos = contexto.MethodInfo.GetCustomAttributes(true)
            .Concat(contexto.MethodInfo.DeclaringType?.GetCustomAttributes(true) ?? Array.Empty<object>());

        if (!atributos.OfType<ClaveApiAttribute>().Any())
            return;

        operacion.Security ??= new List<OpenApiSecurityRequirement>();
        operacion.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(NombreEsquema, contexto.Document)] = new List<string>()
        });
    }
}
