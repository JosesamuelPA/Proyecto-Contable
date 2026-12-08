"""Usuarios: el Contador ve la lista y cambia el rol (Contador u Operador) de cada usuario."""
from flask import Blueprint, flash, redirect, render_template, request, session, url_for

import api_cliente
from api_cliente import ErrorApi
from modulos.autenticacion import es_contador

modulo_usuarios = Blueprint("usuarios", __name__, url_prefix="/usuarios")
RECURSO = "usuarios"


@modulo_usuarios.route("/")
def lista():
    if not es_contador():
        flash("Solo el Contador puede administrar usuarios.", "warning")
        return redirect(url_for("inicio"))

    try:
        usuarios = api_cliente.obtener_todos(RECURSO)
    except ErrorApi as error:
        flash(str(error), "danger")
        usuarios = []
    return render_template("usuarios/lista.html", usuarios=usuarios, usuario_actual=session.get("nombreUsuario"))


@modulo_usuarios.route("/<int:identificador>/rol", methods=["POST"])
def cambiar_rol(identificador):
    rol = request.form.get("rol", "")
    try:
        api_cliente.cambiar_rol(identificador, rol)
        flash(f"Rol cambiado a {rol}. El cambio aplica la próxima vez que ese usuario inicie sesión.", "success")
    except ErrorApi as error:
        flash(str(error), "danger")
    return redirect(url_for(".lista"))
