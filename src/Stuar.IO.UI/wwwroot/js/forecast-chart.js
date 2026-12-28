// Lectura de las gráficas de predicción: línea vertical que se ajusta a la hora más cercana al puntero (o a las
// flechas del teclado) y ayuda emergente con todos los valores de esa hora. Las gráficas de la página se mueven a la
// vez, para comparar variables en el mismo instante. Es un elemento personalizado: funciona igual tras la
// navegación mejorada de Blazor, sin inicialización manual. Sin JavaScript, la gráfica y la tabla se ven igual.

const SVG_NS = "http://www.w3.org/2000/svg";
const HOVER_EVENT = "stuar-forecast-hover";

class ForecastChart extends HTMLElement {
    connectedCallback() {
        if (this.ready) {
            return;
        }
        this.ready = true;

        this.xs = JSON.parse(this.dataset.x ?? "[]");
        this.times = JSON.parse(this.dataset.times ?? "[]");
        this.series = JSON.parse(this.dataset.series ?? "[]");
        this.width = Number(this.dataset.width);
        this.svg = this.querySelector("svg");
        this.tooltip = this.querySelector(".forecast-chart__tooltip");
        if (!this.svg || this.xs.length === 0) {
            return;
        }

        // Capa de lectura: línea vertical y un punto por serie, ocultos hasta que hay una hora elegida.
        const [, , , height] = this.svg.getAttribute("viewBox").split(" ").map(Number);
        this.layer = document.createElementNS(SVG_NS, "g");
        this.layer.setAttribute("class", "forecast-chart__reading");
        this.layer.style.display = "none";
        this.line = document.createElementNS(SVG_NS, "line");
        this.line.setAttribute("class", "forecast-chart__crosshair");
        this.line.setAttribute("y1", "0");
        this.line.setAttribute("y2", String(height - 30));
        this.layer.appendChild(this.line);
        this.dots = this.series.map(s => {
            const dot = document.createElementNS(SVG_NS, "circle");
            dot.setAttribute("r", "4.5");
            dot.setAttribute("fill", s.color);
            dot.setAttribute("class", "forecast-chart__dot");
            this.layer.appendChild(dot);
            return dot;
        });
        this.svg.appendChild(this.layer);

        this.tabIndex = 0;
        this.setAttribute("aria-label", `${this.svg.getAttribute("aria-label")} Usa las flechas izquierda y derecha para recorrer las horas.`);

        this.onPointerMove = e => this.broadcast(this.indexAt(e.clientX));
        this.onPointerLeave = () => this.broadcast(null);
        this.onKeyDown = e => {
            const step = { ArrowLeft: -1, ArrowRight: 1, Home: -Infinity, End: Infinity }[e.key];
            if (step === undefined) return;
            e.preventDefault();
            const current = this.index ?? (step > 0 ? -1 : this.xs.length);
            this.broadcast(Math.max(0, Math.min(this.xs.length - 1, current + step)));
        };
        this.onBlur = () => this.broadcast(null);
        this.onHover = e => this.show(e.detail.index, e.detail.source === this);

        this.svg.addEventListener("pointermove", this.onPointerMove);
        // En pantallas táctiles, un toque (sin arrastrar) también muestra la hora tocada.
        this.svg.addEventListener("pointerdown", this.onPointerMove);
        this.svg.addEventListener("pointerleave", this.onPointerLeave);
        this.addEventListener("keydown", this.onKeyDown);
        this.addEventListener("blur", this.onBlur);
        document.addEventListener(HOVER_EVENT, this.onHover);
    }

    disconnectedCallback() {
        document.removeEventListener(HOVER_EVENT, this.onHover);
    }

    broadcast(index) {
        document.dispatchEvent(new CustomEvent(HOVER_EVENT, { detail: { index, source: this } }));
    }

    /** Hora más cercana a una posición horizontal de la pantalla. */
    indexAt(clientX) {
        const point = this.svg.createSVGPoint();
        point.x = clientX;
        point.y = 0;
        const x = point.matrixTransform(this.svg.getScreenCTM().inverse()).x;
        let best = 0;
        for (let i = 1; i < this.xs.length; i++) {
            if (Math.abs(this.xs[i] - x) < Math.abs(this.xs[best] - x)) best = i;
        }
        return best;
    }

    show(index, withTooltip) {
        this.index = index;
        if (index === null || index === undefined) {
            this.layer.style.display = "none";
            this.tooltip.hidden = true;
            return;
        }

        const x = this.xs[index];
        this.layer.style.display = "";
        this.line.setAttribute("x1", String(x));
        this.line.setAttribute("x2", String(x));
        this.series.forEach((s, i) => {
            const y = s.y[index];
            this.dots[i].style.display = y === null || y === undefined ? "none" : "";
            if (y !== null && y !== undefined) {
                this.dots[i].setAttribute("cx", String(x));
                this.dots[i].setAttribute("cy", String(y));
            }
        });

        if (!withTooltip) {
            this.tooltip.hidden = true;
            return;
        }

        // Textos con textContent: los valores llegan de la API.
        this.tooltip.replaceChildren();
        const time = document.createElement("p");
        time.className = "forecast-chart__tooltip-time";
        time.textContent = this.times[index];
        this.tooltip.appendChild(time);
        for (const s of this.series) {
            const row = document.createElement("p");
            row.className = "forecast-chart__tooltip-row";
            const key = document.createElement("span");
            key.className = "forecast-chart__tooltip-key";
            key.style.background = s.color;
            const value = document.createElement("strong");
            value.textContent = s.labels[index] ?? "Sin dato";
            const name = document.createElement("span");
            name.textContent = s.name;
            row.append(key, value, name);
            this.tooltip.appendChild(row);
        }
        this.tooltip.hidden = false;

        // Junto a la línea, por el lado con más espacio.
        const scale = this.svg.clientWidth / this.width;
        const px = x * scale;
        const frame = this.tooltip.parentElement.clientWidth;
        const tooltipWidth = this.tooltip.offsetWidth;
        this.tooltip.style.left = `${px + 14 + tooltipWidth > frame ? px - 14 - tooltipWidth : px + 14}px`;
    }
}

if (!customElements.get("stuar-forecast-chart")) {
    customElements.define("stuar-forecast-chart", ForecastChart);
}
