# Despliegue en Azure (App Service)

Plan sencillo y barato para el examen:

| Pieza | Dónde queda en Azure |
|-------|----------------------|
| API (.NET 10) | Web App Linux `api-contabilidad-<sufijo>` |
| Web (Flask) | Web App Linux `web-contabilidad-<sufijo>` |
| Ambas | Un solo plan **B1 Linux** (aprox. US$13 al mes, sale del crédito de US$200) |
| Base de datos | El mismo SQLite, en `/home/contabilidad.db` (disco persistente de App Service: no se borra al reiniciar ni al volver a publicar) |
| Claves (`TasaCambio:ApiKey`, `WsPublico:ApiKey`) | Configuración de la API en Azure (App Settings), igual que los user-secrets en local |

No hace falta CORS: la web llama a la API desde el servidor (Python), no desde el navegador.

Todos los comandos son de **PowerShell**, desde la carpeta raíz del proyecto (`Proyecto_Contabilidad`).

---

## Paso 1. Instalar Azure CLI e iniciar sesión (una sola vez)

```powershell
winget install -e --id Microsoft.AzureCLI
```

Cierre y vuelva a abrir la terminal, y luego:

```powershell
az login
```

Se abre el navegador; entre con la cuenta que tiene el crédito. Compruebe que la suscripción activa es la correcta:

```powershell
az account show --query "{nombre:name, id:id}" -o table
```

## Paso 2. Definir los nombres

Los nombres de las Web Apps son públicos y deben ser únicos en todo Azure: cambie `jsp01` por algo suyo.

```powershell
$sufijo = "jsp01"
$rg     = "rg-contabilidad"
$plan   = "plan-contabilidad"
$region = "eastus2"
$api    = "api-contabilidad-$sufijo"
$web    = "web-contabilidad-$sufijo"
```

Estas variables solo duran mientras la terminal esté abierta. Si la cierra, vuelva a ejecutar este bloque.

## Paso 3. Crear el grupo de recursos y el plan B1

```powershell
az group create -n $rg -l $region
az appservice plan create -n $plan -g $rg --is-linux --sku B1
```

Si sale un error de región no permitida (pasa con algunas cuentas de estudiante), borre el grupo con
`az group delete -n $rg --yes`, cambie `$region` (por ejemplo `eastus`, `centralus` o `westus3`) y repita.

## Paso 4. Crear la API y configurarla

Primero confirme que .NET 10 está disponible:

```powershell
az webapp list-runtimes --os linux --query "[?contains(@, 'DOTNETCORE')]"
```

Crear la Web App de la API:

```powershell
az webapp create -n $api -g $rg -p $plan --runtime "DOTNETCORE:10.0"
```

Configurar la base de datos y las claves (ponga sus claves reales en lugar de `...`):

```powershell
az webapp config appsettings set -g $rg -n $api --settings `
  "ConnectionStrings__Contabilidad=Data Source=/home/contabilidad.db" `
  "TasaCambio__ApiKey=..." `
  "WsPublico__ApiKey=..."
az webapp config set -g $rg -n $api --always-on true
```

> En Azure, el `:` de las claves se escribe `__` (dos guiones bajos). Por eso `TasaCambio:ApiKey` es `TasaCambio__ApiKey`.

## Paso 5. Publicar la API

```powershell
dotnet publish Contabilidad.Api -c Release -o publish/api
tar -a -cf publish/api.zip -C publish/api .
az webapp deploy -g $rg -n $api --src-path publish/api.zip --type zip
```

Pruebe Swagger en el navegador (la primera vez tarda unos segundos en arrancar):

```powershell
start "https://$api.azurewebsites.net/swagger"
```

La base de datos se crea sola con los datos de ejemplo y los usuarios de prueba (`contador` / `operador`).

## Paso 6. Crear la web y configurarla

```powershell
az webapp create -n $web -g $rg -p $plan --runtime "PYTHON:3.12"
$claveSesion = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
az webapp config appsettings set -g $rg -n $web --settings `
  "URL_API=https://$api.azurewebsites.net/api" `
  "SECRET_KEY=$claveSesion" `
  "SCM_DO_BUILD_DURING_DEPLOYMENT=true"
az webapp config set -g $rg -n $web --always-on true --startup-file "gunicorn --bind=0.0.0.0 --timeout 600 app:app"
```

## Paso 7. Publicar la web

```powershell
tar -a -cf publish/web.zip --exclude=__pycache__ --exclude=.venv -C Contabilidad.Web .
az webapp deploy -g $rg -n $web --src-path publish/web.zip --type zip
```

Azure instala `requirements.txt` (Flask, requests, gunicorn) durante la publicación; tarda uno o dos minutos.

```powershell
start "https://$web.azurewebsites.net"
```

Inicie sesión con `contador` / `Contador123`.

---

## Volver a publicar después de un cambio

Ejecute de nuevo el bloque del Paso 2 (si cerró la terminal) y luego el Paso 5 (API) o el Paso 7 (web).
La base de datos no se pierde al volver a publicar.

## Si algo falla

Ver los registros en vivo (Ctrl+C para salir):

```powershell
az webapp log config -g $rg -n $api --docker-container-logging filesystem
az webapp log tail -g $rg -n $api
```

(Cambie `$api` por `$web` para ver los de la web.)

- **La web dice que no puede conectar con la API:** revise `URL_API` con
  `az webapp config appsettings list -g $rg -n $web -o table` (debe terminar en `/api`, con `https`).
- **Las tasas no se actualizan / el WS público responde 503:** falta la clave en la API (Paso 4). Después de
  cambiar una App Setting, la app se reinicia sola.
- **Empezar la base de datos desde cero:** en el portal, la Web App de la API → *Herramientas avanzadas (Kudu)* →
  *Bash*, ejecute `rm /home/contabilidad.db` y reinicie la API con `az webapp restart -g $rg -n $api`.

## Ver el gasto y borrar todo al terminar

El plan B1 cobra por hora mientras exista, aunque nadie lo use. El gasto se ve en el portal, en
*Cost Management*. Cuando ya no lo necesite (después del examen), borre todo de una vez:

```powershell
az group delete -n $rg --yes
```
