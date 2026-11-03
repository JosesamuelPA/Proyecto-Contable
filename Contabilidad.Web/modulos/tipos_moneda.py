"""Gestión de Tipos de Moneda (CRUD)."""
from flask import Blueprint, flash, redirect, render_template, request, url_for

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
