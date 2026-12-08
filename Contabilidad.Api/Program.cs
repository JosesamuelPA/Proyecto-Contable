using System.Reflection;
using Contabilidad.Api.Data;
using Contabilidad.Api.Seguridad;
using Contabilidad.Api.Services;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Conexión a la base de datos SQLite (el archivo se define en appsettings.json).
builder.Services.AddDbContext<ContabilidadDbContext>(opciones =>
    opciones.UseSqlite(builder.Configuration.GetConnectionString("Contabilidad")));

builder.Services.AddControllers();

// Inicio de sesión con token "Bearer" (incluido en ASP.NET Core, sin paquetes extra).
// Los permisos por rol se marcan en los controladores con [Authorize(Roles = Roles.Contador)].
builder.Services.AddAuthentication(BearerTokenDefaults.AuthenticationScheme)
    .AddBearerToken(opciones => opciones.BearerTokenExpiration = TimeSpan.FromHours(8));
builder.Services.AddAuthorization();

// Cliente del WS público de tasa de cambio. El tiempo límite evita que la API tarde en arrancar si el WS no responde.
// Reglas de los asientos (partida doble), usadas por la web y por el WS público.
builder.Services.AddScoped<ServicioAsientos>();

builder.Services.AddHttpClient<ServicioTasaCambio>(cliente => cliente.Timeout = TimeSpan.FromSeconds(10));

// Swagger: página para probar el WS público desde el navegador en /swagger.
// Solo muestra las rutas de /api/v1/public; las internas (las usa la web) siguen funcionando pero no se listan.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(opciones =>
{
    opciones.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "WS público de Contabilidad",
        Version = "v1",
        Description = """
            Servicio para que los sistemas auxiliares (Nómina, Facturación, Inventario, etc.) registren asientos
            en el sistema de Contabilidad.

            **Autenticación:** todas las rutas requieren el header `X-Api-Key` con la clave del servicio.
            Pulse **Authorize** y escriba la clave para probarlas aquí.

            **Partida doble:** cada asiento se envía completo a `POST /api/v1/public/entradas-contables/lote`,
            con al menos un débito y un crédito, y la suma de los débitos debe ser igual a la de los créditos.

            **Pasos:** 1) consulte los sistemas auxiliares y las cuentas; 2) envíe el asiento; 3) consulte sus
            entradas con el `numeroAsiento` que devuelve la respuesta.

            **Errores:** todos tienen el formato `{ "mensaje": "...", "errores": ["..."] }`.
            """
    });
    opciones.DocInclusionPredicate((_, ruta) =>
        ruta.RelativePath?.StartsWith("api/v1/public", StringComparison.OrdinalIgnoreCase) == true);

    // Los comentarios /// de los controladores aparecen como documentación en Swagger.
    var archivoXml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    opciones.IncludeXmlComments(archivoXml);

    // Botón "Authorize" de Swagger para probar el WS público con el header X-Api-Key.
    opciones.AddSecurityDefinition(ClaveApiSwaggerFilter.NombreEsquema, new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = ClaveApiAttribute.NombreHeader,
        Description = "Clave única del WS público (/api/v1/public)."
    });
    opciones.OperationFilter<ClaveApiSwaggerFilter>();
});

var app = builder.Build();

// Crea la base de datos y sus tablas (con los datos iniciales) si todavía no existe.
using (var alcance = app.Services.CreateScope())
{
    var baseDatos = alcance.ServiceProvider.GetRequiredService<ContabilidadDbContext>();
    baseDatos.Database.EnsureCreated();

    // Modo de diario clásico (sin archivos -wal/-shm): funciona mejor en el disco compartido /home de Azure App Service.
    baseDatos.Database.ExecuteSqlRaw("PRAGMA journal_mode=DELETE;");

    // EnsureCreated no modifica una base de datos que ya existe: si es de una versión anterior,
    // se le agrega aquí la columna de la fecha de actualización de la tasa, sin borrar los datos.
    var columnas = baseDatos.Database.SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('TiposMoneda')").ToList();
    if (!columnas.Contains("FechaActualizacionTasa"))
        baseDatos.Database.ExecuteSqlRaw("ALTER TABLE TiposMoneda ADD COLUMN FechaActualizacionTasa TEXT NULL");

    // Número de asiento (partida doble). En una base anterior se agrega la columna y se agrupan las entradas
    // que ya existían por fecha, sistema auxiliar y descripción (así quedan las parejas de los datos iniciales).
    var columnasEntradas = baseDatos.Database.SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('EntradasContables')").ToList();
    if (!columnasEntradas.Contains("NumeroAsiento"))
    {
        baseDatos.Database.ExecuteSqlRaw("ALTER TABLE EntradasContables ADD COLUMN NumeroAsiento INTEGER NOT NULL DEFAULT 0");
        baseDatos.Database.ExecuteSqlRaw("""
            WITH Grupos AS (
                SELECT FechaAsiento, SistemaAuxiliarId, Descripcion, ROW_NUMBER() OVER (ORDER BY MIN(Id)) AS Numero
                FROM EntradasContables
                GROUP BY FechaAsiento, SistemaAuxiliarId, Descripcion)
            UPDATE EntradasContables
            SET NumeroAsiento = (SELECT Numero FROM Grupos
                                 WHERE Grupos.FechaAsiento = EntradasContables.FechaAsiento
                                   AND Grupos.SistemaAuxiliarId = EntradasContables.SistemaAuxiliarId
                                   AND Grupos.Descripcion = EntradasContables.Descripcion)
            """);
        baseDatos.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_EntradasContables_NumeroAsiento ON EntradasContables (NumeroAsiento)");
    }

    // Tabla de usuarios y usuarios de prueba (Contador y Operador), sin borrar los datos existentes.
    UsuariosIniciales.Crear(baseDatos);
}

// Al arrancar, trae las tasas del WS y las guarda en TiposMoneda. Si el WS falla, la API arranca igual.
using (var alcance = app.Services.CreateScope())
{
    try
    {
        var servicioTasas = alcance.ServiceProvider.GetRequiredService<ServicioTasaCambio>();
        await servicioTasas.ActualizarTasasAsync();
    }
    catch (Exception error)
    {
        app.Logger.LogError(error, "No se pudieron actualizar las tasas de cambio al iniciar la API.");
    }
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
