# WS público de Contabilidad – Registro de asientos desde los sistemas auxiliares

Este servicio permite que los sistemas auxiliares (Nómina, Facturación, Inventario, Cuentas por Cobrar,
Cuentas por Pagar, Compras, Activos Fijos, Cheques) envíen sus asientos al sistema de Contabilidad.

La contabilidad usa **partida doble**: cada envío es un **asiento completo** con varios movimientos
(débitos y créditos, cada uno sobre su cuenta) y **la suma de los débitos debe ser igual a la suma de los créditos**.
Cada movimiento se guarda como una entrada contable, todas con el mismo **número de asiento**, y se actualiza
el balance de cada cuenta.

- **URL base:** `{URL_BASE}/api/v1/public` (pida la URL al equipo de Contabilidad; en local es `http://localhost:5090`)
- **Formato:** JSON en UTF-8 (`Content-Type: application/json`)
- **Autenticación:** header `X-Api-Key` con la clave del WS (pídala al equipo de Contabilidad)
- **Documentación interactiva:** `{URL_BASE}/swagger` (botón **Authorize** para poner la clave)

## 1. Endpoints

| Método | Ruta                                       | Qué hace                                                            |
|--------|--------------------------------------------|---------------------------------------------------------------------|
| GET    | `/api/v1/public/sistemas-auxiliares`       | Sistemas auxiliares (use su `id` en `sistemaAuxiliarId`)            |
| GET    | `/api/v1/public/cuentas-contables`         | Cuentas que aceptan movimientos (use su `id` en `cuentaContableId`) |
| POST   | `/api/v1/public/entradas-contables/lote`   | **Registra un asiento** (débitos = créditos)                        |
| GET    | `/api/v1/public/entradas-contables`        | Lista entradas (`?numeroAsiento=&sistemaAuxiliarId=&cuentaId=&desde=&hasta=`) |
| GET    | `/api/v1/public/entradas-contables/{id}`   | Consulta una entrada                                                |

Todas las rutas necesitan el header `X-Api-Key`.

> `POST /api/v1/public/entradas-contables` (un movimiento suelto) ya **no registra nada**: responde 400
> porque un solo movimiento no puede cuadrar. Use `/lote`.

### 1.1 Consultar sistemas auxiliares y cuentas

```bash
curl -H "X-Api-Key: CLAVE" http://localhost:5090/api/v1/public/sistemas-auxiliares
curl -H "X-Api-Key: CLAVE" http://localhost:5090/api/v1/public/cuentas-contables
```

Sistemas auxiliares:

```json
[
  { "id": 1, "nombre": "Contabilidad" },
  { "id": 2, "nombre": "Nómina" },
  { "id": 3, "nombre": "Facturación" },
  { "id": 4, "nombre": "Inventario" },
  { "id": 5, "nombre": "Cuentas por Cobrar" },
  { "id": 6, "nombre": "Cuentas por Pagar" },
  { "id": 7, "nombre": "Compras" },
  { "id": 8, "nombre": "Activos Fijos" },
  { "id": 9, "nombre": "Cheques" }
]
```

Cuentas (ejemplo):

```json
[
  { "id": 3,  "descripcion": "Caja Chica",         "tipoCuenta": "Activo",   "origen": "DB", "balance": 10000.0 },
  { "id": 4,  "descripcion": "Banco Popular",      "tipoCuenta": "Activo",   "origen": "DB", "balance": 455000.0 },
  { "id": 6,  "descripcion": "Cuentas por Pagar",  "tipoCuenta": "Pasivo",   "origen": "CR", "balance": 0.0 },
  { "id": 10, "descripcion": "Ventas",             "tipoCuenta": "Ingresos", "origen": "CR", "balance": 85000.0 },
  { "id": 12, "descripcion": "Sueldos y Salarios", "tipoCuenta": "Gastos",   "origen": "DB", "balance": 120000.0 }
]
```

`origen` indica qué movimiento **aumenta** el balance de la cuenta. Ejemplo: en "Sueldos y Salarios" (origen DB)
un débito suma al balance y un crédito resta.

### 1.2 Registrar un asiento

`POST /api/v1/public/entradas-contables/lote`

Ejemplo: pago de nómina de 1,700 que sale del banco en dos partes.

```json
{
  "sistemaAuxiliarId": 2,
  "descripcion": "Pago de nómina diciembre",
  "fechaAsiento": "2026-12-07",
  "movimientos": [
    { "cuentaContableId": 12, "tipoMovimiento": "DB", "monto": 1700 },
    { "cuentaContableId": 4,  "tipoMovimiento": "CR", "monto": 500 },
    { "cuentaContableId": 4,  "tipoMovimiento": "CR", "monto": 1200, "descripcion": "Transferencia 2" }
  ]
}
```

Débitos: 1,700. Créditos: 500 + 1,200 = 1,700. Cuadra.

| Campo                            | Tipo   | Obligatorio | Regla                                                       |
|----------------------------------|--------|-------------|-------------------------------------------------------------|
| `sistemaAuxiliarId`              | entero | Sí          | Sistema auxiliar existente y activo                         |
| `descripcion`                    | texto  | Sí          | Máximo 200 caracteres                                       |
| `fechaAsiento`                   | fecha  | No          | `AAAA-MM-DD`; si no se envía, la de hoy                     |
| `movimientos`                    | lista  | Sí          | Entre 2 y 100 movimientos                                   |
| `movimientos[].cuentaContableId` | entero | Sí          | Cuenta existente, activa y que permita transacciones        |
| `movimientos[].tipoMovimiento`   | texto  | Sí          | `"DB"` (débito) o `"CR"` (crédito)                          |
| `movimientos[].monto`            | número | Sí          | Mayor que 0, máximo 2 decimales, en pesos dominicanos       |
| `movimientos[].descripcion`      | texto  | No          | Descripción propia del movimiento; si no, se usa la general |

Reglas del asiento:

- Debe tener al menos un débito y un crédito.
- **La suma de los débitos debe ser igual a la suma de los créditos.**
- No se aceptan campos que no estén en la tabla: un nombre mal escrito da error en vez de ignorarse.
- Si cualquier cosa falla, **no se guarda ningún movimiento**.

Respuesta `201 Created`:

```json
{
  "mensaje": "Asiento registrado correctamente.",
  "numeroAsiento": 6,
  "cantidad": 3,
  "totalDebitos": 1700,
  "totalCreditos": 1700,
  "entradas": [
    { "id": 11, "numeroAsiento": 6, "descripcion": "Pago de nómina diciembre", "sistemaAuxiliarId": 2,
      "sistemaAuxiliarNombre": "Nómina", "cuentaContableId": 12, "cuentaContableDescripcion": "Sueldos y Salarios",
      "tipoMovimiento": "DB", "fechaAsiento": "2026-12-07", "monto": 1700, "estado": true },
    { "id": 12, "numeroAsiento": 6, "descripcion": "Pago de nómina diciembre", "sistemaAuxiliarId": 2,
      "sistemaAuxiliarNombre": "Nómina", "cuentaContableId": 4, "cuentaContableDescripcion": "Banco Popular",
      "tipoMovimiento": "CR", "fechaAsiento": "2026-12-07", "monto": 500, "estado": true },
    { "id": 13, "numeroAsiento": 6, "descripcion": "Transferencia 2", "sistemaAuxiliarId": 2,
      "sistemaAuxiliarNombre": "Nómina", "cuentaContableId": 4, "cuentaContableDescripcion": "Banco Popular",
      "tipoMovimiento": "CR", "fechaAsiento": "2026-12-07", "monto": 1200, "estado": true }
  ]
}
```

Guarde el `numeroAsiento`: con él puede consultar el asiento después.

#### Con curl (Linux, macOS, Git Bash)

Guarde el JSON en un archivo `asiento.json` (en UTF-8) y envíelo así:

```bash
curl -X POST http://localhost:5090/api/v1/public/entradas-contables/lote \
  -H "X-Api-Key: CLAVE" \
  -H "Content-Type: application/json" \
  --data-binary @asiento.json
```

Usar un archivo evita problemas con tildes y comillas en la consola de Windows.

#### Con PowerShell

```powershell
$asiento = @{
    sistemaAuxiliarId = 3
    descripcion       = "Venta de contado factura 1050"
    fechaAsiento      = "2026-12-07"
    movimientos       = @(
        @{ cuentaContableId = 4;  tipoMovimiento = "DB"; monto = 15000 },
        @{ cuentaContableId = 10; tipoMovimiento = "CR"; monto = 15000 }
    )
} | ConvertTo-Json -Depth 3

Invoke-RestMethod -Method Post -Uri "http://localhost:5090/api/v1/public/entradas-contables/lote" `
    -Headers @{ "X-Api-Key" = "CLAVE" } `
    -ContentType "application/json; charset=utf-8" `
    -Body ([System.Text.Encoding]::UTF8.GetBytes($asiento))
```

#### Con Python (requests)

```python
import requests

asiento = {
    "sistemaAuxiliarId": 7,
    "descripcion": "Compra de materiales a crédito",
    "fechaAsiento": "2026-12-07",
    "movimientos": [
        {"cuentaContableId": 3, "tipoMovimiento": "DB", "monto": 30000},
        {"cuentaContableId": 6, "tipoMovimiento": "CR", "monto": 30000},
    ],
}

respuesta = requests.post(
    "http://localhost:5090/api/v1/public/entradas-contables/lote",
    json=asiento,
    headers={"X-Api-Key": "CLAVE"},
    timeout=10,
)
print(respuesta.status_code, respuesta.json())
```

#### Con C# (HttpClient)

```csharp
using System.Net.Http.Json;

var http = new HttpClient { BaseAddress = new Uri("http://localhost:5090/") };
http.DefaultRequestHeaders.Add("X-Api-Key", "CLAVE");

var asiento = new
{
    sistemaAuxiliarId = 6,
    descripcion = "Pago a suplidor",
    fechaAsiento = "2026-12-07",
    movimientos = new[]
    {
        new { cuentaContableId = 6, tipoMovimiento = "DB", monto = 12500m },
        new { cuentaContableId = 4, tipoMovimiento = "CR", monto = 12500m }
    }
};

var respuesta = await http.PostAsJsonAsync("api/v1/public/entradas-contables/lote", asiento);
Console.WriteLine($"{(int)respuesta.StatusCode}: {await respuesta.Content.ReadAsStringAsync()}");
```

### 1.3 Consultar entradas

```bash
curl -H "X-Api-Key: CLAVE" "http://localhost:5090/api/v1/public/entradas-contables?numeroAsiento=6"
curl -H "X-Api-Key: CLAVE" "http://localhost:5090/api/v1/public/entradas-contables?sistemaAuxiliarId=2&desde=2026-12-01&hasta=2026-12-31"
curl -H "X-Api-Key: CLAVE" http://localhost:5090/api/v1/public/entradas-contables/11
```

Todos los filtros son opcionales: `numeroAsiento`, `sistemaAuxiliarId`, `cuentaId`, `desde`, `hasta`.

## 2. Errores

Todos los errores tienen el mismo formato:

```json
{
  "mensaje": "El asiento no cumple las reglas contables. No se guardó ningún movimiento.",
  "errores": [
    "El asiento no está cuadrado: débitos = 500.00, créditos = 1400.00. Deben ser iguales."
  ]
}
```

| Código | Cuándo                                                                                   |
|--------|------------------------------------------------------------------------------------------|
| 201    | Asiento registrado                                                                       |
| 400    | JSON mal formado, campo faltante o inválido, asiento descuadrado, sistema o cuenta inexistente, cuenta que no permite transacciones, o envío de un movimiento suelto |
| 401    | Falta el header `X-Api-Key` o la clave no es válida                                      |
| 404    | La entrada consultada no existe                                                          |
| 503    | El WS no tiene clave configurada en el servidor (avise al equipo de Contabilidad)        |

Ejemplos de mensajes en `errores`:

- `"El asiento no está cuadrado: débitos = 100.00, créditos = 90.00. Deben ser iguales."`
- `"El asiento debe tener al menos un débito (DB) y un crédito (CR)."`
- `"Movimientos: El asiento debe tener al menos 2 movimientos (un débito y un crédito)."`
- `"Movimientos[1].CuentaContableId: la cuenta \"Activos\" no permite transacciones."`
- `"Movimientos[0].Monto: el monto no puede tener más de 2 decimales."`
- `"$.sistema: propiedad no reconocida (revise el nombre del campo)."`

Los nombres de los campos no distinguen mayúsculas (`Descripcion` y `descripcion` funcionan igual).
