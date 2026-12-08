"""
Aplicación web (frontend) del Sistema de Contabilidad.
Cada módulo está en su propio archivo dentro de la carpeta "modulos".
"""
import os
from datetime import date, datetime

from flask import Flask, flash, redirect, render_template, request, session, url_for

import api_cliente
from api_cliente import ErrorApi
from modulos.autenticacion import es_contador, modulo_autenticacion
from modulos.cuentas_contables import modulo_cuentas_contables
from modulos.entradas import modulo_entradas
from modulos.parametros import modulo_parametros
from modulos.sistemas_auxiliares import modulo_sistemas_auxiliares
from modulos.tipos_cuenta import modulo_tipos_cuenta
from modulos.tipos_moneda import modulo_tipos_moneda
from modulos.usuarios import modulo_usuarios

app = Flask(__name__)
# En Azure se define SECRET_KEY en la configuración de la app; en local se usa la clave de desarrollo.
app.secret_key = os.environ.get("SECRET_KEY", "clave-del-proyecto-contabilidad")

app.register_blueprint(modulo_autenticacion)
app.register_blueprint(modulo_cuentas_contables)
app.register_blueprint(modulo_parametros)
app.register_blueprint(modulo_tipos_cuenta)
app.register_blueprint(modulo_tipos_moneda)
app.register_blueprint(modulo_sistemas_auxiliares)
app.register_blueprint(modulo_entradas)
app.register_blueprint(modulo_usuarios)


# Las plantillas usan es_contador() para mostrar u ocultar los botones de crear, editar y eliminar.
app.add_template_global(es_contador)

# Páginas que se pueden abrir sin haber iniciado sesión.
RUTAS_LIBRES = {"autenticacion.iniciar_sesion", "autenticacion.registrarse", "static"}
# Páginas que cualquier usuario con sesión puede usar, también para guardar (su propio perfil).
RUTAS_DE_TODOS = {"autenticacion.perfil", "autenticacion.cerrar_sesion"}
# Páginas de formularios (crear o editar): solo para el Contador.
VISTAS_DE_EDICION = {"nuevo", "nueva", "editar"}


@app.before_request
def verificar_sesion_y_rol():
    """Exige haber iniciado sesión y no deja al Operador abrir formularios ni enviar cambios.
    La API también lo bloquea, esto solo evita que el Operador llegue a una pantalla que no puede usar."""
    if request.endpoint in RUTAS_LIBRES or request.endpoint is None:
        return None

    if "token" not in session:
        return redirect(url_for("autenticacion.iniciar_sesion"))

    if request.endpoint in RUTAS_DE_TODOS:
        return None

    vista = request.endpoint.rsplit(".", 1)[-1]
    if (request.method == "POST" or vista in VISTAS_DE_EDICION) and not es_contador():
        flash("Su rol (Operador) solo permite consultar.", "warning")
        return redirect(url_for("inicio"))
    return None


@app.template_filter("moneda")
def formato_moneda(valor):
    """Muestra un número con separador de miles y dos decimales: 1,234.50"""
    return f"{float(valor or 0):,.2f}"


@app.template_filter("fecha")
def formato_fecha(valor):
    """Convierte '2026-10-01' en '01/10/2026'."""
    if not valor:
        return ""
    return date.fromisoformat(str(valor)[:10]).strftime("%d/%m/%Y")


@app.template_filter("fecha_hora")
def formato_fecha_hora(valor):
    """Convierte '2026-12-07T19:51:40.123' en '07/12/2026 07:51 PM'."""
    if not valor:
        return ""
    return datetime.fromisoformat(str(valor)[:19]).strftime("%d/%m/%Y %I:%M %p")


@app.route("/")
def inicio():
    """Página principal con acceso a las 4 categorías."""
    try:
        cuentas = api_cliente.obtener_todos("cuentas-contables")
        tipos_cuenta = api_cliente.obtener_todos("tipos-cuenta")
        monedas = api_cliente.obtener_todos("tipos-moneda")
        sistemas = api_cliente.obtener_todos("sistemas-auxiliares")
        entradas = api_cliente.obtener_todos("entradas-contables")
        api_disponible = True
    except ErrorApi:
        cuentas, tipos_cuenta, monedas, sistemas, entradas = [], [], [], [], []
        api_disponible = False

    categorias = [
        {"titulo": "Catálogo de Cuentas", "ruta": "cuentas_contables.lista",
         "descripcion": "Cuentas contables y sus balances.", "dato": f"{len(cuentas)} cuentas"},
        {"titulo": "Parámetros", "ruta": "parametros.inicio",
         "descripcion": "Tipos de cuenta, monedas y tasas de cambio.",
         "dato": f"{len(tipos_cuenta)} tipos · {len(monedas)} monedas"},
        {"titulo": "Sistemas Auxiliares", "ruta": "sistemas_auxiliares.lista",
         "descripcion": "Sistemas que generan entradas a las cuentas.", "dato": f"{len(sistemas)} sistemas"},
        {"titulo": "Entradas", "ruta": "entradas.lista",
         "descripcion": "Movimientos de débito y crédito.", "dato": f"{len(entradas)} entradas"},
    ]

    return render_template("inicio.html", categorias=categorias, api_disponible=api_disponible)


if __name__ == "__main__":
    app.run(debug=True, port=5000)
