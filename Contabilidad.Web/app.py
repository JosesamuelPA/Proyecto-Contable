"""
Aplicación web (frontend) del Sistema de Contabilidad.
Cada módulo está en su propio archivo dentro de la carpeta "modulos".
"""
from datetime import date

from flask import Flask, render_template

import api_cliente
from api_cliente import ErrorApi
from modulos.cuentas_contables import modulo_cuentas_contables
from modulos.entradas import modulo_entradas
from modulos.parametros import modulo_parametros
from modulos.sistemas_auxiliares import modulo_sistemas_auxiliares
from modulos.tipos_cuenta import modulo_tipos_cuenta
from modulos.tipos_moneda import modulo_tipos_moneda

app = Flask(__name__)
app.secret_key = "clave-del-proyecto-contabilidad"

app.register_blueprint(modulo_cuentas_contables)
app.register_blueprint(modulo_parametros)
app.register_blueprint(modulo_tipos_cuenta)
app.register_blueprint(modulo_tipos_moneda)
app.register_blueprint(modulo_sistemas_auxiliares)
app.register_blueprint(modulo_entradas)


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
