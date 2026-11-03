"""Gestión de Sistemas Auxiliares (CRUD)."""
from flask import Blueprint, flash, redirect, render_template, request, url_for

import api_cliente
from api_cliente import ErrorApi

modulo_sistemas_auxiliares = Blueprint("sistemas_auxiliares", __name__, url_prefix="/sistemas-auxiliares")
RECURSO = "sistemas-auxiliares"


def leer_formulario():
    return {
        "nombre": request.form.get("nombre", "").strip(),
        "estado": "estado" in request.form,
    }


@modulo_sistemas_auxiliares.route("/")
def lista():
    try:
        sistemas = api_cliente.obtener_todos(RECURSO)
        entradas = api_cliente.obtener_todos("entradas-contables")
    except ErrorApi as error:
        flash(str(error), "danger")
        sistemas, entradas = [], []

    # Cuántas entradas generó cada sistema y por cuánto dinero.
    for sistema in sistemas:
        entradas_del_sistema = [e for e in entradas if e["sistemaAuxiliarId"] == sistema["id"] and e["estado"]]
        sistema["cantidadEntradas"] = len(entradas_del_sistema)
        sistema["montoTotal"] = sum(e["monto"] for e in entradas_del_sistema)

    return render_template("sistemas_auxiliares/lista.html", sistemas=sistemas)


@modulo_sistemas_auxiliares.route("/nuevo", methods=["GET", "POST"])
def nuevo():
    sistema = {"nombre": "", "estado": True}

    if request.method == "POST":
        sistema = leer_formulario()
        try:
            api_cliente.crear(RECURSO, sistema)
            flash("Sistema auxiliar creado correctamente.", "success")
            return redirect(url_for(".lista"))
        except ErrorApi as error:
            flash(str(error), "danger")

    return render_template("sistemas_auxiliares/formulario.html", sistema=sistema, titulo="Nuevo sistema auxiliar")


@modulo_sistemas_auxiliares.route("/<int:identificador>/editar", methods=["GET", "POST"])
def editar(identificador):
    if request.method == "POST":
        sistema = leer_formulario()
        try:
            api_cliente.actualizar(RECURSO, identificador, sistema)
            flash("Sistema auxiliar actualizado correctamente.", "success")
            return redirect(url_for(".lista"))
        except ErrorApi as error:
            flash(str(error), "danger")
    else:
        try:
            sistema = api_cliente.obtener_por_id(RECURSO, identificador)
        except ErrorApi as error:
            flash(str(error), "danger")
            return redirect(url_for(".lista"))

    return render_template("sistemas_auxiliares/formulario.html", sistema=sistema, titulo="Editar sistema auxiliar")


@modulo_sistemas_auxiliares.route("/<int:identificador>/eliminar", methods=["POST"])
def eliminar(identificador):
    try:
        api_cliente.eliminar(RECURSO, identificador)
        flash("Sistema auxiliar eliminado correctamente.", "success")
    except ErrorApi as error:
        flash(str(error), "danger")
    return redirect(url_for(".lista"))
