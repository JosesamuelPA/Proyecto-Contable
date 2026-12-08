using Contabilidad.Api.Data;
using Contabilidad.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Contabilidad.Api.Services;

/// <summary>Un movimiento de un asiento: cuenta, DB o CR, y monto. La descripción es opcional.</summary>
public record LineaAsiento(int CuentaContableId, string TipoMovimiento, decimal Monto, string? Descripcion = null);

/// <summary>
/// Reglas de los asientos contables (partida doble), comunes al registro de entradas de la web
/// y al WS público de los sistemas auxiliares.
///
/// Un asiento es un grupo de entradas con el mismo NumeroAsiento. Para guardarlo:
/// - el sistema auxiliar debe existir y estar activo;
/// - cada cuenta debe existir, estar activa y permitir transacciones;
/// - debe tener al menos un débito y un crédito, y la suma de los débitos debe ser igual a la de los créditos.
/// Todo se guarda en una transacción: se guardan todas las entradas o ninguna.
/// </summary>
public class ServicioAsientos
{
    private readonly ContabilidadDbContext _baseDatos;

    public ServicioAsientos(ContabilidadDbContext baseDatos)
    {
        _baseDatos = baseDatos;
    }

    /// <summary>
    /// Devuelve la lista de errores del asiento (vacía si es válido).
    /// prefijoLinea arma el nombre de cada línea en los mensajes, ej: i => $"Movimientos[{i}]."
    /// </summary>
    public async Task<List<string>> ValidarAsync(int sistemaAuxiliarId, IReadOnlyList<LineaAsiento> lineas,
                                                 Func<int, string> prefijoLinea)
    {
        var errores = new List<string>();

        var sistema = await _baseDatos.SistemasAuxiliares.FindAsync(sistemaAuxiliarId);
        if (sistema == null)
            errores.Add($"SistemaAuxiliarId: el sistema auxiliar {sistemaAuxiliarId} no existe.");
        else if (!sistema.Estado)
            errores.Add($"SistemaAuxiliarId: el sistema auxiliar \"{sistema.Nombre}\" está inactivo.");

        if (lineas.Count < 2)
            errores.Add("El asiento debe tener al menos 2 movimientos (un débito y un crédito).");

        var idsCuentas = lineas.Select(linea => linea.CuentaContableId).Distinct().ToList();
        var cuentas = await _baseDatos.CuentasContables
            .Where(cuenta => idsCuentas.Contains(cuenta.Id))
            .ToDictionaryAsync(cuenta => cuenta.Id);

        for (int i = 0; i < lineas.Count; i++)
        {
            var linea = lineas[i];
            string prefijo = prefijoLinea(i);

            if (linea.TipoMovimiento is not ("DB" or "CR"))
                errores.Add($"{prefijo}TipoMovimiento: el tipo de movimiento debe ser DB o CR.");
            if (linea.Monto <= 0)
                errores.Add($"{prefijo}Monto: el monto debe ser mayor que cero.");
            else if (decimal.Round(linea.Monto, 2) != linea.Monto)
                errores.Add($"{prefijo}Monto: el monto no puede tener más de 2 decimales.");

            if (!cuentas.TryGetValue(linea.CuentaContableId, out var cuenta))
                errores.Add($"{prefijo}CuentaContableId: la cuenta {linea.CuentaContableId} no existe.");
            else if (!cuenta.Estado)
                errores.Add($"{prefijo}CuentaContableId: la cuenta \"{cuenta.Descripcion}\" está inactiva.");
            else if (!cuenta.PermiteTransacciones)
                errores.Add($"{prefijo}CuentaContableId: la cuenta \"{cuenta.Descripcion}\" no permite transacciones.");
        }

        decimal debitos = lineas.Where(linea => linea.TipoMovimiento == "DB").Sum(linea => linea.Monto);
        decimal creditos = lineas.Where(linea => linea.TipoMovimiento == "CR").Sum(linea => linea.Monto);

        if (lineas.Count < 2)
            return errores;

        if (debitos == 0 || creditos == 0)
            errores.Add("El asiento debe tener al menos un débito (DB) y un crédito (CR).");
        else if (debitos != creditos)
            errores.Add($"El asiento no está cuadrado: débitos = {debitos:0.00}, créditos = {creditos:0.00}. Deben ser iguales.");

        return errores;
    }

    /// <summary>
    /// Guarda un asiento nuevo (ya validado) con el siguiente número de asiento y mueve los balances.
    /// </summary>
    public async Task<List<EntradaContable>> CrearAsync(int sistemaAuxiliarId, string descripcion, DateOnly fecha,
                                                        bool estado, IReadOnlyList<LineaAsiento> lineas)
    {
        // La transacción de SQLite bloquea la escritura desde el inicio, así dos asientos simultáneos
        // no pueden tomar el mismo número.
        await using var transaccion = await _baseDatos.Database.BeginTransactionAsync();

        int numero = (await _baseDatos.EntradasContables.MaxAsync(entrada => (int?)entrada.NumeroAsiento) ?? 0) + 1;
        var entradas = await AgregarEntradasAsync(numero, sistemaAuxiliarId, descripcion, fecha, estado, lineas);

        await _baseDatos.SaveChangesAsync();
        await transaccion.CommitAsync();
        return entradas;
    }

    /// <summary>
    /// Reemplaza todas las entradas de un asiento existente (ya validado): revierte su efecto en los balances,
    /// las borra y guarda las nuevas con el mismo número. Devuelve null si el asiento no existe.
    /// </summary>
    public async Task<List<EntradaContable>?> ReemplazarAsync(int numeroAsiento, int sistemaAuxiliarId, string descripcion,
                                                              DateOnly fecha, bool estado, IReadOnlyList<LineaAsiento> lineas)
    {
        await using var transaccion = await _baseDatos.Database.BeginTransactionAsync();

        if (!await QuitarEntradasAsync(numeroAsiento))
            return null;

        var entradas = await AgregarEntradasAsync(numeroAsiento, sistemaAuxiliarId, descripcion, fecha, estado, lineas);

        await _baseDatos.SaveChangesAsync();
        await transaccion.CommitAsync();
        return entradas;
    }

    /// <summary>Elimina todas las entradas del asiento y revierte su efecto. Devuelve false si no existe.</summary>
    public async Task<bool> EliminarAsync(int numeroAsiento)
    {
        if (!await QuitarEntradasAsync(numeroAsiento))
            return false;

        await _baseDatos.SaveChangesAsync();
        return true;
    }

    private async Task<bool> QuitarEntradasAsync(int numeroAsiento)
    {
        var anteriores = await _baseDatos.EntradasContables
            .Where(entrada => entrada.NumeroAsiento == numeroAsiento)
            .ToListAsync();

        if (anteriores.Count == 0)
            return false;

        foreach (var entrada in anteriores)
        {
            await BalanceCuentas.AplicarAsync(_baseDatos, entrada, -1);
            _baseDatos.EntradasContables.Remove(entrada);
        }

        return true;
    }

    private async Task<List<EntradaContable>> AgregarEntradasAsync(int numero, int sistemaAuxiliarId, string descripcion,
                                                                   DateOnly fecha, bool estado, IReadOnlyList<LineaAsiento> lineas)
    {
        var entradas = new List<EntradaContable>();

        foreach (var linea in lineas)
        {
            var entrada = new EntradaContable
            {
                NumeroAsiento = numero,
                Descripcion = string.IsNullOrWhiteSpace(linea.Descripcion) ? descripcion.Trim() : linea.Descripcion.Trim(),
                SistemaAuxiliarId = sistemaAuxiliarId,
                CuentaContableId = linea.CuentaContableId,
                TipoMovimiento = linea.TipoMovimiento,
                FechaAsiento = fecha,
                Monto = linea.Monto,
                Estado = estado
            };
            entradas.Add(entrada);
            _baseDatos.EntradasContables.Add(entrada);
            await BalanceCuentas.AplicarAsync(_baseDatos, entrada, 1);
        }

        // Carga la cuenta y el sistema para que la respuesta pueda mostrar sus nombres.
        foreach (var entrada in entradas)
        {
            entrada.CuentaContable ??= await _baseDatos.CuentasContables.FindAsync(entrada.CuentaContableId);
            entrada.SistemaAuxiliar ??= await _baseDatos.SistemasAuxiliares.FindAsync(entrada.SistemaAuxiliarId);
        }

        return entradas;
    }
}
