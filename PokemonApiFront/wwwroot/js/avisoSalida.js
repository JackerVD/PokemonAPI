let activo = false;

function manejarCierre(evento) {
    if (!activo) {
        return;
    }

    evento.preventDefault();
    evento.returnValue = '';
    return '';
}

export function establecer(valor) {
    activo = valor;
}

export function iniciar() {
    window.addEventListener('beforeunload', manejarCierre);
}

export function detener() {
    activo = false;
    window.removeEventListener('beforeunload', manejarCierre);
}