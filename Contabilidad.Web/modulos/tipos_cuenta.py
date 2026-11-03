"""Gestión de Tipos de Cuenta (CRUD)."""
from flask import Blueprint, flash, redirect, render_template, request, url_for

import api_cliente
from api_cliente import ErrorApi

modulo_tipos_cuenta = Blueprint("tipos_cuenta", __name__, url_prefix="/tipos-cuenta")
RECURSO = "tipos-cuenta"


def leer_formulario():
    return {
        "descripcion": request.form.get("descripcion", "").strip(),
        "origen": request.form.get("origen", "DB"),
        "estado": "estado" in request.form,
    }


@modulo_tipos_cuenta.route("/")
def lista():
    """La lista de tipos de cuenta se muestra en la página de Parámetros."""
    return redirect(url_for("parametros.inicio") + "#tipos-cuenta")


@modulo_tipos_cuenta.route("/nuevo", methods=["GET", "POST"])
def nuevo():
    tipo_cuenta = {"descripcion": "", "origen": "DB", "estado": True}

    if request.method == "POST":
        tipo_cuenta = leer_formulario()
        try:
            api_cliente.crear(RECURSO, tipo_cuenta)
            flash("Tipo de cuenta creado correctamente.", "success")
            return redirect(url_for(".lista"))
        except ErrorApi as error:
            flash(str(error), "danger")

    return render_template("tipos_cuenta/formulario.html", tipo_cuenta=tipo_cuenta, titulo="Nuevo tipo de cuenta")


@modulo_tipos_cuenta.route("/<int:identificador>/editar", methods=["GET", "POST"])
def editar(identificador):
    if request.method == "POST":
        tipo_cuenta = leer_formulario()
        try:
            api_cliente.actualizar(RECURSO, identificador, tipo_cuenta)
            flash("Tipo de cuenta actualizado correctamente.", "success")
            return redirect(url_for(".lista"))
        except ErrorApi as error:
            flash(str(error), "danger")
    else:
        try:
            tipo_cuenta = api_cliente.obtener_por_id(RECURSO, identificador)
        except ErrorApi as error:
            flash(str(error), "danger")
            return redirect(url_for(".lista"))

    return render_template("tipos_cuenta/formulario.html", tipo_cuenta=tipo_cuenta, titulo="Editar tipo de cuenta")


@modulo_tipos_cuenta.route("/<int:identificador>/eliminar", methods=["POST"])
def eliminar(identificador):
    try:
        api_cliente.eliminar(RECURSO, identificador)
        flash("Tipo de cuenta eliminado correctamente.", "success")
    except ErrorApi as error:
        flash(str(error), "danger")
    return redirect(url_for(".lista"))
