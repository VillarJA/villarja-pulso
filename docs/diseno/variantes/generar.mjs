// Genera las variantes de vistas del widget (HTML autocontenido, CSS en linea).
// Uso: node docs/diseno/variantes/generar.mjs
// Los sprites se incrustan en base64 desde app/Pulso/Assets/personajes/gota para que cada HTML se
// abra solo. Datos de ejemplo coherentes con el uso real medido el 13-dic-2026.
import { readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const aqui = dirname(fileURLToPath(import.meta.url))
const sprites = join(aqui, '../../../app/Pulso/Assets/personajes/gota')
const ojos = JSON.parse(readFileSync(join(sprites, 'personaje.json'), 'utf8')).sprites
const cache = {}
const img = (nivel) => (cache[nivel] ??= `data:image/png;base64,${readFileSync(join(sprites, `nivel-${String(nivel).padStart(3, '0')}.png`)).toString('base64')}`)

// Proveedores de ejemplo: usado 5 h, semana, minutos hasta el reinicio de 5 h, estado.
const P = {
  claude: { nombre: 'Claude Code', h5: 42, sem: 7, vuelve: 125, fuente: 'sonda · hace 2 min' },
  codex: { nombre: 'Codex', h5: 12, sem: 4, vuelve: 251, fuente: 'en vivo · hace 1 min' },
  gemini: { nombre: 'Gemini', h5: 61, sem: null, vuelve: 610, fuente: 'archivo · hace 8 min', ventana: 'día' },
}
const agotado = { ...P.claude, h5: 100, sem: 31, vuelve: 72, fuente: 'sonda · hace 1 min' }
const sinDatos = { nombre: 'Claude Code', sinDatos: true }
const error = { ...P.codex, error: 'Codex no responde', fuente: 'último dato hace 26 min' }

const falta = (m) => (m < 60 ? `${m} min` : `${Math.floor(m / 60)} h ${String(m % 60).padStart(2, '0')} min`)
const animo = (u) => (u >= 100 ? 'dormido' : u >= 90 ? 'agotado' : u >= 70 ? 'cansado' : u >= 40 ? 'concentrado' : 'fresco')
const nivel = (u) => { let q = Math.round((100 - u) / 10) * 10; if (q === 0 && u < 100) q = 10; return q }
const ritmo = (p) => { const ventana = p.ventana === 'día' ? 1440 : 300; return Math.round(100 * (ventana - p.vuelve) / ventana) }

// Una gota con ojos dibujados encima (como en el widget).
function gota(p, lado) {
  if (p.sinDatos) return `<div class="gota vacia" style="--l:${lado}px"><img src="${img(0)}" alt=""></div>`
  const u = p.h5, a = animo(u), n = nivel(u)
  const o = ojos[`nivel-${String(n).padStart(3, '0')}`]
  const alto = o.alto * lado
  const f = { fresco: [1, 0], concentrado: [.62, 0], cansado: [.42, 7], agotado: [.26, 14], dormido: [.13, 0] }[a]
  const w = alto * (a === 'dormido' ? .85 : .58), h = Math.max(2, alto * f[0])
  const ojo = (x, y, s) => `<i style="left:${x * lado - w / 2}px;top:${y * lado - h / 2}px;width:${w}px;height:${h}px;transform:rotate(${s * f[1]}deg)"></i>`
  return `<div class="gota ${p.error ? 'gris' : ''}" style="--l:${lado}px" role="img" aria-label="${p.nombre}: queda ${100 - u}%">
    <img src="${img(n)}" alt="">${ojo(o.ojos[0].x, o.ojos[0].y, -1)}${ojo(o.ojos[1].x, o.ojos[1].y, 1)}
    ${a === 'dormido' ? '<b class="z">z</b>' : ''}</div>`
}

const barra = (u, marca, fina) => `<div class="barra ${fina ? 'fina' : ''}"><span style="width:${u}%" class="${u >= 70 ? 'roja' : ''}"></span>${marca != null ? `<em style="left:${marca}%" title="Ritmo uniforme"></em>` : ''}</div>`
const pct = (u) => `${Math.round(u)}<small>%</small>`

const css = `
:root{--carbon:#1A1A1A;--panel:#141415;--panel2:#1F1F20;--rojo:#C41230;--rojo2:#D8203C;--rojoOsc:#8B0A20;--texto:#F5F5F5;--suave:#9A9A9A;--pista:#2C2C2E;--claro:#E8E8E8}
*{box-sizing:border-box}body{margin:0;background:#4f6280 linear-gradient(135deg,#55698a,#3b4a63);font:14px/1.4 "Segoe UI Variable Text","Segoe UI",system-ui,sans-serif;color:var(--texto);padding:32px}
h1{font:600 22px "Segoe UI Variable Display","Segoe UI";margin:0 0 4px}h2{font:600 12px "Segoe UI";letter-spacing:1.8px;text-transform:uppercase;color:#E6E9EF;margin:36px 0 12px}
p.nota{color:#DDE3EC;max-width:760px;margin:4px 0 0}.fila{display:flex;gap:28px;flex-wrap:wrap;align-items:flex-start}
.etq{font-size:11px;color:#DDE3EC;margin-bottom:6px}
.panel{position:relative;background:linear-gradient(#1F1F20F2,#141415F2);border:1px solid #ffffff22;border-radius:22px;box-shadow:0 8px 28px #0007;overflow:hidden}
.panel::before{content:"";position:absolute;inset:0;background:linear-gradient(115deg,transparent 40%,#3A111955 75%,#C4123088);pointer-events:none}
.panel>*{position:relative}
.cab{display:flex;justify-content:space-between;align-items:center;padding:14px 18px 0}
.marca{font:600 10.5px Jura,"Segoe UI";letter-spacing:2.4px;color:var(--rojo2)}.cab .estado{font-size:11px;color:var(--suave)}
.gota{position:relative;width:var(--l);height:var(--l);flex:none}.gota img{width:100%;height:100%;display:block}
.gota i{position:absolute;background:#FFF8F2;border-radius:99px;box-shadow:0 0 6px #ffe6e0d9}
.gota.vacia img,.gota.gris img{filter:grayscale(1) brightness(.75)}.gota.gris i{opacity:.5}
.gota .z{position:absolute;right:8%;top:6%;font:700 15px Jura,"Segoe UI";color:#E6E6E6}
.cifra{font:600 26px "Segoe UI Variable Display","Segoe UI";letter-spacing:-.5px}.cifra small{font-size:15px;color:var(--suave);margin-left:1px}
.nombre{font-weight:600;font-size:12.5px;display:flex;align-items:center;gap:6px}.punto{width:6px;height:6px;border-radius:9px;background:var(--rojo2)}.punto.gris{background:#5A5A5C}
.det{font-size:11px;color:var(--suave)}.aviso{font-size:11px;color:#FFB4BF}
.barra{position:relative;height:5px;border-radius:3px;background:var(--pista)}.barra.fina{height:2px}
.barra span{position:absolute;inset:0 auto 0 0;border-radius:inherit;background:linear-gradient(90deg,#CFCFCF,#F5F5F5)}.barra span.roja{background:linear-gradient(90deg,var(--rojoOsc),var(--rojo2))}
.barra em{position:absolute;top:-3px;bottom:-3px;width:2px;background:#fff;border-radius:2px;opacity:.85}
.boton{display:inline-flex;align-items:center;justify-content:center;min-height:32px;padding:0 14px;border-radius:8px;border:1px solid #ffffff2a;background:#ffffff10;color:var(--texto);font:inherit;font-size:12.5px;cursor:pointer}
.boton:focus-visible,.boton:hover{outline:2px solid var(--rojo2);outline-offset:2px}.boton.prim{background:var(--rojo);border-color:var(--rojo)}
.ventana{background:#1B1B1C;border:1px solid #ffffff1f;border-radius:14px;box-shadow:0 10px 30px #0008;width:560px}
.ventana .tit{padding:14px 18px;border-bottom:1px solid #ffffff14;display:flex;justify-content:space-between;align-items:center;font-weight:600}
.ventana .cuerpo{padding:16px 18px}
.tabs{display:flex;gap:6px}.tabs span{padding:4px 10px;border-radius:7px;font-size:12px;color:var(--suave)}.tabs span.si{background:#ffffff14;color:var(--texto)}
table{width:100%;border-collapse:collapse;font-size:12px}th{color:var(--suave);font-weight:600;text-align:left;padding:6px 4px;border-bottom:1px solid #ffffff14}td{padding:6px 4px;border-bottom:1px solid #ffffff0d}
.ajuste{display:flex;justify-content:space-between;align-items:center;padding:10px 0;border-bottom:1px solid #ffffff10;gap:16px}.ajuste:last-child{border:0}
.ajuste .t{font-weight:600;font-size:13px}.ajuste .d{font-size:11.5px;color:var(--suave)}
.sw{width:36px;height:20px;border-radius:20px;background:var(--rojo);position:relative;flex:none}.sw::after{content:"";position:absolute;right:3px;top:3px;width:14px;height:14px;border-radius:9px;background:#fff}.sw.no{background:#3a3a3c}.sw.no::after{right:auto;left:3px}
select{background:#2a2a2c;color:var(--texto);border:1px solid #ffffff22;border-radius:8px;min-height:32px;padding:0 8px;font:inherit;font-size:12.5px}
.bandeja{display:inline-flex;align-items:center;gap:10px;background:#202022;border-radius:8px;padding:6px 12px;font-size:12px;color:#ddd}
.bandeja .ico{width:22px;height:22px;border-radius:6px;background:var(--rojo);display:grid;place-items:center;font:700 10px "Segoe UI";color:#fff}
`

// Grafica de 24 h (SVG) con dos series. Colores: claro y rojo de la marca, nunca colores de estado.
function grafica(ancho = 520, alto = 120) {
  const serie = (pts, color, ancho2) => `<polyline fill="none" stroke="${color}" stroke-width="${ancho2}" stroke-linejoin="round" points="${pts.map((v, i) => `${(i / (pts.length - 1)) * ancho},${alto - v / 100 * alto}`).join(' ')}"/>`
  const claude = [0, 4, 9, 15, 22, 30, 38, 46, 3, 8, 14, 20, 27, 33, 38, 42]
  const codex = [0, 0, 2, 2, 5, 7, 7, 8, 9, 9, 10, 10, 11, 11, 12, 12]
  const rejilla = [25, 50, 75].map((y) => `<line x1="0" x2="${ancho}" y1="${alto - y / 100 * alto}" y2="${alto - y / 100 * alto}" stroke="#ffffff12"/>`).join('')
  return `<svg width="${ancho}" height="${alto + 18}" role="img" aria-label="Uso de las últimas 24 horas">${rejilla}${serie(claude, '#D8203C', 2)}${serie(codex, '#E8E8E8', 1.5)}
  <text x="0" y="${alto + 14}" fill="#9A9A9A" font-size="10">ayer 20:00</text><text x="${ancho - 30}" y="${alto + 14}" fill="#9A9A9A" font-size="10">ahora</text></svg>`
}

const historial = `<div class="ventana"><div class="tit">Historial de consumo<div class="tabs"><span class="si">24 h</span><span>7 días</span><span>30 días</span></div></div>
<div class="cuerpo">${grafica()}
<div style="display:flex;gap:18px;margin:8px 0 14px;font-size:12px"><span><b style="color:#D8203C">━</b> Claude Code</span><span><b style="color:#E8E8E8">━</b> Codex</span><span class="det">El salto de Claude a las 03:00 es el reinicio de su ventana de 5 h.</span></div>
<table><thead><tr><th>Día</th><th>Claude 5 h (máx.)</th><th>Claude semana</th><th>Codex 5 h (máx.)</th><th>Codex semana</th><th>Agotado</th></tr></thead><tbody>
<tr><td>sáb 13 dic</td><td>46 %</td><td>7 %</td><td>12 %</td><td>4 %</td><td>—</td></tr>
<tr><td>vie 12 dic</td><td>100 %</td><td>5 %</td><td>38 %</td><td>3 %</td><td>Claude 1 h 40 min</td></tr>
<tr><td>jue 11 dic</td><td>71 %</td><td>2 %</td><td>6 %</td><td>1 %</td><td>—</td></tr></tbody></table>
<div style="display:flex;justify-content:space-between;margin-top:14px"><span class="det">Se guarda en este equipo, 90 días. Consumo del propio widget: 1,9 % de un núcleo, 52 MB.</span><button class="boton">Exportar CSV</button></div></div></div>`

const historialVacio = `<div class="ventana" style="width:360px"><div class="tit">Historial de consumo</div><div class="cuerpo" style="text-align:center;padding:28px 18px">
<div class="t" style="font-weight:600">Aún no hay historial</div><div class="det" style="margin-top:4px">Se guarda desde hoy: cada cambio de uso y la medida del propio widget cada 15 min.</div></div></div>`

const ajustes = `<div class="ventana"><div class="tit">Ajustes</div><div class="cuerpo">
<div class="ajuste"><div><div class="t">Proveedores</div><div class="d">Arrastra para ordenar. Cada uno tiene su mascota.</div></div><div style="display:flex;gap:8px"><button class="boton">Claude Code ✓</button><button class="boton">Codex ✓</button><button class="boton">+ Archivo…</button></div></div>
<div class="ajuste"><div><div class="t">Sonda de Claude</div><div class="d">Lee el uso cuando trabajas en la app de Claude (no en la terminal). Como mucho 1 cada 5 min y solo si estás usando Claude. ~0,004 USD por sonda.</div></div><div class="sw"></div></div>
<div class="ajuste"><div><div class="t">Personaje</div><div class="d">Gota muestra con el líquido lo que queda.</div></div><select><option>Gota</option><option>Pulso</option><option>Bit</option></select></div>
<div class="ajuste"><div><div class="t">Vista</div><div class="d">También con doble clic en la mascota.</div></div><select><option>Completa</option><option>Compacta</option><option>Mínima</option></select></div>
<div class="ajuste"><div><div class="t">Siempre visible</div></div><div class="sw"></div></div>
<div class="ajuste"><div><div class="t">Iniciar con Windows</div></div><div class="sw no"></div></div>
<div class="ajuste"><div><div class="t">Historial</div><div class="d">90 días en este equipo.</div></div><button class="boton">Borrar historial…</button></div>
</div></div>`

const bandeja = `<div class="bandeja"><span class="ico">42</span>Claude 42 % · vuelve en 2 h 05 min — Codex 12 % · vuelve en 4 h 11 min</div>`

// ---------- Variante A: Duo (una mascota grande por proveedor, en columnas) ----------
function colA(p) {
  if (p.sinDatos) return `<div class="col">${gota(p, 96)}<div class="nombre"><span class="punto gris"></span>${p.nombre}</div><div class="det" style="text-align:center">Esperando datos.<br>Usa Claude Code o activa la sonda.</div></div>`
  return `<div class="col">${gota(p, 96)}
  <div class="nombre"><span class="punto ${p.error ? 'gris' : ''}"></span>${p.nombre}</div>
  <div class="cifra">${pct(p.h5)}</div>${barra(p.h5, ritmo(p))}${p.sem != null ? barra(p.sem, null, true) : ''}
${p.sem == null ? '<div class="barra fina" style="visibility:hidden"></div>' : ''}
  <div class="det">${p.h5 >= 100 ? 'vuelve en' : 'renueva en'} ${falta(p.vuelve)}<br>${p.sem != null ? `semana ${p.sem}%` : `ventana de 1 ${p.ventana}`}</div>
  ${p.error ? `<div class="aviso">⚠ ${p.error}</div>` : ''}<div class="det" style="opacity:.75">${p.fuente}</div></div>`
}
const panelA = (ps, est = 'con energía') => `<div class="panel" style="width:${ps.length * 150 + 24}px"><div class="cab"><span class="marca">PULSO</span><span class="estado">${est}</span></div>
<div style="display:flex;gap:6px;padding:6px 12px 16px">${ps.map(colA).join('')}</div></div>`
const compactaA = (ps) => `<div class="panel" style="padding:10px 14px;display:flex;gap:14px">${ps.map((p) => `<div style="text-align:center">${gota(p, 64)}<div style="font:600 13px 'Segoe UI'">${Math.round(p.h5)}%</div><div class="det">${p.nombre.split(' ')[0]}</div></div>`).join('')}</div>`
const minima = (ps) => { const peor = ps.reduce((a, b) => (b.h5 > a.h5 ? b : a)); return `<div style="text-align:center;width:120px">${gota(peor, 110)}<div style="display:flex;gap:6px;justify-content:center">${ps.map((p) => `<span title="${p.nombre} ${p.h5}%" style="width:8px;height:8px;border-radius:9px;background:${p.h5 >= 70 ? '#D8203C' : '#E8E8E8'}"></span>`).join('')}</div></div>` }

// ---------- Variante B: Lista (filas apiladas, escala a N proveedores) ----------
function filaB(p) {
  if (p.sinDatos) return `<div class="filaB">${gota(p, 52)}<div style="flex:1"><div class="nombre"><span class="punto gris"></span>${p.nombre}</div><div class="det">Esperando datos · usa Claude Code o activa la sonda</div></div></div>`
  return `<div class="filaB">${gota(p, 52)}<div style="flex:1;min-width:0">
  <div style="display:flex;justify-content:space-between;align-items:baseline"><div class="nombre"><span class="punto ${p.error ? 'gris' : ''}"></span>${p.nombre}</div><div class="cifra" style="font-size:20px">${pct(p.h5)}</div></div>
  ${barra(p.h5, ritmo(p))}<div style="height:4px"></div>${p.sem != null ? barra(p.sem, null, true) : ''}
  <div class="det" style="margin-top:4px">${p.h5 >= 100 ? `vuelve en ${falta(p.vuelve)}` : `renueva en ${falta(p.vuelve)}`}${p.sem != null ? ` · semana ${p.sem}%` : ` · ventana de 1 ${p.ventana}`}</div>
  ${p.error ? `<div class="aviso">⚠ ${p.error} · ${p.fuente}</div>` : ''}</div></div>`
}
const panelB = (ps) => `<div class="panel" style="width:330px"><div class="cab"><span class="marca">PULSO</span><span class="estado">ritmo: normal</span></div>
<div style="padding:8px 16px 16px;display:grid;gap:12px">${ps.map(filaB).join('')}</div></div>`
const compactaB = (ps) => `<div class="panel" style="width:220px;padding:10px 12px;display:grid;gap:6px">${ps.map((p) => `<div style="display:flex;align-items:center;gap:8px">${gota(p, 34)}<div style="flex:1">${barra(p.h5, ritmo(p))}</div><div style="font:600 13px 'Segoe UI';width:34px;text-align:right">${Math.round(p.h5)}%</div></div>`).join('')}</div>`

// ---------- Variante C: Tira (barra horizontal fina, para el borde de la pantalla) ----------
function chipC(p) {
  return `<div style="display:flex;align-items:center;gap:8px;padding:0 10px;border-left:1px solid #ffffff14">${gota(p, 44)}
  <div><div style="display:flex;gap:8px;align-items:baseline"><span style="font-size:11.5px;font-weight:600">${p.nombre.split(' ')[0]}</span><span class="cifra" style="font-size:18px">${pct(p.h5)}</span></div>
  <div style="width:92px">${barra(p.h5, ritmo(p))}</div><div class="det" style="font-size:10.5px">${p.h5 >= 100 ? 'vuelve' : '↻'} ${falta(p.vuelve)}${p.sem != null ? ` · s ${p.sem}%` : ''}</div></div></div>`
}
const tiraC = (ps) => `<div class="panel" style="justify-self:start;border-radius:14px;display:inline-flex;align-items:center;padding:6px 8px 6px 14px;height:64px">
<span class="marca" style="writing-mode:vertical-rl;transform:rotate(180deg);font-size:9px">PULSO</span>${ps.map(chipC).join('')}
<svg width="90" height="40" style="margin-left:6px" aria-label="Últimas 24 h"><polyline fill="none" stroke="#D8203C" stroke-width="1.5" points="0,40 12,36 24,31 36,24 48,16 54,38 66,32 78,24 90,23"/><polyline fill="none" stroke="#E8E8E8" stroke-width="1" points="0,40 30,38 60,36 90,35"/></svg></div>`

const ps = [P.claude, P.codex]
const ps3 = [P.claude, P.codex, P.gemini]

const variantes = {
  'a-duo': {
    titulo: 'A · Dúo — una mascota grande por servicio',
    idea: 'Cada servicio tiene su gota, del mismo tamaño, una al lado de la otra. La cifra grande es lo gastado en 5 h; la barra lleva la marca de ritmo (blanca); la fina es la semana. Prioriza el vistazo y el personaje. Con tres proveedores se ensancha.',
    cuerpo: `<h2>Completa (2 y 3 proveedores)</h2><div class="fila">${panelA(ps)}${panelA(ps3)}</div>
<h2>Compacta · Mínima · Bandeja</h2><div class="fila" style="align-items:center">${compactaA(ps)}${minima(ps)}${bandeja}</div>
<h2>Estados</h2><div class="fila"><div><div class="etq">Claude agotado (dormido)</div>${panelA([agotado, P.codex], 'Claude descansando')}</div><div><div class="etq">Sin datos de Claude · Codex con error</div>${panelA([sinDatos, error], 'revisa Codex')}</div></div>`,
  },
  'b-lista': {
    titulo: 'B · Lista — filas por servicio, escala a N',
    idea: 'Una fila por proveedor con su gota pequeña a la izquierda, cifra a la derecha y dos barras. Más densa y más legible con 3–4 proveedores; el personaje pesa menos. La compacta son tres líneas.',
    cuerpo: `<h2>Completa (2 y 3 proveedores)</h2><div class="fila">${panelB(ps)}${panelB(ps3)}</div>
<h2>Compacta · Mínima · Bandeja</h2><div class="fila" style="align-items:center">${compactaB(ps3)}${minima(ps)}${bandeja}</div>
<h2>Estados</h2><div class="fila"><div><div class="etq">Claude agotado</div>${panelB([agotado, P.codex])}</div><div><div class="etq">Sin datos de Claude · Codex con error</div>${panelB([sinDatos, error])}</div></div>`,
  },
  'c-tira': {
    titulo: 'C · Tira — barra fina para el borde de la pantalla',
    idea: 'Una tira horizontal de 64 px de alto, pensada para pegarse arriba o encima de la barra de tareas: gota pequeña + cifra + cuenta atrás por servicio y la gráfica de 24 h dentro. Máxima densidad, mínimo espacio; el personaje es casi un icono.',
    cuerpo: `<h2>Completa (2 y 3 proveedores)</h2><div style="display:grid;gap:14px">${tiraC(ps)}${tiraC(ps3)}</div>
<h2>Mínima · Bandeja</h2><div class="fila" style="align-items:center">${minima(ps)}${bandeja}</div>
<h2>Estados</h2><div style="display:grid;gap:14px"><div><div class="etq">Claude agotado</div>${tiraC([agotado, P.codex])}</div><div><div class="etq">Codex con error (gota gris, último dato hace 26 min)</div>${tiraC([P.claude, error])}</div></div>`,
  },
}

const comunes = `<h2>Historial (común a las tres)</h2><div class="fila">${historial}${historialVacio}</div>
<h2>Ajustes (común a las tres)</h2>${ajustes}`

for (const [id, v] of Object.entries(variantes)) {
  const html = `<!doctype html><html lang="es-DO"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Pulso — ${v.titulo}</title><style>${css}.col{width:150px;display:grid;justify-items:center;gap:4px;text-align:center}.col .barra{width:120px}.filaB{display:flex;gap:12px;align-items:center}</style></head>
<body><h1>${v.titulo}</h1><p class="nota">${v.idea}</p><p class="nota">Datos de ejemplo: Claude 42 % en 5 h (renueva en 2 h 05 min), semana 7 %; Codex 12 % / 4 %; Gemini por archivo 61 % del día. La marca blanca en la barra es el ritmo uniforme: si la barra la pasa, vas más rápido de lo que dura la ventana.</p>
${v.cuerpo}${comunes}</body></html>`
  writeFileSync(join(aqui, `${id}.html`), html)
  console.log(id, Math.round(html.length / 1024), 'KB')
}
