// Mapa de la costa de Stuar.io sobre Google Maps.
//
// Los elementos singulares (de momento, las bateas de cultivo de mejillón) son miles de puntos, así que no se
// crea un marcador por elemento: se pintan todos en un único lienzo (canvas) superpuesto al mapa y los clics se
// resuelven buscando el punto más cercano al cursor. Las áreas (polígonos de bateas) son pocas y se dibujan como
// polígonos de Google Maps.

// Encuadre inicial: las Rías Baixas, de Muros-Noia a Baiona, donde están casi todas las bateas.
const RIAS_BAIXAS = { south: 42.10, west: -9.10, north: 42.82, east: -8.60 };
const RIAS_BAIXAS_CENTER = { lat: (RIAS_BAIXAS.south + RIAS_BAIXAS.north) / 2, lng: (RIAS_BAIXAS.west + RIAS_BAIXAS.east) / 2 };

// Estilos del mapa base en la paleta verde de la web (sin Map ID, estilos JSON clásicos).
const MAP_STYLES = [
    { featureType: "water", elementType: "geometry", stylers: [{ color: "#c9e4d6" }] },
    { featureType: "water", elementType: "labels.text.fill", stylers: [{ color: "#145c3b" }] },
    { featureType: "landscape", elementType: "geometry", stylers: [{ color: "#f3f6f2" }] },
    { featureType: "poi", stylers: [{ visibility: "off" }] },
    { featureType: "transit", stylers: [{ visibility: "off" }] },
    { featureType: "road", elementType: "geometry", stylers: [{ color: "#ffffff" }] },
    { featureType: "road", elementType: "labels.icon", stylers: [{ visibility: "off" }] },
    { featureType: "road.highway", elementType: "geometry", stylers: [{ color: "#e2ece5" }] },
    { featureType: "administrative", elementType: "geometry.stroke", stylers: [{ color: "#8fd1a8" }] },
];

// Aspecto de cada tipo de elemento.
const KIND_STYLES = {
    MusselRaft: {
        label: "Batea de cultivo de mejillón", plural: "Bateas de cultivo de mejillón", fill: "#0b3b2a", stroke: "#ffffff",
    },
    MusselRaftPolygon: {
        label: "Polígono de bateas", plural: "Polígonos de bateas", fill: "#34a86c", stroke: "#1f7a4d", area: true,
    },
    // Zona de producción de moluscos (Orden APA/827/2025): color arena, distinto de los estados del INTECMAR.
    ProductionZone: {
        label: "Zona de producción de bivalvos", plural: "Zonas de producción de bivalvos", fill: "#c08a4d", stroke: "#8a5a22",
        area: true, fillOpacity: .1, strokeWeight: 2, zIndex: 0,
    },
    WeatherStation: {
        label: "Estación meteorológica", plural: "Estaciones meteorológicas", fill: "#1565c0", stroke: "#ffffff",
        staleFill: "#7b8a83", station: true, shape: "circle",
    },
    Platform: {
        label: "Plataforma océano-meteorológica", plural: "Boyas y plataformas", fill: "#6a1b9a", stroke: "#ffffff",
        staleFill: "#7b8a83", station: true, shape: "diamond",
    },
};

/** Radio de las estaciones, fijo: son pocas y deben verse a cualquier zoom. */
const STATION_RADIUS = 7;
// Estado de los polígonos de bateas según el INTECMAR (solo en Observación). «fill» colorea el polígono;
// «dot», las bateas que contiene, para que el estado se vea también con poco zoom.
const STATUS_STYLES = {
    Open: { label: "Abierto", fill: "#26905b", stroke: "#1f7a4d", dot: "#1f7a4d" },
    PartiallyClosed: { label: "Parcialmente cerrado", fill: "#e09b00", stroke: "#a86f00", dot: "#b77900" },
    Closed: { label: "Cerrado", fill: "#d32f2f", stroke: "#a31515", dot: "#b71c1c" },
    Unknown: { label: "Sin datos del INTECMAR", fill: "#8a9a92", stroke: "#5d6f66", dot: "#5d6f66" },
};
const STATUS_ORDER = ["Open", "PartiallyClosed", "Closed", "Unknown"];

// Plazos de la predicción de MeteoSIX (Predicción), en horas desde ahora.
const HORIZONS = [
    { hours: 0, label: "Ahora" },
    { hours: 12, label: "12 h" },
    { hours: 24, label: "24 h" },
    { hours: 48, label: "48 h" },
    { hours: 72, label: "72 h" },
];

const FORECAST_MESSAGES = {
    notConfigured: "La predicción de MeteoSIX no está disponible: falta configurar la clave de acceso.",
    noData: "MeteoSIX no da predicción para este punto en este momento.",
    unavailable: "No se ha podido consultar MeteoSIX. Inténtalo de nuevo más tarde.",
};

const DEFAULT_STYLE = { label: "Elemento de la costa", plural: "Elementos de la costa", fill: "#145c3b", stroke: "#ffffff" };

/** Google ha rechazado la clave (dominio no autorizado…): no cambia sin recargar la página. */
let authFailed = false;
let loaderPromise = null;

/** Carga la API de Google Maps una sola vez (cargador oficial de importación dinámica de bibliotecas). */
function loadGoogleMaps(apiKey) {
    if (window.google?.maps?.importLibrary) {
        return Promise.resolve();
    }
    if (loaderPromise) {
        return loaderPromise;
    }

    loaderPromise = new Promise((resolve, reject) => {
        const callbackName = "__stuarGoogleMapsReady";
        window[callbackName] = () => {
            delete window[callbackName];
            resolve();
        };

        const params = new URLSearchParams({
            key: apiKey,
            v: "weekly",
            language: "es",
            region: "ES",
            loading: "async",
            callback: callbackName,
        });

        const script = document.createElement("script");
        script.src = `https://maps.googleapis.com/maps/api/js?${params}`;
        script.async = true;
        script.onerror = () => {
            loaderPromise = null;
            reject(new Error("No se ha podido cargar Google Maps."));
        };
        document.head.appendChild(script);
    });

    return loaderPromise;
}

/** Radio del punto en píxeles según el zoom: a escala real una batea mide unos 20 × 27 m. */
function radiusForZoom(zoom) {
    if (zoom <= 9) return 1.6;
    if (zoom <= 11) return 2.4;
    if (zoom <= 13) return 3.5;
    if (zoom <= 15) return 5;
    return 7;
}

/**
 * Estación con borde blanco y un punto central, para distinguirla de las bateas: círculo (estaciones de tierra)
 * o rombo (boyas y plataformas en el mar).
 */
function drawStation(ctx, x, y, fill, shape) {
    ctx.save();
    ctx.shadowColor = "rgba(0, 0, 0, .35)";
    ctx.shadowBlur = 3;
    ctx.beginPath();
    if (shape === "diamond") {
        const r = STATION_RADIUS + 2;
        ctx.moveTo(x, y - r);
        ctx.lineTo(x + r, y);
        ctx.lineTo(x, y + r);
        ctx.lineTo(x - r, y);
        ctx.closePath();
    } else {
        ctx.arc(x, y, STATION_RADIUS, 0, Math.PI * 2);
    }
    ctx.fillStyle = fill;
    ctx.fill();
    ctx.restore();
    ctx.lineWidth = 2;
    ctx.strokeStyle = "#ffffff";
    ctx.stroke();
    ctx.beginPath();
    ctx.arc(x, y, 2.2, 0, Math.PI * 2);
    ctx.fillStyle = "#ffffff";
    ctx.fill();
}

function createPointsLayer(google) {
    return class PointsLayer extends google.maps.OverlayView {
        constructor(features) {
            super();
            // Las estaciones se pintan al final, encima de las bateas.
            const isStation = f => KIND_STYLES[f.kind]?.station === true;
            this.features = [...features.filter(f => !isStation(f)), ...features.filter(isStation)]
                .map(f => ({ ...f, latLng: new google.maps.LatLng(f.latitude, f.longitude) }));
            this.screen = [];
            this.canvas = null;
        }

        onAdd() {
            this.canvas = document.createElement("canvas");
            this.canvas.style.position = "absolute";
            this.canvas.style.pointerEvents = "none";
            this.getPanes().overlayLayer.appendChild(this.canvas);
        }

        onRemove() {
            this.canvas?.remove();
            this.canvas = null;
        }

        draw() {
            const map = this.getMap();
            const projection = this.getProjection();
            const bounds = map?.getBounds();
            if (!this.canvas || !projection || !bounds) {
                return;
            }

            const mapDiv = map.getDiv();
            const width = mapDiv.offsetWidth;
            const height = mapDiv.offsetHeight;
            const ratio = window.devicePixelRatio || 1;

            // Esquina superior izquierda del área visible, en coordenadas del panel del mapa.
            const ne = projection.fromLatLngToDivPixel(bounds.getNorthEast());
            const sw = projection.fromLatLngToDivPixel(bounds.getSouthWest());
            const left = sw.x;
            const top = ne.y;

            Object.assign(this.canvas.style, { left: `${left}px`, top: `${top}px`, width: `${width}px`, height: `${height}px` });
            this.canvas.width = Math.round(width * ratio);
            this.canvas.height = Math.round(height * ratio);

            const ctx = this.canvas.getContext("2d");
            ctx.setTransform(ratio, 0, 0, ratio, 0, 0);
            ctx.clearRect(0, 0, width, height);

            const radius = radiusForZoom(map.getZoom());
            const withStroke = radius >= 3;
            this.radius = radius;
            this.screen = [];

            for (const feature of this.features) {
                const p = projection.fromLatLngToDivPixel(feature.latLng);
                const x = p.x - left;
                const y = p.y - top;
                if (x < -radius || y < -radius || x > width + radius || y > height + radius) {
                    continue;
                }

                const style = KIND_STYLES[feature.kind] ?? DEFAULT_STYLE;
                if (style.station) {
                    drawStation(ctx, x, y, feature.stale ? style.staleFill : style.fill, style.shape);
                    this.screen.push({ x: p.x, y: p.y, feature, station: true });
                    continue;
                }
                ctx.beginPath();
                ctx.arc(x, y, radius, 0, Math.PI * 2);
                ctx.fillStyle = STATUS_STYLES[feature.status]?.dot ?? style.fill;
                ctx.fill();
                if (withStroke) {
                    ctx.lineWidth = 1;
                    ctx.strokeStyle = style.stroke;
                    ctx.stroke();
                }
                this.screen.push({ x: p.x, y: p.y, feature });
            }
        }

        /** Elemento más cercano a un punto del mapa, si está a pocos píxeles. */
        hitTest(latLng) {
            const projection = this.getProjection();
            if (!projection) {
                return null;
            }

            const p = projection.fromLatLngToDivPixel(latLng);
            const near = (s, tolerance) => (s.x - p.x) ** 2 + (s.y - p.y) ** 2 <= tolerance * tolerance;

            // Las estaciones tienen prioridad: son pocas y más grandes.
            const station = this.screen.find(s => s.station && near(s, STATION_RADIUS + 4));
            if (station) {
                return station.feature;
            }

            const tolerance = Math.max(this.radius ?? 3, 3) + 4;
            let best = null;
            let bestDistance = tolerance * tolerance;
            for (const s of this.screen) {
                const d = (s.x - p.x) ** 2 + (s.y - p.y) ** 2;
                if (!s.station && d <= bestDistance) {
                    best = s.feature;
                    bestDistance = d;
                }
            }
            return best;
        }
    };
}

function messageControl(text) {
    const box = document.createElement("p");
    box.className = "coast-map-message";
    box.setAttribute("role", "status");
    box.textContent = text;
    return box;
}

/** Elementos del mapa: por HTTP (web) o pedidos a .NET (app, sin servidor). */
async function loadElements(options) {
    let data;
    if (options.dataSource) {
        const json = await options.dataSource.invokeMethodAsync("GetFeatures");
        if (!json) {
            throw new Error("No se han podido cargar los elementos de la costa.");
        }
        data = JSON.parse(json);
    } else {
        const response = await fetch(options.featuresUrl, { headers: { Accept: "application/json" } });
        if (!response.ok) {
            throw new Error(`No se han podido cargar los elementos de la costa (${response.status}).`);
        }
        data = await response.json();
    }
    return {
        points: data.points ?? [],
        areas: data.areas ?? [],
        status: data.status ?? null,
        stationsAvailable: data.stationsAvailable,
        platforms: data.platforms,
    };
}

/** Grupos de valores (Aire, Viento…) como tablas de variable y valor. */
function appendSections(root, sections) {
    for (const section of sections) {
        const title = document.createElement("p");
        title.className = "coast-map-info__group";
        title.textContent = section.title;
        root.appendChild(title);

        const table = document.createElement("dl");
        table.className = "coast-map-info__measures";
        for (const [label, value] of section.rows) {
            const dt = document.createElement("dt");
            dt.textContent = label;
            const dd = document.createElement("dd");
            dd.textContent = value;
            table.append(dt, dd);
        }
        root.appendChild(table);
    }
}

function paragraph(className, text) {
    const p = document.createElement("p");
    p.className = className;
    p.textContent = text;
    return p;
}

/** Hora prevista más próxima al plazo elegido, o null si el plazo queda más allá de la predicción. */
function hourFor(hours, horizonHours) {
    const target = Date.now() + horizonHours * 3_600_000;
    let best = null;
    let bestDistance = Infinity;
    for (const hour of hours) {
        const distance = Math.abs(Date.parse(hour.time) - target);
        if (distance < bestDistance) {
            best = hour;
            bestDistance = distance;
        }
    }
    // Hasta una hora de diferencia: la predicción es horaria.
    return bestDistance <= 3_600_000 ? best : null;
}

/** Predicción de MeteoSIX del plazo elegido, dentro de la ficha del elemento. */
function renderForecast(container, data, horizon, page) {
    container.replaceChildren();
    container.appendChild(paragraph("coast-map-info__group coast-map-info__forecast-title", "Predicción MeteoSIX"));

    if (!data) {
        container.appendChild(paragraph("coast-map-info__detail", "Cargando la predicción…"));
        return;
    }
    if (data.state !== "ok") {
        container.appendChild(paragraph("coast-map-info__detail", FORECAST_MESSAGES[data.state] ?? FORECAST_MESSAGES.unavailable));
        return;
    }

    const hour = hourFor(data.hours, horizon.hours);
    if (!hour) {
        const last = data.hours[data.hours.length - 1];
        container.appendChild(paragraph("coast-map-info__detail",
            `Aún no hay predicción a ${horizon.label} para este punto: llega hasta el ${last.label}.`));
    } else {
        const when = horizon.hours === 0 ? "ahora" : `dentro de ${horizon.label}`;
        container.appendChild(paragraph("coast-map-info__time", `${hour.label} (${when})`));
        appendSections(container, hour.sections);
    }

    for (const note of data.notes ?? []) {
        container.appendChild(paragraph("coast-map-info__detail coast-map-info__note", note));
    }
    if (page) {
        // Relativa a <base href>: la página de gráficas de la batea o del polígono.
        const link = document.createElement("a");
        link.className = "coast-map-info__link";
        link.href = page;
        link.textContent = "Ver gráficas de la predicción";
        container.appendChild(link);
    }
    const credit = [`${data.credit}.`, data.models ? `Modelos: ${data.models}.` : null, data.disclaimer].filter(Boolean).join(" ");
    container.appendChild(paragraph("coast-map-info__credit", credit));
}

/** Selector del plazo de la predicción. */
function horizonControl(selected, onChange) {
    const root = document.createElement("div");
    root.className = "coast-map-horizon";
    root.setAttribute("role", "group");
    root.setAttribute("aria-label", "Plazo de la predicción");

    const row = document.createElement("div");
    row.className = "coast-map-horizon__row";
    row.appendChild(paragraph("coast-map-horizon__title", "Predicción"));
    root.appendChild(row);
    const buttons = HORIZONS.map(horizon => {
        const button = document.createElement("button");
        button.type = "button";
        button.className = "coast-map-horizon__option";
        button.textContent = horizon.label;
        button.addEventListener("click", () => {
            buttons.forEach(b => b.setAttribute("aria-pressed", String(b === button)));
            onChange(horizon);
        });
        button.setAttribute("aria-pressed", String(horizon === selected));
        row.appendChild(button);
        return button;
    });
    root.appendChild(paragraph("coast-map-horizon__hint", "Pincha una batea o un polígono"));
    return root;
}

/** Punto del que se pide la predicción: la batea, o el centro del polígono. */
function forecastPosition(feature) {
    if (feature.latitude !== undefined) {
        return { lat: feature.latitude, lng: feature.longitude };
    }
    const path = feature.paths?.[0] ?? [];
    if (path.length === 0) {
        return null;
    }
    const lats = path.map(([lat]) => lat);
    const lngs = path.map(([, lng]) => lng);
    return {
        lat: (Math.min(...lats) + Math.max(...lats)) / 2,
        lng: (Math.min(...lngs) + Math.max(...lngs)) / 2,
    };
}

function infoContent(feature) {
    const style = KIND_STYLES[feature.kind] ?? DEFAULT_STYLE;
    const root = document.createElement("div");
    root.className = "coast-map-info";

    const kind = document.createElement("p");
    kind.className = "coast-map-info__kind";
    kind.textContent = style.label;
    root.appendChild(kind);

    const name = document.createElement("p");
    name.className = "coast-map-info__name";
    name.textContent = feature.name;
    root.appendChild(name);

    const status = STATUS_STYLES[feature.status];
    if (status && feature.kind === "MusselRaftPolygon") {
        const badge = document.createElement("p");
        badge.className = "coast-map-info__status";
        badge.style.background = status.fill;
        badge.textContent = status.label;
        root.appendChild(badge);
    }

    if (feature.subtitle) {
        const subtitle = document.createElement("p");
        subtitle.className = "coast-map-info__detail";
        subtitle.textContent = feature.subtitle;
        root.appendChild(subtitle);
    }
    if (feature.time) {
        const time = document.createElement("p");
        time.className = "coast-map-info__time" + (feature.stale ? " is-stale" : "");
        time.textContent = feature.time;
        root.appendChild(time);
    }

    for (const line of feature.details ?? []) {
        const p = document.createElement("p");
        p.className = "coast-map-info__detail";
        p.textContent = line;
        root.appendChild(p);
    }

    if (feature.sections) {
        if (feature.sections.length === 0) {
            const empty = document.createElement("p");
            empty.className = "coast-map-info__detail";
            empty.textContent = "Sin medidas válidas disponibles en este momento.";
            root.appendChild(empty);
        }
        appendSections(root, feature.sections);
    }

    if (feature.link) {
        // Ruta completa: con <base href="/"> un «#ancla» suelta llevaría a la página de inicio.
        const link = document.createElement("a");
        link.className = "coast-map-info__link";
        link.href = `${location.pathname}${feature.link}`;
        link.textContent = feature.kind === "Platform" ? "Ver en la lista de plataformas" : "Ver en la lista de estaciones";
        root.appendChild(link);
    }
    if (feature.credit) {
        const credit = document.createElement("p");
        credit.className = "coast-map-info__credit";
        credit.textContent = feature.credit;
        root.appendChild(credit);
    }
    return root;
}

function legendControl(elements, statusInfo) {
    const counts = new Map();
    for (const f of elements) {
        counts.set(f.kind, (counts.get(f.kind) ?? 0) + 1);
    }

    const root = document.createElement("div");
    root.className = "coast-map-legend";

    if (statusInfo?.available) {
        const title = document.createElement("p");
        title.className = "coast-map-legend__title";
        title.textContent = "Estado de los polígonos";
        root.appendChild(title);

        const areas = elements.filter(e => e.kind === "MusselRaftPolygon");
        for (const key of STATUS_ORDER) {
            const count = areas.filter(a => a.status === key).length;
            if (count === 0) continue;
            const row = document.createElement("p");
            const swatch = document.createElement("span");
            swatch.className = "coast-map-legend__area";
            swatch.style.background = STATUS_STYLES[key].fill;
            swatch.style.borderColor = STATUS_STYLES[key].stroke;
            row.appendChild(swatch);
            row.appendChild(document.createTextNode(`${STATUS_STYLES[key].label} (${count})`));
            root.appendChild(row);
        }

        const source = document.createElement("p");
        source.className = "coast-map-legend__source";
        source.textContent = `INTECMAR, ${statusInfo.updated}`;
        root.appendChild(source);

        let first = true;
        for (const kind of ["ProductionZone", "WeatherStation", "Platform"]) {
            const count = counts.get(kind);
            if (!count) continue;
            const style = KIND_STYLES[kind];
            const row = document.createElement("p");
            if (first) row.className = "coast-map-legend__separated";
            first = false;
            const symbol = document.createElement("span");
            symbol.className = style.area ? "coast-map-legend__area"
                : style.shape === "diamond" ? "coast-map-legend__platform" : "coast-map-legend__station";
            if (style.area) {
                symbol.style.background = style.fill;
                symbol.style.borderColor = style.stroke;
            }
            row.appendChild(symbol);
            row.appendChild(document.createTextNode(`${count === 1 ? style.label : style.plural} (${count})`));
            root.appendChild(row);
        }
        return root;
    }

    for (const [kind, count] of counts) {
        const style = KIND_STYLES[kind] ?? DEFAULT_STYLE;
        const row = document.createElement("p");
        const dot = document.createElement("span");
        dot.className = style.area ? "coast-map-legend__area"
            : style.shape === "diamond" ? "coast-map-legend__platform"
            : style.station ? "coast-map-legend__station" : "coast-map-legend__dot";
        dot.style.background = style.fill;
        if (style.area) {
            dot.style.borderColor = style.stroke;
        }
        row.appendChild(dot);
        const label = count === 1 ? style.label : style.plural;
        row.appendChild(document.createTextNode(`${label} (${count.toLocaleString("es-ES")})`));
        root.appendChild(row);
    }
    return root;
}

/**
 * Crea el mapa en el elemento indicado.
 * @param {HTMLElement} element Contenedor del mapa.
 * @param {{ apiKey: string, featuresUrl?: string, forecastUrl?: string, dataSource?: any, forecast?: boolean,
 *   center?: { lat: number, lng: number }, zoom?: number }} options
 *   Los datos llegan por HTTP (featuresUrl, forecastUrl) o, sin servidor, de dataSource: una referencia a .NET con
 *   GetFeatures() y GetForecast(lat, lon), que devuelven el mismo JSON. Sin centro ni zoom, el mapa se abre encuadrado
 *   en las Rías Baixas. Con predicción (forecastUrl o forecast), las bateas y los polígonos muestran la de MeteoSIX
 *   del plazo elegido en el selector.
 */
export async function create(element, options) {
    // Google llama a esta función global si rechaza la clave (dominio no autorizado, API no habilitada…).
    // El mapa queda vacío, así que se avisa fuera de él.
    // Google solo avisa una vez por carga del script: en la app (sin recargas) el siguiente mapa también debe avisar.
    const showAuthFailure = () => {
        const host = element.parentElement ?? element;
        if (!host.querySelector(".coast-map-message--overlay")) {
            const box = messageControl("El mapa no está disponible: Google Maps no ha aceptado la clave configurada.");
            box.classList.add("coast-map-message--overlay");
            host.appendChild(box);
        }
    };
    window.gm_authFailure = () => {
        authFailed = true;
        showAuthFailure();
    };
    if (authFailed) {
        showAuthFailure();
    }

    await loadGoogleMaps(options.apiKey);
    const { Map, InfoWindow } = await google.maps.importLibrary("maps");

    const map = new Map(element, {
        center: options.center ?? RIAS_BAIXAS_CENTER,
        zoom: options.zoom ?? 9,
        minZoom: 7,
        styles: MAP_STYLES,
        mapTypeControl: true,
        mapTypeControlOptions: { mapTypeIds: ["roadmap", "hybrid"] },
        streetViewControl: false,
        fullscreenControl: true,
        clickableIcons: false,
        gestureHandling: "cooperative",
    });

    let elements;
    try {
        elements = await loadElements(options);
    } catch (error) {
        console.error(error);
        map.controls[google.maps.ControlPosition.TOP_CENTER].push(
            messageControl("No se han podido cargar las bateas. Inténtalo de nuevo más tarde."));
        return { dispose() { } };
    }

    const info = new InfoWindow();
    const listeners = [];

    // Predicción (solo si se pide): la ficha abierta se vuelve a pintar al cambiar el plazo.
    const forecastCache = new globalThis.Map(); // «Map» es aquí la clase de Google Maps
    let horizon = HORIZONS[0];
    let openForecast = null;

    const withForecast = Boolean(options.forecastUrl || (options.dataSource && options.forecast));
    const loadForecast = position => {
        const lat = position.lat.toFixed(5), lon = position.lng.toFixed(5);
        const url = `${options.forecastUrl}?lat=${lat}&lon=${lon}`;
        if (!forecastCache.has(url)) {
            const response = options.dataSource
                ? options.dataSource.invokeMethodAsync("GetForecast", Number(lat), Number(lon)).then(JSON.parse)
                : fetch(url, { headers: { Accept: "application/json" } })
                    .then(r => r.ok ? r.json() : { state: "unavailable" });
            const request = response
                .catch(() => ({ state: "unavailable" }))
                .then(data => {
                    // Los fallos no se guardan, para reintentar en el siguiente clic.
                    if (data.state !== "ok" && data.state !== "noData") forecastCache.delete(url);
                    return data;
                });
            forecastCache.set(url, request);
        }
        return forecastCache.get(url);
    };

    // La ficha crece cuando llega la predicción o cambia el plazo; Google solo la encaja en el mapa al abrirla, así que
    // se vuelve a abrir (sin mover el foco) para que desplace el mapa y no quede cortada ni bajo el selector de plazos.
    const refit = () => info.open({ map, shouldFocus: false });

    const show = (element, position) => {
        const content = infoContent(element);
        openForecast = null;
        const point = withForecast && (element.kind === "MusselRaft" || element.kind === "MusselRaftPolygon")
            ? forecastPosition(element) : null;
        if (point) {
            const container = document.createElement("div");
            container.className = "coast-map-info__forecast";
            content.appendChild(container);
            const current = { container, data: null, page: element.page };
            openForecast = current;
            renderForecast(container, null, horizon);
            loadForecast(point).then(data => {
                current.data = data;
                if (openForecast === current) {
                    renderForecast(container, data, horizon, current.page);
                    refit();
                }
            });
        }
        info.setContent(content);
        info.setPosition(position);
        info.open({ map });
    };

    if (withForecast) {
        map.controls[google.maps.ControlPosition.TOP_CENTER].push(horizonControl(horizon, selected => {
            horizon = selected;
            if (openForecast?.data) {
                renderForecast(openForecast.container, openForecast.data, horizon, openForecast.page);
                refit();
            }
        }));
        listeners.push(info.addListener("closeclick", () => { openForecast = null; }));
    }

    // Puntos: un único lienzo para todas las bateas.
    const PointsLayer = createPointsLayer(google);
    const layer = new PointsLayer(elements.points);
    layer.setMap(map);

    // Áreas: los clics dentro de un polígono pueden caer sobre una batea, que tiene prioridad.
    const baseOpacity = elements.status?.available ? .3 : .12;
    const polygons = elements.areas.map(area => {
        const style = STATUS_STYLES[area.status] ?? KIND_STYLES[area.kind] ?? DEFAULT_STYLE;
        // Las zonas de producción, más grandes, quedan por debajo de los polígonos de bateas y con menos relleno.
        // Cada zona trae varios anillos: el contorno y las islas, que quedan como huecos.
        const opacity = style.fillOpacity ?? baseOpacity;
        const polygon = new google.maps.Polygon({
            map,
            paths: area.paths.map(path => path.map(([lat, lng]) => ({ lat, lng }))),
            strokeColor: style.stroke,
            strokeOpacity: .9,
            strokeWeight: style.strokeWeight ?? (area.status === "Closed" || area.status === "PartiallyClosed" ? 2 : 1),
            fillColor: style.fill,
            fillOpacity: opacity,
            zIndex: style.zIndex ?? 1,
        });
        listeners.push(
            polygon.addListener("click", e => {
                const point = layer.hitTest(e.latLng);
                show(point ?? area, point?.latLng ?? e.latLng);
            }),
            polygon.addListener("mousemove", e => {
                polygon.setOptions({ fillOpacity: opacity + .15 });
                map.setOptions({ draggableCursor: layer.hitTest(e.latLng) ? "pointer" : null });
            }),
            polygon.addListener("mouseout", () => polygon.setOptions({ fillOpacity: opacity })),
        );
        return polygon;
    });

    if (!options.center) {
        // El encuadre se hace cuando el mapa ya tiene su tamaño definitivo, para que valga en cualquier pantalla.
        const bounds = new google.maps.LatLngBounds(
            { lat: RIAS_BAIXAS.south, lng: RIAS_BAIXAS.west },
            { lat: RIAS_BAIXAS.north, lng: RIAS_BAIXAS.east });
        google.maps.event.addListenerOnce(map, "idle", () => {
            map.fitBounds(bounds, 16);
            google.maps.event.addListenerOnce(map, "idle", () => {
                // fitBounds puede quedarse un nivel corto: si algún extremo queda fuera, se aleja uno más.
                const visible = map.getBounds();
                const fits = visible && visible.contains(bounds.getNorthEast()) && visible.contains(bounds.getSouthWest());
                if (!fits) {
                    map.setZoom(map.getZoom() - 1);
                }
            });
        });
    }

    if (elements.points.length + elements.areas.length > 0) {
        map.controls[google.maps.ControlPosition.LEFT_BOTTOM].push(
            legendControl([...elements.points, ...elements.areas], elements.status));
    }

    if (elements.stationsAvailable === false) {
        map.controls[google.maps.ControlPosition.TOP_CENTER].push(
            messageControl("No se han podido cargar las estaciones meteorológicas. Inténtalo más tarde."));
    }

    if (elements.platforms === "unavailable") {
        map.controls[google.maps.ControlPosition.TOP_CENTER].push(
            messageControl("No se han podido cargar las boyas del Observatorio Costeiro. Inténtalo más tarde."));
    }

    if (elements.status && !elements.status.available) {
        map.controls[google.maps.ControlPosition.TOP_CENTER].push(
            messageControl("No se ha podido obtener el estado de los polígonos del INTECMAR. Inténtalo más tarde."));
    }

    listeners.push(
        map.addListener("click", e => {
            const point = layer.hitTest(e.latLng);
            if (point) {
                show(point, point.latLng);
            } else {
                info.close();
            }
        }),
        map.addListener("mousemove", e => {
            map.setOptions({ draggableCursor: layer.hitTest(e.latLng) ? "pointer" : null });
        }),
    );

    return {
        dispose() {
            // Algún addListener puede no devolver nada (visto en la app cuando Google rechaza la clave).
            listeners.forEach(l => l?.remove());
            info.close();
            polygons.forEach(p => p.setMap(null));
            layer.setMap(null);
        },
    };
}
