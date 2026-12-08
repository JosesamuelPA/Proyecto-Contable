"""
Cliente para comunicarse con la API de ASP.NET Core.
Todas las vistas usan estas funciones para leer y guardar datos.
"""
import os

import requests
from flask import has_request_context, session

URL_API = os.environ.get("URL_API", "http://localhost:5090/api")
TIEMPO_ESPERA = 10  # segundos
TIEMPO_ESPERA_TASAS = 40  # segundos: la API consulta el WS de tasas una vez por cada moneda


class ErrorApi(Exception):
    """Error devuelto por la API (o cuando no se puede conectar con ella)."""


def obtener_todos(recurso, filtros=None):
    """filtros: diccionario opcional que se envía como parámetros de la URL (?cuentaId=4&...)."""
    return _enviar("GET", f"{URL_API}/{recurso}", parametros=filtros)


def obtener_por_id(recurso, identificador):
    return _enviar("GET", f"{URL_API}/{recurso}/{identificador}")


def crear(recurso, datos):
    return _enviar("POST", f"{URL_API}/{recurso}", datos)


def actualizar(recurso, identificador, datos):
    return _enviar("PUT", f"{URL_API}/{recurso}/{identificador}", datos)


def eliminar(recurso, identificador):
    return _enviar("DELETE", f"{URL_API}/{recurso}/{identificador}")


def actualizar_tasas():
    """Pide a la API que traiga las tasas del WS de tasa de cambio. Devuelve las monedas actualizadas y los errores."""
    return _enviar("POST", f"{URL_API}/tipos-moneda/actualizar-tasas", tiempo_espera=TIEMPO_ESPERA_TASAS)


def iniciar_sesion(nombre_usuario, clave):
    """Pide el token a la API y luego el nombre y el rol del usuario. Devuelve los datos para guardar en la sesión."""
    datos = {"nombreUsuario": nombre_usuario, "clave": clave}
    token = _enviar("POST", f"{URL_API}/autenticacion/iniciar-sesion", datos, token="")["accessToken"]
    usuario = _enviar("GET", f"{URL_API}/autenticacion/usuario-actual", token=token)
    return {"token": token, "nombreUsuario": usuario["nombreUsuario"],
            "nombreCompleto": usuario["nombreCompleto"], "rol": usuario["rol"]}


def registrarse(nombre_usuario, nombre_completo, clave):
    """Crea una cuenta nueva (queda como Operador). No necesita sesión."""
    datos = {"nombreUsuario": nombre_usuario, "nombreCompleto": nombre_completo, "clave": clave}
    return _enviar("POST", f"{URL_API}/autenticacion/registrarse", datos, token="")


def obtener_perfil():
    """Datos del usuario que inició sesión: nombre completo, usuario y rol."""
    return _enviar("GET", f"{URL_API}/autenticacion/usuario-actual")


def actualizar_perfil(datos):
    """Guarda nombre, usuario y (opcional) contraseña nueva del usuario que inició sesión."""
    return _enviar("PUT", f"{URL_API}/autenticacion/perfil", datos)


def cambiar_rol(identificador, rol):
    """Cambia el rol de un usuario (solo el Contador puede hacerlo)."""
    return _enviar("PUT", f"{URL_API}/usuarios/{identificador}/rol", {"rol": rol})


def _enviar(metodo, url, datos=None, parametros=None, tiempo_espera=TIEMPO_ESPERA, token=None):
    # Si no se indica un token, se usa el del usuario que inició sesión.
    if token is None and has_request_context():
        token = session.get("token", "")
    encabezados = {"Authorization": f"Bearer {token}"} if token else {}

    try:
        respuesta = requests.request(metodo, url, json=datos, params=parametros, headers=encabezados,
                                     timeout=tiempo_espera)
    except requests.ConnectionError:
        raise ErrorApi("No se pudo conectar con la API. Verifique que el backend esté en ejecución.")
    except requests.Timeout:
        raise ErrorApi("La API tardó demasiado en responder.")

    if respuesta.status_code == 401 and token:
        # El token venció o no es válido: se cierra la sesión para que el usuario vuelva a entrar.
        if has_request_context():
            session.clear()
        raise ErrorApi("Su sesión expiró. Inicie sesión de nuevo.")

    if respuesta.status_code == 403:
        raise ErrorApi("Su usuario no tiene permiso para esta acción: solo el Contador puede crear, modificar o eliminar.")

    if not respuesta.ok:
        raise ErrorApi(_obtener_mensaje_error(respuesta))

    if not respuesta.content:
        return None
    return respuesta.json()


def _obtener_mensaje_error(respuesta):
    """Convierte la respuesta de error de la API en un mensaje legible."""
    try:
        contenido = respuesta.json()
    except ValueError:
        return f"Error de la API ({respuesta.status_code})."

    # Mensajes propios de los controladores: { "mensaje": "..." }
    if "mensaje" in contenido:
        return contenido["mensaje"]

    # Errores de validación de ASP.NET: { "errors": { "Campo": ["mensaje"] } }
    if "errors" in contenido:
        mensajes = [mensaje for lista in contenido["errors"].values() for mensaje in lista]
        return " ".join(mensajes)

    return contenido.get("title", f"Error de la API ({respuesta.status_code}).")
