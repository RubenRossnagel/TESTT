/**
 * Escape global para modales Blazor (pila gestionada en ModalEscapeStack).
 */
(function () {
    var dotNetRef = null;
    var handler = null;

    function onKeyDown(e) {
        if (e.key !== 'Escape' && e.key !== 'Esc')
            return;
        if (!dotNetRef)
            return;
        e.preventDefault();
        dotNetRef.invokeMethodAsync('OnEscapeKey');
    }

    window.drrModalEscape = {
        register: function (ref) {
            dotNetRef = ref;
            if (handler)
                return;
            handler = onKeyDown;
            document.addEventListener('keydown', handler, true);
        },
        unregister: function () {
            dotNetRef = null;
            if (handler) {
                document.removeEventListener('keydown', handler, true);
                handler = null;
            }
        }
    };
})();
