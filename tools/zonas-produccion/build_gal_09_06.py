"""Genera el contorno de la zona de producción de moluscos GAL-09/06 para el mapa de Stuar.io.

La Orden APA/827/2025 (BOE-A-2025-15979) delimita la zona «Ensenadas de Rianxo y Vilagarcía y el estuario del río
Ulla» con la línea que une punta Chazo, punta Campelo y punta Sinas, y la costa. La orden no publica la costa, así
que se toma de OpenStreetMap (natural=coastline, licencia ODbL): hay que citarla donde se muestre la zona.

Uso (solo Python 3, sin dependencias):

    python3 tools/zonas-produccion/build_gal_09_06.py

Descarga la costa de la API Overpass y escribe src/Stuar.IO.Api/Coast/ProductionZones/gal-09-06.json:
una lista de anillos [[lat, lon], ...]; el primero es el contorno y el resto, las islas (huecos).
"""
import json
import math
import pathlib
import urllib.parse
import urllib.request

OUT = pathlib.Path(__file__).resolve().parents[2] / "src/Stuar.IO.Api/Coast/ProductionZones/gal-09-06.json"

# Vértices ETRS89 / UTM 29N de la orden (la segunda serie de coordenadas, con decimales).
VERTICES = {
    "Chazo": (511684.37, 4717105.39),
    "Campelo": (510119.36, 4713620.36),
    "Sinas": (514284.4, 4714025.37),
}

# Costa del interior de la ría de Arousa y del Ulla.
BBOX = (42.54, -8.86, 42.76, -8.58)

SIMPLIFY_METRES = 10


def utm_to_wgs84(easting, northing, zone=29):
    """UTM (GRS80) a latitud y longitud; a esta escala ETRS89 y WGS84 coinciden."""
    a, f, k0 = 6378137.0, 1 / 298.257222101, 0.9996
    e2 = f * (2 - f)
    ep2 = e2 / (1 - e2)
    x, m = easting - 500000.0, northing / k0
    mu = m / (a * (1 - e2 / 4 - 3 * e2**2 / 64 - 5 * e2**3 / 256))
    e1 = (1 - math.sqrt(1 - e2)) / (1 + math.sqrt(1 - e2))
    p = (mu + (3 * e1 / 2 - 27 * e1**3 / 32) * math.sin(2 * mu)
         + (21 * e1**2 / 16 - 55 * e1**4 / 32) * math.sin(4 * mu)
         + (151 * e1**3 / 96) * math.sin(6 * mu) + (1097 * e1**4 / 512) * math.sin(8 * mu))
    c1, t1 = ep2 * math.cos(p) ** 2, math.tan(p) ** 2
    n1 = a / math.sqrt(1 - e2 * math.sin(p) ** 2)
    r1 = a * (1 - e2) / (1 - e2 * math.sin(p) ** 2) ** 1.5
    d = x / (n1 * k0)
    lat = p - (n1 * math.tan(p) / r1) * (
        d**2 / 2 - (5 + 3 * t1 + 10 * c1 - 4 * c1**2 - 9 * ep2) * d**4 / 24
        + (61 + 90 * t1 + 298 * c1 + 45 * t1**2 - 252 * ep2 - 3 * c1**2) * d**6 / 720)
    lon = (d - (1 + 2 * t1 + c1) * d**3 / 6
           + (5 - 2 * c1 + 28 * t1 - 3 * c1**2 + 8 * ep2 + 24 * t1**2) * d**5 / 120) / math.cos(p)
    return math.degrees(lat), math.degrees(lon) + zone * 6 - 183


def coastline():
    query = f'[out:json][timeout:90];way["natural"="coastline"]({",".join(map(str, BBOX))});out geom;'
    request = urllib.request.Request(
        "https://overpass-api.de/api/interpreter",
        data=urllib.parse.urlencode({"data": query}).encode(),
        headers={"User-Agent": "stuar-io-map-build"})
    with urllib.request.urlopen(request, timeout=120) as response:
        return json.load(response)["elements"]


def chain(ways):
    """Une las vías de costa por sus nodos extremos."""
    pool = [(w["nodes"], [(g["lat"], g["lon"]) for g in w["geometry"]]) for w in ways]
    chains = []
    while pool:
        nodes, geom = pool.pop()
        joined = True
        while joined:
            joined = False
            for i, (n2, g2) in enumerate(pool):
                if n2[0] == nodes[-1]:
                    nodes, geom = nodes + n2[1:], geom + g2[1:]
                elif n2[-1] == nodes[0]:
                    nodes, geom = n2 + nodes[1:], g2 + geom[1:]
                else:
                    continue
                pool.pop(i)
                joined = True
                break
        chains.append((nodes[0] == nodes[-1], geom))
    return chains


K = math.cos(math.radians(42.6))  # metros por grado de longitud / de latitud


def distance(a, b):
    return math.hypot(a[0] - b[0], (a[1] - b[1]) * K)


def inside(point, ring):
    y, x = point
    result = False
    for (y1, x1), (y2, x2) in zip(ring, ring[1:]):
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1:
            result = not result
    return result


def simplify(points, epsilon):
    """Douglas-Peucker."""
    if len(points) < 3:
        return points
    (ay, ax), (by, bx) = points[0], points[-1]
    ax, bx = ax * K, bx * K
    dx, dy = bx - ax, by - ay

    def offset(p):
        py, px = p[0], p[1] * K
        if dx == dy == 0:
            return math.hypot(px - ax, py - ay)
        t = max(0, min(1, ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy)))
        return math.hypot(px - ax - t * dx, py - ay - t * dy)

    index, largest = max(((i, offset(p)) for i, p in enumerate(points[1:-1], 1)), key=lambda t: t[1])
    if largest <= epsilon:
        return [points[0], points[-1]]
    return simplify(points[: index + 1], epsilon)[:-1] + simplify(points[index:], epsilon)


def signed_area(ring):
    return sum(x1 * y2 - x2 * y1 for (y1, x1), (y2, x2) in zip(ring, ring[1:]))


def main():
    vertex = {name: utm_to_wgs84(*xy) for name, xy in VERTICES.items()}
    chains = chain(coastline())
    mainland = max((geom for closed, geom in chains if not closed), key=len)

    # Costa entre punta Chazo y punta Sinas: el interior de la ría y el estuario del Ulla.
    i_chazo = min(range(len(mainland)), key=lambda i: distance(mainland[i], vertex["Chazo"]))
    i_sinas = min(range(len(mainland)), key=lambda i: distance(mainland[i], vertex["Sinas"]))
    coast = mainland[i_chazo:i_sinas + 1] if i_chazo < i_sinas else mainland[i_sinas:i_chazo + 1][::-1]
    outer = [vertex["Chazo"], *coast, vertex["Sinas"], vertex["Campelo"], vertex["Chazo"]]

    islands = [geom for closed, geom in chains
               if closed and all(inside(p, outer) for p in geom[:: max(1, len(geom) // 10)])]

    epsilon = SIMPLIFY_METRES / 111_000
    rings = [simplify(outer, epsilon)] + [r for r in (simplify(i, epsilon) for i in islands) if len(r) >= 4]

    # Google Maps exige que los huecos giren en sentido contrario al contorno.
    rings = [r if (signed_area(r) > 0) == (n == 0) else r[::-1] for n, r in enumerate(rings)]

    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(json.dumps([[[round(lat, 6), round(lon, 6)] for lat, lon in r] for r in rings],
                              separators=(",", ":")) + "\n")
    print(f"{OUT}: contorno de {len(rings[0])} puntos y {len(rings) - 1} islas")


if __name__ == "__main__":
    main()
