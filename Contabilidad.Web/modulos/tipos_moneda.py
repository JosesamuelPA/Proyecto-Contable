"""Gestión de Tipos de Moneda (CRUD)."""
from flask import Blueprint, flash, redirect, render_template, request, session, url_for

import api_cliente
from api_cliente import ErrorApi

modulo_tipos_moneda = Blueprint("tipos_moneda", __name__, url_prefix="/tipos-moneda")
RECURSO = "tipos-moneda"


def leer_formulario():
    return {
        "descripcion": request.form.get("descripcion", "").strip(),
        "ultimaTasaCambiaria": float(request.form.get("ultimaTasaCambiaria") or 0),
        "estado": "estado" in request.form,
    }


@modulo_tipos_moneda.route("/")
def lista():
    """La lista de monedas se muestra en la página de Parámetros."""
    return redirect(url_for("parametros.inicio") + "#tipos-moneda")


@modulo_tipos_moneda.route("/<int:identificador>/tasa", methods=["POST"])
def cambiar_tasa(identificador):
    """Actualiza solo la tasa cambiaria desde la página de Parámetros."""
    try:
        moneda = api_cliente.obtener_por_id(RECURSO, identificador)
        moneda["ultimaTasaCambiaria"] = float(request.form.get("ultimaTasaCambiaria") or 0)
        api_cliente.actualizar(RECURSO, identificador, moneda)
        flash(f"Tasa de {moneda['descripcion']} actualizada a {moneda['ultimaTasaCambiaria']:,.4f}.", "success")
    except ErrorApi as error:
        flash(str(error), "danger")
    return redirect(url_for(".lista"))


@modulo_tipos_moneda.route("/actualizar-tasas", methods=["POST"])
def actualizar_tasas():
    """
    Trae las tasas del WS de tasa de cambio (a través de la API) desde la página de Parámetros.
    Las monedas que no se pudieron actualizar conservan la última tasa guardada en la base de datos.
    El resultado de cada moneda se guarda en la sesión para mostrarlo en la tabla.
    """
    try:
        resultados = api_cliente.actualizar_tasas()
        session["resultado_tasas"] = {resultado["descripcion"]: resultado for resultado in resultados}

        actualizadas = sum(1 for resultado in resultados if resultado["actualizada"])
        if actualizadas == len(resultados):
            flash("Se actualizaron todas las tasas desde el WS.", "success")
        elif actualizadas == 0:
            flash("No se pudo actualizar ninguna tasa desde el WS. Se mantienen las últimas tasas guardadas.", "warning")
        else:
            flash(f"Se actualizaron {actualizadas} de {len(resultados)} tasas desde el WS. "
                  "Las demás mantienen la última tasa guardada.", "warning")
    except ErrorApi as error:
        flash(str(error), "danger")
    return redirect(url_for(".lista"))


@modulo_tipos_moneda.route("/nuevo", methods=["GET", "POST"])
def nuevo():
    moneda = {"descripcion": "", "ultimaTasaCambiaria": 1, "estado": True}

    if request.method == "POST":
        moneda = leer_formulario()
        try:
            api_cliente.crear(RECURSO, moneda)
            flash("Tipo de moneda creado correctamente.", "success")
            return redirect(url_for(".lista"))
        except ErrorApi as error:
            flash(str(error), "danger")

    return render_template("tipos_moneda/formulario.html", moneda=moneda, titulo="Nuevo tipo de moneda")


@modulo_tipos_moneda.route("/<int:identificador>/editar", methods=["GET", "POST"])
def editar(identificador):
    if request.method == "POST":
        moneda = leer_formulario()
        try:
            api_cliente.actualizar(RECURSO, identificador, moneda)
            flash("Tipo de moneda actualizado correctamente.", "success")
            return redirect(url_for(".lista"))
        except ErrorApi as error:
            flash(str(error), "danger")
    else:
        try:
            moneda = api_cliente.obtener_por_id(RECURSO, identificador)
        except ErrorApi as error:
            flash(str(error), "danger")
            return redirect(url_for(".lista"))

    return render_template("tipos_moneda/formulario.html", moneda=moneda, titulo="Editar tipo de moneda")


@modulo_tipos_moneda.route("/<int:identificador>/eliminar", methods=["POST"])
def eliminar(identificador):
    try:
        api_cliente.eliminar(RECURSO, identificador)
        flash("Tipo de moneda eliminado correctamente.", "success")
    except ErrorApi as error:
        flash(str(error), "danger")
    return redirect(url_for(".lista"))
