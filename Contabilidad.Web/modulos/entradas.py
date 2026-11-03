"""Entradas Contables: registro de movimientos de débito y crédito sobre las cuentas."""
from datetime import date

from flask import Blueprint, flash, redirect, render_template, request, url_for

import api_cliente
from api_cliente import ErrorApi

modulo_entradas = Blueprint("entradas", __name__, url_prefix="/entradas")
RECURSO = "entradas-contables"
NOMBRES_FILTROS = ["cuentaId", "sistemaAuxiliarId", "tipoMovimiento", "desde", "hasta"]


def leer_formulario():
    return {
        "descripcion": request.form.get("descripcion", "").strip(),
        "sistemaAuxiliarId": int(request.form.get("sistemaAuxiliarId") or 0),
        "cuentaContableId": int(request.form.get("cuentaContableId") or 0),
        "tipoMovimiento": request.form.get("tipoMovimiento", "DB"),
        "fechaAsiento": request.form.get("fechaAsiento") or date.today().isoformat(),
        "monto": float(request.form.get("monto") or 0),
        "estado": "estado" in request.form,
    }


def cargar_listas():
    """Cuentas (solo las que permiten transacciones) y sistemas auxiliares para filtros y formulario."""
    try:
        cuentas = api_cliente.obtener_todos("cuentas-contables")
        sistemas = api_cliente.obtener_todos("sistemas-auxiliares")
    except ErrorApi as error:
        flash(str(error), "danger")
        cuentas, sistemas = [], []

    cuentas_con_movimientos = [c for c in cuentas if c["permiteTransacciones"]]
    return cuentas_con_movimientos, sistemas


def mostrar_formulario(entrada, titulo):
    cuentas, sistemas = cargar_listas()
    return render_template("entradas/formulario.html", entrada=entrada, titulo=titulo,
                           cuentas=cuentas, sistemas=sistemas)


@modulo_entradas.route("/")
def lista():
    # Solo se envían a la API los filtros que el usuario llenó.
    filtros = {nombre: request.args[nombre] for nombre in NOMBRES_FILTROS if request.args.get(nombre)}

    try:
        entradas = api_cliente.obtener_todos(RECURSO, filtros)
    except ErrorApi as error:
        flash(str(error), "danger")
        entradas = []

    cuentas, sistemas = cargar_listas()

    # Totales de la tabla (las entradas anuladas no cuentan).
    entradas_activas = [e for e in entradas if e["estado"]]
    totales = {
        "debitos": sum(e["monto"] for e in entradas_activas if e["tipoMovimiento"] == "DB"),
        "creditos": sum(e["monto"] for e in entradas_activas if e["tipoMovimiento"] == "CR"),
    }

    return render_template("entradas/lista.html", entradas=entradas, totales=totales,
                           filtros=filtros, cuentas=cuentas, sistemas=sistemas)


@modulo_entradas.route("/nueva", methods=["GET", "POST"])
def nueva():
    entrada = {"descripcion": "", "sistemaAuxiliarId": 1, "cuentaContableId": None, "tipoMovimiento": "DB",
               "fechaAsiento": date.today().isoformat(), "monto": "", "estado": True}

    if request.method == "POST":
        entrada = leer_formulario()
        try:
            api_cliente.crear(RECURSO, entrada)
            flash("Entrada registrada. El balance de la cuenta fue actualizado.", "success")
            return redirect(url_for(".lista"))
        except ErrorApi as error:
            flash(str(error), "danger")

    return mostrar_formulario(entrada, "Registrar entrada")


@modulo_entradas.route("/<int:identificador>/editar", methods=["GET", "POST"])
def editar(identificador):
    if request.method == "POST":
        entrada = leer_formulario()
        try:
            api_cliente.actualizar(RECURSO, identificador, entrada)
            flash("Entrada actualizada. Los balances fueron recalculados.", "success")
            return redirect(url_for(".lista"))
        except ErrorApi as error:
            flash(str(error), "danger")
    else:
        try:
            entrada = api_cliente.obtener_por_id(RECURSO, identificador)
        except ErrorApi as error:
            flash(str(error), "danger")
            return redirect(url_for(".lista"))

    entrada["id"] = identificador
    return mostrar_formulario(entrada, "Editar entrada")


@modulo_entradas.route("/<int:identificador>/eliminar", methods=["POST"])
def eliminar(identificador):
    try:
        api_cliente.eliminar(RECURSO, identificador)
        flash("Entrada eliminada. Su efecto en el balance fue revertido.", "success")
    except ErrorApi as error:
        flash(str(error), "danger")
    return redirect(url_for(".lista"))
