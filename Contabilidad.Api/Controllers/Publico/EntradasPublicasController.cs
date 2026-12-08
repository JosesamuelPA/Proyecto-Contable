using Contabilidad.Api.Data;
using Contabilidad.Api.Models;
using Contabilidad.Api.Models.Publico;
using Contabilidad.Api.Seguridad;
using Contabilidad.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Contabilidad.Api.Controllers.Publico;

// WS público para que los sistemas auxiliares (Nómina, Facturación, Inventario...) registren asientos
// en Contabilidad. Todas las rutas exigen el header X-Api-Key con la clave única del WS.
//
// No usa [ApiController] a propósito: así todos los errores (JSON mal formado, campos faltantes,
// reglas de negocio) salen con el mismo formato { "mensaje": "...", "errores": [...] }.
[Route("api/v1/public")]
[ClaveApi]
[Produces("application/json")]
[Tags("WS público (sistemas auxiliares)")]
public class EntradasPublicasController : ControllerBase
{
    private readonly ContabilidadDbContext _baseDatos;
    private readonly ServicioAsientos _asientos;

    public EntradasPublicasController(ContabilidadDbContext baseDatos, ServicioAsientos asientos)
    {
        _baseDatos = baseDatos;
        _asientos = asientos;
    }

    /// <summary>
    /// (No disponible) Registrar un movimiento suelto. Use POST /entradas-contables/lote.
    /// </summary>
    /// <remarks>
    /// **Esta ruta no registra nada y siempre responde 400.**
    ///
    /// La contabilidad usa partida doble: cada asiento necesita al menos un débito y un crédito que sumen lo mismo.
    /// Un solo movimiento nunca cumple esa regla, por eso los asientos se envían completos a
    /// `POST /api/v1/public/entradas-contables/lote`.
    /// </remarks>
    /// <response code="400">Siempre: indica que se use /entradas-contables/lote.</response>
    [HttpPost("entradas-contables")]
    [ProducesResponseType(typeof(ErrorPublicoDto), StatusCodes.Status400BadRequest)]
    public IActionResult RegistrarEntrada()
    {
        return Error(400, "Un movimiento suelto no se puede registrar: la contabilidad usa partida doble.",
            new List<string>
            {
                "Envíe el asiento completo a POST /api/v1/public/entradas-contables/lote, " +
                "con al menos un débito y un crédito que sumen lo mismo."
            });
    }

    /// <summary>
    /// Registrar un asiento contable (partida doble) con todos sus movimientos.
    /// </summary>
    /// <remarks>
    /// Envíe el asiento completo: el sistema auxiliar que lo origina, una descripción, la fecha (opcional) y la lista
    /// de movimientos. Cada movimiento es un débito (`DB`) o un crédito (`CR`) sobre una cuenta.
    ///
    /// **Reglas**
    /// - Entre 2 y 100 movimientos, con al menos un débito y un crédito.
    /// - La suma de los débitos debe ser igual a la suma de los créditos.
    /// - Cada cuenta debe existir, estar activa y permitir transacciones (consulte `GET /cuentas-contables`).
    /// - El sistema auxiliar debe existir y estar activo (consulte `GET /sistemas-auxiliares`).
    /// - Montos mayores que 0 y con 2 decimales como máximo. No se aceptan campos desconocidos.
    ///
    /// **Resultado:** cada movimiento se guarda como una entrada contable con el mismo `numeroAsiento` y se
    /// actualiza el balance de su cuenta. Si cualquier regla falla no se guarda ningún movimiento.
    ///
    /// Ejemplo: pago de nómina de 1,700 pagado desde el banco.
    ///
    ///     {
    ///       "sistemaAuxiliarId": 2,
    ///       "descripcion": "Pago de nómina diciembre",
    ///       "fechaAsiento": "2026-12-07",
    ///       "movimientos": [
    ///         { "cuentaContableId": 12, "tipoMovimiento": "DB", "monto": 1700 },
    ///         { "cuentaContableId": 4,  "tipoMovimiento": "CR", "monto": 1700 }
    ///       ]
    ///     }
    /// </remarks>
    /// <param name="datos">Asiento con sus movimientos.</param>
    /// <response code="201">Asiento guardado. Devuelve el número de asiento, los totales y las entradas creadas.</response>
    /// <response code="400">JSON mal formado, campo faltante o inválido, asiento descuadrado, o sistema/cuenta no válidos. Nada se guardó.</response>
    /// <response code="401">Falta el header X-Api-Key o la clave no es válida.</response>
    [HttpPost("entradas-contables/lote")]
    [ProducesResponseType(typeof(LoteRegistradoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorPublicoDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorPublicoDto), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RegistrarLote([FromBody] LoteEntradasPublicasDto? datos)
    {
        // 1. Formato del JSON y campos obligatorios (atributos de LoteEntradasPublicasDto).
        if (!ModelState.IsValid || datos == null)
            return Error(400, "El JSON enviado no es válido.", ErroresDelModelo());

        var lineas = datos.Movimientos!
            .Select(movimiento => new LineaAsiento(movimiento.CuentaContableId!.Value, movimiento.TipoMovimiento!,
                                                   movimiento.Monto!.Value, movimiento.Descripcion))
            .ToList();

        // 2. Reglas contables (las mismas que el registro de entradas de la web).
        var errores = await _asientos.ValidarAsync(datos.SistemaAuxiliarId!.Value, lineas, i => $"Movimientos[{i}].");
        if (errores.Count > 0)
            return Error(400, "El asiento no cumple las reglas contables. No se guardó ningún movimiento.", errores);

        // 3. Guardar todas las entradas con el mismo número de asiento, en una sola transacción.
        var entradas = await _asientos.CrearAsync(datos.SistemaAuxiliarId.Value, datos.Descripcion!,
            datos.FechaAsiento ?? DateOnly.FromDateTime(DateTime.Today), estado: true, lineas);

        var respuesta = new LoteRegistradoDto
        {
            Mensaje = "Asiento registrado correctamente.",
            NumeroAsiento = entradas[0].NumeroAsiento,
            Cantidad = entradas.Count,
            TotalDebitos = entradas.Where(entrada => entrada.TipoMovimiento == "DB").Sum(entrada => entrada.Monto),
            TotalCreditos = entradas.Where(entrada => entrada.TipoMovimiento == "CR").Sum(entrada => entrada.Monto),
            Entradas = entradas.Select(AEntradaPublica).ToList()
        };

        return StatusCode(StatusCodes.Status201Created, respuesta);
    }

    /// <summary>
    /// Consultar entradas contables, con filtros opcionales.
    /// </summary>
    /// <remarks>
    /// Devuelve las entradas ordenadas de la más reciente a la más antigua. Todos los filtros son opcionales y se
    /// pueden combinar. Ejemplo: `?numeroAsiento=6` devuelve todos los movimientos del asiento 6.
    /// </remarks>
    /// <param name="sistemaAuxiliarId">Solo las entradas de este sistema auxiliar.</param>
    /// <param name="cuentaId">Solo las entradas de esta cuenta contable.</param>
    /// <param name="desde">Fecha inicial (AAAA-MM-DD), incluida.</param>
    /// <param name="hasta">Fecha final (AAAA-MM-DD), incluida.</param>
    /// <param name="numeroAsiento">Solo las entradas de este asiento.</param>
    /// <response code="200">Lista de entradas (vacía si ninguna coincide).</response>
    /// <response code="401">Falta el header X-Api-Key o la clave no es válida.</response>
    [HttpGet("entradas-contables")]
    [ProducesResponseType(typeof(List<EntradaPublicaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorPublicoDto), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListarEntradas(int? sistemaAuxiliarId, int? cuentaId, DateOnly? desde, DateOnly? hasta,
                                                    int? numeroAsiento)
    {
        var consulta = _baseDatos.EntradasContables.AsQueryable();

        if (numeroAsiento != null)
            consulta = consulta.Where(entrada => entrada.NumeroAsiento == numeroAsiento);

        if (sistemaAuxiliarId != null)
            consulta = consulta.Where(entrada => entrada.SistemaAuxiliarId == sistemaAuxiliarId);
        if (cuentaId != null)
            consulta = consulta.Where(entrada => entrada.CuentaContableId == cuentaId);
        if (desde != null)
            consulta = consulta.Where(entrada => entrada.FechaAsiento >= desde);
        if (hasta != null)
            consulta = consulta.Where(entrada => entrada.FechaAsiento <= hasta);

        var entradas = await consulta
            .Include(entrada => entrada.CuentaContable)
            .Include(entrada => entrada.SistemaAuxiliar)
            .OrderByDescending(entrada => entrada.FechaAsiento)
            .ThenByDescending(entrada => entrada.NumeroAsiento)
            .ThenBy(entrada => entrada.Id)
            .ToListAsync();

        return Ok(entradas.Select(AEntradaPublica));
    }

    /// <summary>
    /// Consultar una entrada contable por su Id.
    /// </summary>
    /// <param name="id">Id de la entrada (aparece en la respuesta al registrar el asiento).</param>
    /// <response code="200">La entrada encontrada.</response>
    /// <response code="404">No existe una entrada con ese Id.</response>
    /// <response code="401">Falta el header X-Api-Key o la clave no es válida.</response>
    [HttpGet("entradas-contables/{id:int}")]
    [ProducesResponseType(typeof(EntradaPublicaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorPublicoDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorPublicoDto), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ObtenerEntrada(int id)
    {
        var entrada = await _baseDatos.EntradasContables
            .Include(entradaContable => entradaContable.CuentaContable)
            .Include(entradaContable => entradaContable.SistemaAuxiliar)
            .FirstOrDefaultAsync(entradaContable => entradaContable.Id == id);

        if (entrada == null)
            return Error(404, "Entrada contable no encontrada.");

        return Ok(AEntradaPublica(entrada));
    }

    /// <summary>
    /// Consultar las cuentas contables donde se pueden registrar movimientos.
    /// </summary>
    /// <remarks>
    /// Solo incluye cuentas activas que permiten transacciones. Use su `id` en `cuentaContableId`.
    /// `origen` indica qué movimiento aumenta el balance de la cuenta: en una cuenta de origen `DB` (Activos, Gastos)
    /// un débito suma y un crédito resta; en una de origen `CR` (Pasivos, Capital, Ingresos) es al revés.
    /// </remarks>
    /// <response code="200">Lista de cuentas con su tipo, origen y balance actual.</response>
    /// <response code="401">Falta el header X-Api-Key o la clave no es válida.</response>
    [HttpGet("cuentas-contables")]
    [ProducesResponseType(typeof(List<CuentaPublicaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorPublicoDto), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListarCuentas()
    {
        var cuentas = await _baseDatos.CuentasContables
            .Where(cuenta => cuenta.Estado && cuenta.PermiteTransacciones)
            .OrderBy(cuenta => cuenta.Id)
            .Select(cuenta => new CuentaPublicaDto
            {
                Id = cuenta.Id,
                Descripcion = cuenta.Descripcion,
                TipoCuenta = cuenta.TipoCuenta!.Descripcion,
                Origen = cuenta.TipoCuenta.Origen,
                Balance = cuenta.Balance
            })
            .ToListAsync();

        return Ok(cuentas);
    }

    /// <summary>
    /// Consultar los sistemas auxiliares que pueden enviar asientos.
    /// </summary>
    /// <remarks>
    /// Solo incluye los sistemas activos. Use su `id` en el campo `sistemaAuxiliarId` del asiento
    /// (ej: 2 = Nómina, 3 = Facturación).
    /// </remarks>
    /// <response code="200">Lista de sistemas auxiliares.</response>
    /// <response code="401">Falta el header X-Api-Key o la clave no es válida.</response>
    [HttpGet("sistemas-auxiliares")]
    [ProducesResponseType(typeof(List<SistemaPublicoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorPublicoDto), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListarSistemas()
    {
        var sistemas = await _baseDatos.SistemasAuxiliares
            .Where(sistema => sistema.Estado)
            .OrderBy(sistema => sistema.Id)
            .Select(sistema => new SistemaPublicoDto { Id = sistema.Id, Nombre = sistema.Nombre })
            .ToListAsync();

        return Ok(sistemas);
    }

    private static EntradaPublicaDto AEntradaPublica(EntradaContable entrada) => new()
    {
        Id = entrada.Id,
        NumeroAsiento = entrada.NumeroAsiento,
        Descripcion = entrada.Descripcion,
        SistemaAuxiliarId = entrada.SistemaAuxiliarId,
        SistemaAuxiliarNombre = entrada.SistemaAuxiliar?.Nombre ?? string.Empty,
        CuentaContableId = entrada.CuentaContableId,
        CuentaContableDescripcion = entrada.CuentaContable?.Descripcion ?? string.Empty,
        TipoMovimiento = entrada.TipoMovimiento,
        FechaAsiento = entrada.FechaAsiento,
        Monto = entrada.Monto,
        Estado = entrada.Estado
    };

    /// <summary>
    /// Convierte los errores de ModelState en mensajes en español.
    /// Las claves que empiezan con "$" vienen del lector de JSON (sintaxis o tipo de dato incorrecto).
    /// </summary>
    private List<string> ErroresDelModelo()
    {
        var errores = new List<string>();

        foreach (var (campo, estado) in ModelState)
        {
            foreach (var error in estado.Errors)
            {
                string mensaje = error.ErrorMessage;

                if (campo.StartsWith('$'))
                {
                    mensaje = mensaje.Contains("could not be mapped")
                        ? "propiedad no reconocida (revise el nombre del campo)."
                        : "JSON mal formado o tipo de dato incorrecto (revise comillas, comas y que el texto vaya en UTF-8).";
                }
                else if (string.IsNullOrEmpty(mensaje))
                {
                    mensaje = "valor no válido.";
                }

                errores.Add(string.IsNullOrEmpty(campo) ? mensaje : $"{campo}: {mensaje}");
            }
        }

        if (errores.Count == 0)
            errores.Add("El cuerpo de la petición está vacío.");

        return errores;
    }

    private ObjectResult Error(int codigo, string mensaje, List<string>? errores = null) =>
        StatusCode(codigo, new ErrorPublicoDto { Mensaje = mensaje, Errores = errores ?? new() });
}
