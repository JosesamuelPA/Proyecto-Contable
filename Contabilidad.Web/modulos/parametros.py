"""
Parámetros del sistema: reúne en una sola página los Tipos de Cuenta y los Tipos de Moneda.
La creación, edición y eliminación de cada uno está en tipos_cuenta.py y tipos_moneda.py.
"""
from flask import Blueprint, flash, render_template, session

import api_cliente
from api_cliente import ErrorApi

modulo_parametros = Blueprint("parametros", __name__, url_prefix="/parametros")


@modulo_parametros.route("/")
def inicio():
    try:
        tipos_cuenta = api_cliente.obtener_todos("tipos-cuenta")
        monedas = api_cliente.obtener_todos("tipos-moneda")
    except ErrorApi as error:
        flash(str(error), "danger")
        tipos_cuenta, monedas = [], []

    # Resultado del botón "Actualizar tasas" (solo se muestra una vez, justo después de usarlo).
    resultado_tasas = session.pop("resultado_tasas", {})

    return render_template("parametros.html", tipos_cuenta=tipos_cuenta, monedas=monedas,
                           resultado_tasas=resultado_tasas)
