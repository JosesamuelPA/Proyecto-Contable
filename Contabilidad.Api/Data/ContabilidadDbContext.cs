using Contabilidad.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Contabilidad.Api.Data;

/// <summary>
/// Conexión con la base de datos SQLite. Cada DbSet representa una tabla.
/// </summary>
public class ContabilidadDbContext : DbContext
{
    public ContabilidadDbContext(DbContextOptions<ContabilidadDbContext> options) : base(options) { }

    public DbSet<TipoCuenta> TiposCuenta => Set<TipoCuenta>();
    public DbSet<SistemaAuxiliar> SistemasAuxiliares => Set<SistemaAuxiliar>();
    public DbSet<TipoMoneda> TiposMoneda => Set<TipoMoneda>();
    public DbSet<CuentaContable> CuentasContables => Set<CuentaContable>();
    public DbSet<EntradaContable> EntradasContables => Set<EntradaContable>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Una cuenta contable pertenece a un tipo de cuenta.
        // "Restrict" impide borrar un tipo de cuenta que esté en uso.
        modelBuilder.Entity<CuentaContable>()
            .HasOne(cuenta => cuenta.TipoCuenta)
            .WithMany()
            .HasForeignKey(cuenta => cuenta.TipoCuentaId)
            .OnDelete(DeleteBehavior.Restrict);

        // Una cuenta contable puede tener una cuenta mayor (cuenta padre).
        modelBuilder.Entity<CuentaContable>()
            .HasOne(cuenta => cuenta.CuentaMayor)
            .WithMany()
            .HasForeignKey(cuenta => cuenta.CuentaMayorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Una entrada contable afecta una cuenta y proviene de un sistema auxiliar.
        modelBuilder.Entity<EntradaContable>()
            .HasOne(entrada => entrada.CuentaContable)
            .WithMany()
            .HasForeignKey(entrada => entrada.CuentaContableId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<EntradaContable>()
            .HasOne(entrada => entrada.SistemaAuxiliar)
            .WithMany()
            .HasForeignKey(entrada => entrada.SistemaAuxiliarId)
            .OnDelete(DeleteBehavior.Restrict);

        // Las entradas se buscan por número de asiento al consultar, editar o eliminar un asiento.
        modelBuilder.Entity<EntradaContable>()
            .HasIndex(entrada => entrada.NumeroAsiento);

        // No puede haber dos usuarios con el mismo nombre de usuario.
        modelBuilder.Entity<Usuario>()
            .HasIndex(usuario => usuario.NombreUsuario)
            .IsUnique();

        CargarDatosIniciales(modelBuilder);
    }

    /// <summary>
    /// Datos de ejemplo para que el sistema no inicie vacío.
    /// </summary>
    private static void CargarDatosIniciales(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TipoCuenta>().HasData(
            new TipoCuenta { Id = 1, Descripcion = "Activo", Origen = "DB", Estado = true },
            new TipoCuenta { Id = 2, Descripcion = "Pasivo", Origen = "CR", Estado = true },
            new TipoCuenta { Id = 3, Descripcion = "Capital", Origen = "CR", Estado = true },
            new TipoCuenta { Id = 4, Descripcion = "Ingresos", Origen = "CR", Estado = true },
            new TipoCuenta { Id = 5, Descripcion = "Gastos", Origen = "DB", Estado = true }
        );

        modelBuilder.Entity<SistemaAuxiliar>().HasData(
            new SistemaAuxiliar { Id = 1, Nombre = "Contabilidad", Estado = true },
            new SistemaAuxiliar { Id = 2, Nombre = "Nómina", Estado = true },
            new SistemaAuxiliar { Id = 3, Nombre = "Facturación", Estado = true },
            new SistemaAuxiliar { Id = 4, Nombre = "Inventario", Estado = true },
            new SistemaAuxiliar { Id = 5, Nombre = "Cuentas por Cobrar", Estado = true },
            new SistemaAuxiliar { Id = 6, Nombre = "Cuentas por Pagar", Estado = true },
            new SistemaAuxiliar { Id = 7, Nombre = "Compras", Estado = true },
            new SistemaAuxiliar { Id = 8, Nombre = "Activos Fijos", Estado = true },
            new SistemaAuxiliar { Id = 9, Nombre = "Cheques", Estado = true }
        );

        modelBuilder.Entity<TipoMoneda>().HasData(
            new TipoMoneda { Id = 1, Descripcion = "Peso Dominicano", UltimaTasaCambiaria = 1m, Estado = true },
            new TipoMoneda { Id = 2, Descripcion = "Dólar Estadounidense", UltimaTasaCambiaria = 63.50m, Estado = true },
            new TipoMoneda { Id = 3, Descripcion = "Euro", UltimaTasaCambiaria = 73.20m, Estado = true }
        );

        // Los balances iniciales ya reflejan las entradas de ejemplo de más abajo.
        modelBuilder.Entity<CuentaContable>().HasData(
            new CuentaContable { Id = 1, Descripcion = "Activos", TipoCuentaId = 1, PermiteTransacciones = false, Nivel = 1, Balance = 0, Estado = true },
            new CuentaContable { Id = 2, Descripcion = "Efectivo en Caja y Banco", TipoCuentaId = 1, PermiteTransacciones = false, Nivel = 2, CuentaMayorId = 1, Balance = 0, Estado = true },
            new CuentaContable { Id = 3, Descripcion = "Caja Chica", TipoCuentaId = 1, PermiteTransacciones = true, Nivel = 3, CuentaMayorId = 2, Balance = 10000m, Estado = true },
            new CuentaContable { Id = 4, Descripcion = "Banco Popular", TipoCuentaId = 1, PermiteTransacciones = true, Nivel = 3, CuentaMayorId = 2, Balance = 455000m, Estado = true },
            new CuentaContable { Id = 5, Descripcion = "Pasivos", TipoCuentaId = 2, PermiteTransacciones = false, Nivel = 1, Balance = 0, Estado = true },
            new CuentaContable { Id = 6, Descripcion = "Cuentas por Pagar", TipoCuentaId = 2, PermiteTransacciones = true, Nivel = 2, CuentaMayorId = 5, Balance = 0, Estado = true },
            new CuentaContable { Id = 7, Descripcion = "Capital", TipoCuentaId = 3, PermiteTransacciones = false, Nivel = 1, Balance = 0, Estado = true },
            new CuentaContable { Id = 8, Descripcion = "Capital Social", TipoCuentaId = 3, PermiteTransacciones = true, Nivel = 2, CuentaMayorId = 7, Balance = 500000m, Estado = true },
            new CuentaContable { Id = 9, Descripcion = "Ingresos", TipoCuentaId = 4, PermiteTransacciones = false, Nivel = 1, Balance = 0, Estado = true },
            new CuentaContable { Id = 10, Descripcion = "Ventas", TipoCuentaId = 4, PermiteTransacciones = true, Nivel = 2, CuentaMayorId = 9, Balance = 85000m, Estado = true },
            new CuentaContable { Id = 11, Descripcion = "Gastos", TipoCuentaId = 5, PermiteTransacciones = false, Nivel = 1, Balance = 0, Estado = true },
            new CuentaContable { Id = 12, Descripcion = "Sueldos y Salarios", TipoCuentaId = 5, PermiteTransacciones = true, Nivel = 2, CuentaMayorId = 11, Balance = 120000m, Estado = true }
        );

        modelBuilder.Entity<EntradaContable>().HasData(
            new EntradaContable { Id = 1, NumeroAsiento = 1, Descripcion = "Aporte inicial de capital", SistemaAuxiliarId = 1, CuentaContableId = 4, TipoMovimiento = "DB", FechaAsiento = new DateOnly(2026, 10, 1), Monto = 500000m, Estado = true },
            new EntradaContable { Id = 2, NumeroAsiento = 1, Descripcion = "Aporte inicial de capital", SistemaAuxiliarId = 1, CuentaContableId = 8, TipoMovimiento = "CR", FechaAsiento = new DateOnly(2026, 10, 1), Monto = 500000m, Estado = true },
            new EntradaContable { Id = 3, NumeroAsiento = 2, Descripcion = "Venta de contado", SistemaAuxiliarId = 3, CuentaContableId = 4, TipoMovimiento = "DB", FechaAsiento = new DateOnly(2026, 10, 15), Monto = 85000m, Estado = true },
            new EntradaContable { Id = 4, NumeroAsiento = 2, Descripcion = "Venta de contado", SistemaAuxiliarId = 3, CuentaContableId = 10, TipoMovimiento = "CR", FechaAsiento = new DateOnly(2026, 10, 15), Monto = 85000m, Estado = true },
            new EntradaContable { Id = 5, NumeroAsiento = 3, Descripcion = "Pago de nómina octubre", SistemaAuxiliarId = 2, CuentaContableId = 12, TipoMovimiento = "DB", FechaAsiento = new DateOnly(2026, 10, 30), Monto = 120000m, Estado = true },
            new EntradaContable { Id = 6, NumeroAsiento = 3, Descripcion = "Pago de nómina octubre", SistemaAuxiliarId = 2, CuentaContableId = 4, TipoMovimiento = "CR", FechaAsiento = new DateOnly(2026, 10, 30), Monto = 120000m, Estado = true },
            new EntradaContable { Id = 7, NumeroAsiento = 4, Descripcion = "Reposición de caja chica", SistemaAuxiliarId = 1, CuentaContableId = 3, TipoMovimiento = "DB", FechaAsiento = new DateOnly(2026, 11, 2), Monto = 10000m, Estado = true },
            new EntradaContable { Id = 8, NumeroAsiento = 4, Descripcion = "Reposición de caja chica", SistemaAuxiliarId = 1, CuentaContableId = 4, TipoMovimiento = "CR", FechaAsiento = new DateOnly(2026, 11, 2), Monto = 10000m, Estado = true }
        );
    }
}
