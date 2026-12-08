// Ventana de confirmación para eliminar: toma la URL y el nombre del botón que la abrió.
const modalEliminar = document.getElementById("modalEliminar");
modalEliminar.addEventListener("show.bs.modal", function (evento) {
    const boton = evento.relatedTarget;
    document.getElementById("formularioEliminar").action = boton.dataset.url;
    document.getElementById("nombreAEliminar").textContent = boton.dataset.nombre;
});

// Buscador: oculta las filas (o tarjetas) que no contienen el texto escrito.
document.querySelectorAll("[data-filtro]").forEach(function (campo) {
    const zona = document.getElementById(campo.dataset.filtro);
    const elementos = zona.querySelectorAll("tbody tr, .elemento-filtrable");
    campo.addEventListener("input", function () {
        const texto = campo.value.toLowerCase();
        elementos.forEach(function (elemento) {
            elemento.hidden = !elemento.textContent.toLowerCase().includes(texto);
        });
    });
});

// Los mensajes de éxito se cierran solos después de 5 segundos.
document.querySelectorAll(".alert-success.alert-dismissible").forEach(function (alerta) {
    setTimeout(function () { bootstrap.Alert.getOrCreateInstance(alerta).close(); }, 5000);
});
