using Contabilidad.Api.Models;
using Contabilidad.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Contabilidad.Api.Data;

/// <summary>
/// Crea la tabla de usuarios (si la base de datos es de una versión anterior) y los usuarios de prueba.
/// </summary>
public static class UsuariosIniciales
{
    public static void Crear(ContabilidadDbContext baseDatos)
    {
        // EnsureCreated no agrega tablas a una base de datos que ya existe, por eso se crea aquí si falta.
        baseDatos.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS "Usuarios" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Usuarios" PRIMARY KEY AUTOINCREMENT,
                "NombreUsuario" TEXT NOT NULL,
                "NombreCompleto" TEXT NOT NULL,
                "ClaveHash" TEXT NOT NULL,
                "Rol" TEXT NOT NULL,
                "Estado" INTEGER NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_Usuarios_NombreUsuario" ON "Usuarios" ("NombreUsuario");
            """);

        if (baseDatos.Usuarios.Any())
            return;

        // Usuarios de prueba (uno por rol). Solo se guarda el hash de la contraseña.
        baseDatos.Usuarios.AddRange(
            new Usuario { NombreUsuario = "contador", NombreCompleto = "Usuario Contador", Rol = Roles.Contador, ClaveHash = Contrasenas.Hashear("Contador123") },
            new Usuario { NombreUsuario = "operador", NombreCompleto = "Usuario Operador", Rol = Roles.Operador, ClaveHash = Contrasenas.Hashear("Operador123") }
        );
        baseDatos.SaveChanges();
    }
}
