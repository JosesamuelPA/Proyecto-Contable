# Sistema de Contabilidad – ISO 810

Primera entrega: módulos de **Gestión** del sistema de contabilidad.

| Capa          | Tecnología                         | Tipo        |
|---------------|------------------------------------|-------------|
| Backend (API) | ASP.NET Core Web API (.NET 10)     | Propietaria |
| Frontend      | Python + Flask + Bootstrap 5 (CDN) | Open source |
| Base de datos | SQLite (con Entity Framework Core) | Open source |

## Categorías del sistema

La interfaz tiene una barra de navegación con 4 categorías:

1. **Catálogo de Cuentas**: muestra el total de balances por tipo de cuenta y las cuentas en forma de árbol.
   Las cuentas mayores muestran la suma de sus subcuentas.
2. **Parámetros**: tipos de cuenta y tipos de moneda en una sola página. La tasa de cambio se puede actualizar
   directamente en la tabla.
3. **Sistemas Auxiliares**: lista de sistemas con la cantidad de entradas que generó cada uno y el monto movido.
4. **Entradas**: registrar movimientos de débito y crédito sobre las cuentas, con consulta por cuenta,
   sistema, tipo de movimiento y rango de fechas.

Cada módulo tiene su CRUD completo (listar, crear, editar y eliminar).

### Cómo las entradas afectan el balance

Al registrar, editar o eliminar una entrada, la API actualiza el balance de la cuenta:

- Si el movimiento coincide con el **origen** del tipo de cuenta (ej: DB en un Activo), el balance **aumenta**.
- Si es el contrario (ej: CR en un Activo), el balance **disminuye**.
- Las entradas inactivas (anuladas) no afectan el balance.

Solo las cuentas marcadas con "Permite transacciones" pueden recibir entradas.

## Estructura

```
Contabilidad.Api/                  Backend ASP.NET Core
├── Models/                        Una clase por tabla
│   ├── TipoCuenta.cs
│   ├── SistemaAuxiliar.cs
│   ├── TipoMoneda.cs
│   ├── CuentaContable.cs
│   └── EntradaContable.cs
├── Data/ContabilidadDbContext.cs  Conexión a SQLite, relaciones y datos iniciales
├── Controllers/                   Endpoints de guardado y carga de datos (uno por tabla)
├── Program.cs                     Configuración de la API
└── appsettings.json               Cadena de conexión (contabilidad.db)

Contabilidad.Web/                  Frontend Flask
├── app.py                         Punto de entrada y página de inicio
├── api_cliente.py                 Funciones que llaman a la API
├── modulos/                       Rutas de cada módulo de gestión
├── templates/                     Vistas HTML (Bootstrap)
└── static/                        CSS y JS pequeños
```

## Tablas y relaciones

- **TiposCuenta**: Id, Descripcion, Origen (DB/CR), Estado
- **SistemasAuxiliares**: Id, Nombre, Estado
- **TiposMoneda**: Id, Descripcion, UltimaTasaCambiaria, Estado
- **CuentasContables**: Id, Descripcion, TipoCuentaId → TiposCuenta, PermiteTransacciones, Nivel (1–3),
  CuentaMayorId → CuentasContables (opcional), Balance, Estado
- **EntradasContables**: Id, Descripcion, SistemaAuxiliarId → SistemasAuxiliares, CuentaContableId → CuentasContables,
  TipoMovimiento (DB/CR), FechaAsiento, Monto, Estado

No se puede eliminar un tipo de cuenta en uso, una cuenta que sea cuenta mayor de otra, ni una cuenta o
sistema auxiliar que tenga entradas registradas.

La base de datos `contabilidad.db` se crea sola la primera vez que se ejecuta la API, con datos de ejemplo.
Para empezar desde cero, detenga la API y borre ese archivo.

## Cómo ejecutar

Se necesitan dos terminales.

**1. API (puerto 5090)**

```powershell
cd Contabilidad.Api
dotnet run
```

La documentación para probar la API queda en http://localhost:5090/swagger

**2. Frontend (puerto 5000)**

```powershell
cd Contabilidad.Web
pip install -r requirements.txt
python app.py
```

Abrir http://localhost:5000

Si la API está en otra dirección, defina la variable de entorno `URL_API` (por defecto `http://localhost:5090/api`).

## Endpoints de la API

| Recurso              | Ruta base                  |
|----------------------|----------------------------|
| Tipos de cuenta      | `/api/tipos-cuenta`        |
| Sistemas auxiliares  | `/api/sistemas-auxiliares` |
| Tipos de moneda      | `/api/tipos-moneda`        |
| Cuentas contables    | `/api/cuentas-contables`   |
| Entradas contables   | `/api/entradas-contables`  |

Cada recurso tiene: `GET /`, `GET /{id}`, `POST /`, `PUT /{id}`, `DELETE /{id}`.

`GET /api/entradas-contables` acepta filtros opcionales: `cuentaId`, `sistemaAuxiliarId`, `tipoMovimiento`, `desde`, `hasta`.

> **Nota:** si ya tenía una base de datos `contabilidad.db` de la versión anterior, bórrela con la API detenida
> para que se cree de nuevo con la tabla de entradas.
