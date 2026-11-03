"""
Cliente para comunicarse con la API de ASP.NET Core.
Todas las vistas usan estas funciones para leer y guardar datos.
"""
import os

import requests

URL_API = os.environ.get("URL_API", "http://localhost:5090/api")
TIEMPO_ESPERA = 10  # segundos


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


def _enviar(metodo, url, datos=None, parametros=None):
    try:
        respuesta = requests.request(metodo, url, json=datos, params=parametros, timeout=TIEMPO_ESPERA)
    except requests.ConnectionError:
        raise ErrorApi("No se pudo conectar con la API. Verifique que el backend esté en ejecución.")
    except requests.Timeout:
        raise ErrorApi("La API tardó demasiado en responder.")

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
