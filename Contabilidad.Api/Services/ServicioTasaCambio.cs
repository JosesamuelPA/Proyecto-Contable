using Contabilidad.Api.Data;
using Contabilidad.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Contabilidad.Api.Services;

/// <summary>
/// Consulta el WS público de tasa de cambio y guarda las tasas en la tabla TiposMoneda.
/// La configuración está en la sección "TasaCambio" de appsettings.json.
/// </summary>
public class ServicioTasaCambio
{
    private readonly HttpClient _http;
    private readonly ContabilidadDbContext _baseDatos;
    private readonly IConfiguration _configuracion;
    private readonly ILogger<ServicioTasaCambio> _log;

    public ServicioTasaCambio(HttpClient http, ContabilidadDbContext baseDatos,
        IConfiguration configuracion, ILogger<ServicioTasaCambio> log)
    {
        _http = http;
        _baseDatos = baseDatos;
        _configuracion = configuracion;
        _log = log;
    }

    /// <summary>
    /// Pide la tasa de cada moneda configurada y la inserta o actualiza (upsert) por su descripción.
    /// Si el WS falla para una moneda, se conserva la última tasa guardada en la base de datos.
    /// Devuelve, por cada moneda, si se actualizó o no y la tasa que quedó vigente, para mostrarlo en la web.
    /// </summary>
    public async Task<List<ResultadoTasa>> ActualizarTasasAsync()
    {
        var resultados = new List<ResultadoTasa>();
        var urlBase = _configuracion["TasaCambio:UrlBase"];
        var claveApi = _configuracion["TasaCambio:ApiKey"];
        var monedas = _configuracion.GetSection("TasaCambio:Monedas").Get<Dictionary<string, string>>() ?? new();
        var faltaConfiguracion = string.IsNullOrWhiteSpace(urlBase) || string.IsNullOrWhiteSpace(claveApi);

        if (faltaConfiguracion)
            _log.LogWarning("Tasas de cambio: falta UrlBase o ApiKey en la sección TasaCambio. No se actualizaron las tasas.");

        foreach (var (codigo, descripcion) in monedas)
        {
            string motivo;
            try
            {
                var tasa = faltaConfiguracion ? null : await ConsultarTasaAsync(urlBase!, claveApi!, codigo);
                if (tasa != null)
                {
                    var tipoMoneda = await _baseDatos.TiposMoneda.FirstOrDefaultAsync(moneda => moneda.Descripcion == descripcion);
                    if (tipoMoneda == null)
                    {
                        tipoMoneda = new TipoMoneda { Descripcion = descripcion, Estado = true };
                        _baseDatos.TiposMoneda.Add(tipoMoneda);
                    }

                    tipoMoneda.UltimaTasaCambiaria = tasa.Tasa;
                    tipoMoneda.FechaActualizacionTasa = DateTime.Now;
                    await _baseDatos.SaveChangesAsync();

                    _log.LogInformation("Tasas de cambio: {Descripcion} ({Codigo}) actualizada a {Tasa}.", descripcion, codigo, tasa.Tasa);
                    resultados.Add(new ResultadoTasa(codigo, descripcion, true, tipoMoneda.UltimaTasaCambiaria,
                        tipoMoneda.FechaActualizacionTasa, "Actualizada desde el WS."));
                    continue;
                }

                motivo = faltaConfiguracion
                    ? "Falta configurar la URL o la clave del WS."
                    : "El WS no devolvió una tasa válida.";
            }
            catch (Exception error)
            {
                // Un fallo con una moneda no detiene las demás ni el arranque de la API.
                _log.LogError("Tasas de cambio: no se pudo actualizar {Codigo}. {Mensaje}", codigo, error.Message);
                motivo = "No se pudo conectar con el WS.";
            }

            // No se actualizó: queda la última tasa que ya estaba guardada en la base de datos.
            var guardada = await _baseDatos.TiposMoneda.AsNoTracking().FirstOrDefaultAsync(moneda => moneda.Descripcion == descripcion);
            resultados.Add(new ResultadoTasa(codigo, descripcion, false, guardada?.UltimaTasaCambiaria,
                guardada?.FechaActualizacionTasa, motivo));
        }

        return resultados;
    }

    private async Task<TasaCambioRespuesta?> ConsultarTasaAsync(string urlBase, string claveApi, string codigo)
    {
        using var solicitud = new HttpRequestMessage(HttpMethod.Get, $"{urlBase.TrimEnd('/')}/{codigo}");
        solicitud.Headers.Add("X-Api-Key", claveApi);

        using var respuesta = await _http.SendAsync(solicitud);
        if (!respuesta.IsSuccessStatusCode)
        {
            _log.LogWarning("Tasas de cambio: el WS respondió {Estado} para {Codigo}.", (int)respuesta.StatusCode, codigo);
            return null;
        }

        var tasa = await respuesta.Content.ReadFromJsonAsync<TasaCambioRespuesta>();
        if (tasa == null || tasa.Tasa < 0)
        {
            _log.LogWarning("Tasas de cambio: respuesta no válida para {Codigo}.", codigo);
            return null;
        }

        return tasa;
    }

    /// <summary>
    /// Formato de respuesta del WS: { "codigoMoneda": "DOL", "tasa": 63.5, "fechaVigencia": "2026-12-07" }
    /// </summary>
    private record TasaCambioRespuesta(string CodigoMoneda, decimal Tasa, DateOnly FechaVigencia);
}

/// <summary>
/// Resultado de la actualización de una moneda. Si Actualizada es false, Tasa es la última guardada en la base de datos
/// y FechaActualizacionTasa indica cuándo se trajo del WS por última vez (null si nunca).
/// </summary>
public record ResultadoTasa(string Codigo, string Descripcion, bool Actualizada, decimal? Tasa,
    DateTime? FechaActualizacionTasa, string Mensaje);
