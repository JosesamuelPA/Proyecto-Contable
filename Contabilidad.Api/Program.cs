using Contabilidad.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Conexión a la base de datos SQLite (el archivo se define en appsettings.json).
builder.Services.AddDbContext<ContabilidadDbContext>(opciones =>
    opciones.UseSqlite(builder.Configuration.GetConnectionString("Contabilidad")));

builder.Services.AddControllers();

// Swagger: página para probar la API desde el navegador en /swagger.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Crea la base de datos y sus tablas (con los datos iniciales) si todavía no existe.
using (var alcance = app.Services.CreateScope())
{
    var baseDatos = alcance.ServiceProvider.GetRequiredService<ContabilidadDbContext>();
    baseDatos.Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();
