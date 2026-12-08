"""
Inicio y cierre de sesión. La API verifica usuario y contraseña y devuelve un token;
el token, el nombre y el rol se guardan en la sesión de Flask.
Roles: "Contador" puede crear, modificar y eliminar; "Operador" solo consulta.
"""
from flask import Blueprint, flash, redirect, render_template, request, session, url_for

import api_cliente
from api_cliente import ErrorApi

modulo_autenticacion = Blueprint("autenticacion", __name__)

ROL_CONTADOR = "Contador"


def es_contador():
    """True si el usuario que inició sesión puede modificar datos. Se usa en las plantillas para ocultar botones."""
    return session.get("rol") == ROL_CONTADOR


@modulo_autenticacion.route("/iniciar-sesion", methods=["GET", "POST"])
def iniciar_sesion():
    nombre_usuario = ""
    if request.method == "POST":
        nombre_usuario = request.form.get("nombreUsuario", "").strip()
        try:
            usuario = api_cliente.iniciar_sesion(nombre_usuario, request.form.get("clave", ""))
            session.clear()
            session.update(usuario)
            flash(f"Bienvenido, {usuario['nombreCompleto']} ({usuario['rol']}).", "success")
            return redirect(url_for("inicio"))
        except ErrorApi as error:
            flash(str(error), "danger")

    return render_template("iniciar_sesion.html", nombre_usuario=nombre_usuario)


@modulo_autenticacion.route("/registrarse", methods=["GET", "POST"])
def registrarse():
    """Crea una cuenta nueva. Siempre queda como Operador; un Contador puede cambiarle el rol en Usuarios."""
    datos = {"nombreUsuario": "", "nombreCompleto": ""}
    if request.method == "POST":
        datos = {"nombreUsuario": request.form.get("nombreUsuario", "").strip(),
                 "nombreCompleto": request.form.get("nombreCompleto", "").strip()}
        clave = request.form.get("clave", "")
        if clave != request.form.get("confirmarClave", ""):
            flash("Las contraseñas no coinciden.", "danger")
        else:
            try:
                api_cliente.registrarse(datos["nombreUsuario"], datos["nombreCompleto"], clave)
                flash("Cuenta creada con el rol Operador (solo consulta). Ya puede iniciar sesión.", "success")
                return redirect(url_for(".iniciar_sesion"))
            except ErrorApi as error:
                flash(str(error), "danger")

    return render_template("registrarse.html", datos=datos)


@modulo_autenticacion.route("/perfil", methods=["GET", "POST"])
def perfil():
    """Mi perfil: cualquier usuario puede cambiar su nombre, su usuario y su contraseña (el rol no)."""
    if request.method == "POST":
        clave_nueva = request.form.get("claveNueva", "")
        datos = {"nombreCompleto": request.form.get("nombreCompleto", "").strip(),
                 "nombreUsuario": request.form.get("nombreUsuario", "").strip(),
                 "claveActual": request.form.get("claveActual", ""),
                 "claveNueva": clave_nueva or None}
        if clave_nueva != request.form.get("confirmarClave", ""):
            flash("La contraseña nueva y su confirmación no coinciden.", "danger")
        else:
            try:
                usuario = api_cliente.actualizar_perfil(datos)
                session["nombreUsuario"] = usuario["nombreUsuario"]
                session["nombreCompleto"] = usuario["nombreCompleto"]
                flash("Sus datos fueron actualizados." + (" La contraseña fue cambiada." if clave_nueva else ""), "success")
                return redirect(url_for(".perfil"))
            except ErrorApi as error:
                flash(str(error), "danger")
        usuario = {**datos, "rol": session.get("rol")}
    else:
        try:
            usuario = api_cliente.obtener_perfil()
        except ErrorApi as error:
            flash(str(error), "danger")
            return redirect(url_for("inicio"))

    return render_template("perfil.html", usuario=usuario)


@modulo_autenticacion.route("/cerrar-sesion")
def cerrar_sesion():
    session.clear()
    flash("Sesión cerrada.", "info")
    return redirect(url_for(".iniciar_sesion"))
