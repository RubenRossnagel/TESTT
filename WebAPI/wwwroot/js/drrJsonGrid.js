// Preferencias de grilla (orden, anchos, visibilidad) en localStorage del navegador.
window.drrJsonGrid = {
    loadLayout: function (key) {
        try {
            return localStorage.getItem('drrGrid_' + key);
        } catch (e) {
            return null;
        }
    },
    saveLayout: function (key, json) {
        try {
            if (json == null)
                localStorage.removeItem('drrGrid_' + key);
            else
                localStorage.setItem('drrGrid_' + key, json);
        } catch (e) {
            // ignorar cuota o modo privado
        }
    }
};
