"""Catálogo de Cuentas Contables: resumen por tipo de cuenta y CRUD."""
from flask import Blueprint, flash, redirect, render_template, request, url_for

import api_cliente
from api_cliente import ErrorApi

modulo_cuentas_contables = Blueprint("cuentas_contables", __name__, url_prefix="/cuentas-contables")
RECURSO = "cuentas-contables"


def leer_formulario():
    cuenta_mayor = request.form.get("cuentaMayorId")
    return {
        "descripcion": request.form.get("descripcion", "").strip(),
        "tipoCuentaId": int(request.form.get("tipoCuentaId") or 0),
        "permiteTransacciones": "permiteTransacciones" in request.form,
        "nivel": int(request.form.get("nivel") or 1),
        "cuentaMayorId": int(cuenta_mayor) if cuenta_mayor else None,
        "balance": float(request.form.get("balance") or 0),
        "estado": "estado" in request.form,
    }


def ordenar_como_arbol(cuentas):
    """
    Ordena las cuentas para que cada subcuenta aparezca debajo de su cuenta mayor.
    Agrega a cada cuenta:
      - "profundidad": 0, 1, 2... (para la sangría en la tabla)
      - "balanceTotal": su balance más el de todas sus subcuentas
    """
    ids_existentes = {cuenta["id"] for cuenta in cuentas}
    hijas_por_cuenta = {}
    for cuenta in cuentas:
        hijas_por_cuenta.setdefault(cuenta["cuentaMayorId"], []).append(cuenta)

    resultado = []

    def agregar(cuenta, profundidad):
        cuenta["profundidad"] = profundidad
        resultado.append(cuenta)
        total = cuenta["balance"]
        for hija in hijas_por_cuenta.get(cuenta["id"], []):
            total += agregar(hija, profundidad + 1)
        cuenta["balanceTotal"] = total
        return total

    # Las cuentas raíz son las que no tienen cuenta mayor (o cuya cuenta mayor no existe).
    for cuenta in cuentas:
        if cuenta["cuentaMayorId"] not in ids_existentes:
            agregar(cuenta, 0)

    return resultado


def resumen_por_tipo(cuentas, tipos_cuenta):
    """Suma los balances de las cuentas agrupados por tipo de cuenta."""
    resumen = []
    for tipo in tipos_cuenta:
        cuentas_del_tipo = [c for c in cuentas if c["tipoCuentaId"] == tipo["id"]]
        resumen.append({
            "descripcion": tipo["descripcion"],
            "total": sum(c["balance"] for c in cuentas_del_tipo),
        })
    return resumen


def mostrar_formulario(cuenta, titulo, identificador=None):
    """Carga las listas de selección (tipos de cuenta y cuentas mayores) y muestra el formulario."""
    try:
        tipos_cuenta = api_cliente.obtener_todos("tipos-cuenta")
        cuentas = api_cliente.obtener_todos(RECURSO)
    except ErrorApi as error:
        flash(str(error), "danger")
        tipos_cuenta, cuentas = [], []

    # Una cuenta no puede ser su propia cuenta mayor.
    cuentas_mayores = [c for c in cuentas if c["id"] != identificador]

    return render_template("cuentas_contables/formulario.html", cuenta=cuenta, titulo=titulo,
                           tipos_cuenta=tipos_cuenta, cuentas_mayores=cuentas_mayores)


@modulo_cuentas_contables.route("/")
def lista():
    try:
        cuentas = api_cliente.obtener_todos(RECURSO)
        tipos_cuenta = api_cliente.obtener_todos("tipos-cuenta")
    except ErrorApi as error:
        flash(str(error), "danger")
        cuentas, tipos_cuenta = [], []

    return render_template("cuentas_contables/lista.html",
                           cuentas=ordenar_como_arbol(cuentas),
                           resumen=resumen_por_tipo(cuentas, tipos_cuenta))


@modulo_cuentas_contables.route("/nueva", methods=["GET", "POST"])
def nueva():
    cuenta = {"descripcion": "", "tipoCuentaId": None, "permiteTransacciones": True, "nivel": 1,
              "cuentaMayorId": None, "balance": 0, "estado": True}

    if request.method == "POST":
        cuenta = leer_formulario()
        try:
            api_cliente.crear(RECURSO, cuenta)
            flash("Cuenta contable creada correctamente.", "success")
            return redirect(url_for(".lista"))
        except ErrorApi as error:
            flash(str(error), "danger")

    return mostrar_formulario(cuenta, "Nueva cuenta contable")


@modulo_cuentas_contables.route("/<int:identificador>/editar", methods=["GET", "POST"])
def editar(identificador):
    if request.method == "POST":
        cuenta = leer_formulario()
        try:
            api_cliente.actualizar(RECURSO, identificador, cuenta)
            flash("Cuenta contable actualizada correctamente.", "success")
            return redirect(url_for(".lista"))
        except ErrorApi as error:
            flash(str(error), "danger")
    else:
        try:
            cuenta = api_cliente.obtener_por_id(RECURSO, identificador)
        except ErrorApi as error:
            flash(str(error), "danger")
            return redirect(url_for(".lista"))

    return mostrar_formulario(cuenta, "Editar cuenta contable", identificador)


@modulo_cuentas_contables.route("/<int:identificador>/eliminar", methods=["POST"])
def eliminar(identificador):
    try:
        api_cliente.eliminar(RECURSO, identificador)
        flash("Cuenta contable eliminada correctamente.", "success")
    except ErrorApi as error:
        flash(str(error), "danger")
    return redirect(url_for(".lista"))
