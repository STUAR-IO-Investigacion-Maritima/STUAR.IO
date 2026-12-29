// Conserva los estilos que los scripts añaden a <head>, en particular los de Google Maps.
//
// Al navegar dentro de la web, Blazor no recarga la página: sincroniza <head> con el de la página nueva y borra lo que
// no venga del servidor. Google Maps añade sus estilos una sola vez por carga de la página (los de las fichas, la
// primera vez que se abre una), así que, sin ellos, la ficha de una batea salía sin fondo y descolocada, y los
// controles del mapa, mal dibujados.
//
// Ninguna página genera elementos <style> propios (los estilos de la web van en hojas <link>), así que todo <style> que
// aparece en <head> lo ha puesto un script: si la sincronización lo quita, se vuelve a añadir en el mismo orden.
// Solo lo carga la web: la app no usa la navegación de Blazor que sincroniza <head>.
(() => {
    const injected = new Set();
    new MutationObserver(records => {
        for (const record of records) {
            for (const node of record.addedNodes) {
                if (node.nodeName === "STYLE") {
                    injected.add(node);
                }
            }
            for (const node of record.removedNodes) {
                if (injected.has(node) && !node.isConnected) {
                    document.head.appendChild(node);
                }
            }
        }
    }).observe(document.head, { childList: true });
})();
