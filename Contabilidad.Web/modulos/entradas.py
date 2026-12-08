"""Entradas Contables: registro por asiento (partida doble) y consulta de los movimientos sobre las cuentas."""
from datetime import date

from flask import Blueprint, flash, redirect, render_template, request, url_for

import api_cliente
from api_cliente import ErrorApi

modulo_entradas = Blueprint("entradas", __name__, url_prefix="/entradas")
RECURSO = "entradas-contables"
RECURSO_ASIENTOS = "asientos"
NOMBRES_FILTROS = ["numeroAsiento", "cuentaId", "sistemaAuxiliarId", "tipoMovimiento", "desde", "hasta"]


def leer_formulario():
    """Datos comunes del asiento y sus movimientos (una fila por movimiento; las filas vacías se ignoran)."""
    cuentas = request.form.getlist("cuentaContableId")
    tipos = request.form.getlist("tipoMovimiento")
    montos = request.form.getlist("monto")

    lineas = []
    for cuenta, tipo, monto in zip(cuentas, tipos, montos):
        if not cuenta and not monto:
            continue
        lineas.append({
            "cuentaContableId": int(cuenta or 0),
            "tipoMovimiento": tipo or "DB",
            "monto": float(monto or 0),
        })

    return {
        "descripcion": request.form.get("descripcion", "").strip(),
        "sistemaAuxiliarId": int(request.form.get("sistemaAuxiliarId") or 0),
        "fechaAsiento": request.form.get("fechaAsiento") or date.today().isoformat(),
        "estado": "estado" in request.form,
        "lineas": lineas,
    }


def asiento_vacio():
    return {"descripcion": "", "sistemaAuxiliarId": 1, "fechaAsiento": date.today().isoformat(), "estado": True,
            "lineas": [{"cuentaContableId": None, "tipoMovimiento": "DB", "monto": ""},
                       {"cuentaContableId": None, "tipoMovimiento": "CR", "monto": ""}]}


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


def mostrar_formulario(asiento, titulo):
    cuentas, sistemas = cargar_listas()
    # Siempre se muestran al menos 2 filas de movimientos.
    while len(asiento["lineas"]) < 2:
        asiento["lineas"].append({"cuentaContableId": None, "tipoMovimiento": "DB", "monto": ""})
    return render_template("entradas/formulario.html", asiento=asiento, titulo=titulo,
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

    if any("numeroAsiento" not in entrada for entrada in entradas):
        flash("La API en ejecución es de una versión anterior (no envía el número de asiento). "
              "Deténgala y vuelva a ejecutar dotnet run para poder registrar y editar asientos.", "warning")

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
    asiento = asiento_vacio()

    if request.method == "POST":
        asiento = leer_formulario()
        try:
            resultado = api_cliente.crear(RECURSO_ASIENTOS, asiento)
            flash(f"Asiento #{resultado['numeroAsiento']} registrado. Los balances de las cuentas fueron actualizados.",
                  "success")
            return redirect(url_for(".lista"))
        except ErrorApi as error:
            flash(str(error), "danger")

    return mostrar_formulario(asiento, "Registrar asiento")


@modulo_entradas.route("/asiento/<int:numero>/editar", methods=["GET", "POST"])
def editar(numero):
    if request.method == "POST":
        asiento = leer_formulario()
        try:
            api_cliente.actualizar(RECURSO_ASIENTOS, numero, asiento)
            flash(f"Asiento #{numero} actualizado. Los balances fueron recalculados.", "success")
            return redirect(url_for(".lista"))
        except ErrorApi as error:
            flash(str(error), "danger")
    else:
        try:
            asiento = api_cliente.obtener_por_id(RECURSO_ASIENTOS, numero)
        except ErrorApi as error:
            flash(str(error), "danger")
            return redirect(url_for(".lista"))

    asiento["numeroAsiento"] = numero
    return mostrar_formulario(asiento, f"Editar asiento #{numero}")


@modulo_entradas.route("/asiento/<int:numero>/eliminar", methods=["POST"])
def eliminar(numero):
    try:
        api_cliente.eliminar(RECURSO_ASIENTOS, numero)
        flash(f"Asiento #{numero} eliminado. Su efecto en los balances fue revertido.", "success")
    except ErrorApi as error:
        flash(str(error), "danger")
    return redirect(url_for(".lista"))
