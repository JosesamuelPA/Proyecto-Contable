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
4. **Entradas**: registrar asientos por partida doble (varios débitos y créditos que deben sumar lo mismo),
   con consulta por número de asiento, cuenta, sistema, tipo de movimiento y rango de fechas.

Cada módulo tiene su CRUD completo (listar, crear, editar y eliminar).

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
- **EntradasContables**: Id, NumeroAsiento, Descripcion, SistemaAuxiliarId → SistemasAuxiliares,
  CuentaContableId → CuentasContables, TipoMovimiento (DB/CR), FechaAsiento, Monto, Estado

### Asientos (partida doble)

Las entradas con el mismo **NumeroAsiento** forman un asiento. Un asiento se registra, edita, anula o elimina
completo (`/api/asientos`), y solo se guarda si tiene al menos un débito y un crédito y la suma de los débitos es
igual a la de los créditos. El número se asigna solo (el siguiente disponible).

Si la base de datos es de una versión anterior, la API agrega la columna `NumeroAsiento` al arrancar, sin borrar
datos, y agrupa las entradas que ya existían por fecha, sistema auxiliar y descripción. Si alguna entrada antigua
quedó sola en su asiento (sin contrapartida), al editarla hay que completar el asiento para que cuadre.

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

Swagger queda en http://localhost:5090/swagger y muestra solo el WS público (`/api/v1/public`); las rutas internas
funcionan igual pero no se listan ahí.

**2. Frontend (puerto 5000)**

```powershell
cd Contabilidad.Web
pip install -r requirements.txt
python app.py
```

Abrir http://localhost:5000

## Usuarios y roles

Para entrar al sistema hay que iniciar sesión. Usuarios de prueba (se crean solos al iniciar la API):

| Usuario    | Contraseña    | Rol      | Permisos                              |
|------------|---------------|----------|---------------------------------------|
| `contador` | `Contador123` | Contador | Consultar, crear, modificar, eliminar |
| `operador` | `Operador123` | Operador | Solo consultar                        |

- Las contraseñas se guardan con hash PBKDF2 (SHA-256 con sal), nunca en texto plano (tabla `Usuarios`).
- La API devuelve un token en `POST /api/autenticacion/iniciar-sesion`; las demás rutas internas exigen el header
  `Authorization: Bearer {token}`. Estas rutas no aparecen en Swagger.
- En el servidor, las rutas de crear, modificar y eliminar tienen `[Authorize(Roles = "Contador")]`: el Operador recibe 403.
- En la web, al Operador se le ocultan los botones de crear, editar, eliminar y actualizar tasas.
- **Registro:** desde la pantalla de inicio de sesión, "Registrarse" crea una cuenta nueva
  (`POST /api/autenticacion/registrarse`). Por seguridad siempre queda como **Operador**; el usuario debe ser único.
- **Usuarios:** el Contador ve la opción "Usuarios" en el menú y puede cambiar el rol de los demás
  (`PUT /api/usuarios/{id}/rol`). El cambio aplica cuando ese usuario vuelve a iniciar sesión.
- El WS público (`/api/v1/public`) no cambia: sigue usando solo la clave `X-Api-Key`.


## Endpoints de la API

| Recurso              | Ruta base                  |
|----------------------|----------------------------|
| Tipos de cuenta      | `/api/tipos-cuenta`        |
| Sistemas auxiliares  | `/api/sistemas-auxiliares` |
| Tipos de moneda      | `/api/tipos-moneda`        |
| Cuentas contables    | `/api/cuentas-contables`   |
| Entradas contables   | `/api/entradas-contables` (consulta) |
| Asientos             | `/api/asientos` (registrar, editar y eliminar) |

## Tasas de cambio (WS público)

Al iniciar, la API consulta el WS de tasa de cambio (`GET {UrlBase}/{codigo}`, header `X-Api-Key`) para cada
moneda de la sección `TasaCambio:Monedas` de `appsettings.json` (PES, DOL, EUR) y guarda la tasa en
**TiposMoneda**: si ya existe una moneda con esa descripción actualiza su tasa, si no la crea.
Si el WS no responde o da error, solo se registra en la consola y la API arranca con las tasas que ya tenía.

La clave del WS no se guarda en el repositorio. Configúrela una vez con:

```powershell
cd Contabilidad.Api
dotnet user-secrets init
dotnet user-secrets set "TasaCambio:ApiKey" "su-clave"
```

## WS público para los sistemas auxiliares

Los sistemas auxiliares registran asientos completos (partida doble) en
`POST /api/v1/public/entradas-contables/lote`, protegido con el header `X-Api-Key`. Cada asiento indica en el JSON
qué sistema auxiliar lo envía y aplica las mismas reglas que el registro de la web. El envío de un movimiento suelto
(`POST /api/v1/public/entradas-contables`) quedó desactivado y responde 400. La guía para los consumidores (JSON, curl, errores) está en
[README_WS_PUBLICO.md](README_WS_PUBLICO.md).

El WS usa una sola clave para todos, guardada fuera del repositorio. Configúrela una vez y reinicie la API:

```powershell
cd Contabilidad.Api
dotnet user-secrets set "WsPublico:ApiKey" "una-clave-larga-y-aleatoria"
```

Una clave aleatoria se puede generar con `[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))`.
Mientras no haya clave configurada, el WS responde 503 a todas las peticiones. Para desactivarlo:
`dotnet user-secrets remove "WsPublico:ApiKey"`.

Para que otros equipos de la red lleguen a la API, ejecútela escuchando en todas las interfaces:
`dotnet run --urls http://0.0.0.0:5090` y compártales la IP de su máquina.

## Despliegue en Azure

Pasos para publicar la API y la web en Azure App Service (plan B1 Linux, SQLite en `/home`): ver
[DESPLIEGUE_AZURE.md](DESPLIEGUE_AZURE.md).
