using Contabilidad.Api.Data;
using Contabilidad.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Contabilidad.Api.Services;

/// <summary>
/// Regla común para mover el balance de una cuenta cuando se registra, cambia o elimina una entrada.
/// La usan el CRUD interno de entradas y el WS público de los sistemas auxiliares.
/// </summary>
public static class BalanceCuentas
{
    /// <summary>
    /// Suma (signo = 1) o resta (signo = -1) el monto de la entrada al balance de su cuenta.
    /// Si el movimiento coincide con el origen del tipo de cuenta (ej: DB en un Activo) el balance aumenta;
    /// si es contrario (ej: CR en un Activo) el balance disminuye. Las entradas inactivas no afectan el balance.
    /// </summary>
    public static async Task AplicarAsync(ContabilidadDbContext baseDatos, EntradaContable entrada, int signo)
    {
        if (!entrada.Estado)
            return;

        var cuenta = await baseDatos.CuentasContables
            .Include(cuentaContable => cuentaContable.TipoCuenta)
            .FirstAsync(cuentaContable => cuentaContable.Id == entrada.CuentaContableId);

        bool aumentaBalance = entrada.TipoMovimiento == cuenta.TipoCuenta!.Origen;
        decimal efecto = aumentaBalance ? entrada.Monto : -entrada.Monto;

        cuenta.Balance += efecto * signo;
    }
}
