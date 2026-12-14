// Genera las variantes de vistas del widget (HTML autocontenido, CSS en linea).
// Uso: node docs/diseno/variantes/generar.mjs
// Los sprites se incrustan en base64 desde app/Pulso/Assets/personajes/gota para que cada HTML se
// abra solo. Datos de ejemplo coherentes con el uso real medido el 13-dic-2026.
// Regla de lectura: TODO muestra lo que QUEDA (cifra, barra y Gota se vacian juntas). Rojo solo
// cuando queda 30 % o menos, y en la cuna de la marca.
import { readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const aqui = dirname(fileURLToPath(import.meta.url))
const sprites = join(aqui, '../../../app/Pulso/Assets/personajes/gota')
const ojos = JSON.parse(readFileSync(join(sprites, 'personaje.json'), 'utf8')).sprites
const cache = {}
const img = (nivel) => (cache[nivel] ??= `data:image/png;base64,${readFileSync(join(sprites, `nivel-${String(nivel).padStart(3, '0')}.png`)).toString('base64')}`)

// Proveedores de ejemplo: h5 = % USADO en la ventana corta (dato de origen); sem = % usado semana.
const P = {
  claude: { nombre: 'Claude Code', corto: 'Claude', h5: 42, sem: 7, vuelve: 125, fuente: 'sonda · hace 2 min' },
  codex: { nombre: 'Codex', corto: 'Codex', h5: 12, sem: 4, vuelve: 251, fuente: 'en vivo · hace 1 min' },
  gemini: { nombre: 'Gemini (ejemplo por archivo)', corto: 'Gemini', h5: 61, sem: null, vuelve: 610, fuente: 'archivo · hace 8 min', ventana: 'día' },
}
const agotado = { ...P.claude, h5: 100, sem: 31, vuelve: 72, fuente: 'sonda · hace 1 min' }
const sinDatos = { nombre: 'Claude Code', corto: 'Claude', sinDatos: 'Esperando datos: usa Claude Code o activa la sonda.' }
const sinSonda = { ...P.claude, fuente: 'terminal · hace 3 h 10 min', viejo: 'Sonda apagada: solo se actualiza desde la terminal.' }
const viejo = { ...P.codex, fuente: 'registro', viejo: 'Dato de hace 25 min.' }
const error = { ...P.codex, error: 'Codex no responde', fuente: 'último dato hace 26 min' }

const nb = ' ' // espacio duro entre numero y unidad
const falta = (m) => (m < 60 ? `${m}${nb}min` : `${Math.floor(m / 60)}${nb}h${nb}${String(m % 60).padStart(2, '0')}${nb}min`)
const queda = (p) => 100 - p.h5
const quedaSem = (p) => (p.sem == null ? null : 100 - p.sem)
const animo = (u) => (u >= 100 ? 'dormido' : u >= 90 ? 'agotado' : u >= 70 ? 'cansado' : u >= 40 ? 'concentrado' : 'fresco')
const nivel = (u) => { let q = Math.round((100 - u) / 10) * 10; if (q === 0 && u < 100) q = 10; return q }
// Lo que deberia quedar con gasto uniforme (posicion de la marca de ritmo).
const ritmo = (p) => { const v = p.ventana === 'día' ? 1440 : 300; return Math.round(100 * p.vuelve / v) }
const vuelve = (p) => `${p.h5 >= 100 ? 'vuelve' : 'renueva'} en ${falta(p.vuelve)}`
const sem = (p) => (p.sem != null ? `sem.${nb}${quedaSem(p)}${nb}%` : `ventana de 1${nb}${p.ventana}`)

// Una gota con ojos dibujados encima (como en el widget).
function gota(p, lado, conOjos = true) {
  if (p.sinDatos) return `<div class="gota vacia" style="--l:${lado}px" role="img" aria-label="${p.nombre}: sin datos"><img src="${img(0)}" alt=""></div>`
  const u = p.h5, a = animo(u), n = nivel(u)
  const o = ojos[`nivel-${String(n).padStart(3, '0')}`]
  const alto = o.alto * lado
  const f = { fresco: [1, 0], concentrado: [.62, 0], cansado: [.42, 7], agotado: [.26, 14], dormido: [.13, 0] }[a]
  const w = alto * (a === 'dormido' ? .85 : .58), h = Math.max(2, alto * f[0])
  const ojo = (x, y, s) => `<i style="left:${x * lado - w / 2}px;top:${y * lado - h / 2}px;width:${w}px;height:${h}px;transform:rotate(${s * f[1]}deg)"></i>`
  return `<div class="gota ${p.error || p.viejo ? 'gris' : ''}" style="--l:${lado}px" role="img" aria-label="${p.nombre}: queda ${queda(p)} %">
    <img src="${img(n)}" alt="">${conOjos ? ojo(o.ojos[0].x, o.ojos[0].y, -1) + ojo(o.ojos[1].x, o.ojos[1].y, 1) : ''}
    ${a === 'dormido' ? '<b class="z" aria-hidden="true">z</b>' : ''}</div>`
}

const barra = (q, marca, fina) => `<div class="barra ${fina ? 'fina' : ''}"><span style="width:${q}%" class="${q <= 30 ? 'roja' : ''}"></span>${marca != null ? `<em style="left:${marca}%" title="Lo que quedaría con un gasto uniforme"></em>` : ''}</div>`
const cifra = (p, t = 26) => `<div class="cifra" style="font-size:${t}px"><small>queda</small> ${queda(p)}<small>%</small></div>`
const punto = (p) => `<span class="punto ${p.error ? 'aviso' : p.viejo || p.sinDatos ? 'gris' : ''}" aria-hidden="true"></span>`
const avisos = (p) => `${p.error ? `<div class="aviso">⚠ ${p.error} · ${p.fuente}</div>` : ''}${p.viejo ? `<div class="det">${p.viejo}</div>` : ''}`

const css = `
:root{--fondo:#121212;--sup:#1C1C1C;--sup2:#262626;--texto:#EDEDED;--suave:#A8A8A8;--pista:#3A3A3A;--borde:#6F6F6F;--rojo:#C41230;--rojo2:#D8203C;--error:#FF8A80}
*{box-sizing:border-box}body{margin:0;background:#4f6280 linear-gradient(135deg,#55698a,#3b4a63);font:14px/1.45 "Segoe UI Variable Text","Segoe UI",system-ui,sans-serif;color:var(--texto);padding:32px}
h1{font:600 22px "Segoe UI Variable Display","Segoe UI";margin:0 0 4px}h2{font:600 12px "Segoe UI";letter-spacing:1.8px;text-transform:uppercase;color:#fff;margin:36px 0 12px}
p.nota{color:#fff;max-width:780px;margin:4px 0 0}.fila{display:flex;gap:28px;flex-wrap:wrap;align-items:flex-start}
.etq{font-size:12px;color:#fff;margin-bottom:6px}
.panel{position:relative;background:linear-gradient(#1C1C1CF2,#121212F2);border:1px solid #ffffff22;border-radius:22px;box-shadow:0 8px 28px #0007;overflow:hidden}
.panel::before{content:"";position:absolute;inset:0;background:linear-gradient(115deg,transparent 45%,#3A111940 78%,#C4123066);pointer-events:none}
.panel>*{position:relative}
.cab{display:flex;justify-content:space-between;align-items:center;padding:14px 18px 0}
.marca{font:600 12px Jura,"Segoe UI";letter-spacing:2.4px;color:var(--texto)}.cab .estado{font-size:12px;color:var(--suave)}
.gota{position:relative;width:var(--l);height:var(--l);flex:none}.gota img{width:100%;height:100%;display:block}
.gota i{position:absolute;background:#FFF8F2;border-radius:99px;box-shadow:0 0 6px #ffe6e0d9}
.gota.vacia img,.gota.gris img{filter:grayscale(1) brightness(.8)}.gota.gris i{opacity:.55}
.gota .z{position:absolute;right:8%;top:6%;font:700 15px Jura,"Segoe UI";color:var(--texto)}
.cifra{font:600 26px "Segoe UI Variable Display","Segoe UI";letter-spacing:-.5px;white-space:nowrap}.cifra small{font-size:12px;font-weight:400;color:var(--suave);letter-spacing:0;margin:0 1px}
.nombre{font-weight:600;font-size:13px;display:flex;align-items:center;gap:7px}
.punto{width:7px;height:7px;border-radius:9px;background:var(--texto);flex:none}.punto.gris{background:var(--borde)}.punto.aviso{background:var(--error)}
.det{font-size:12px;color:var(--suave)}.aviso{font-size:12px;color:var(--error)}
.barra{position:relative;height:5px;border-radius:3px;background:var(--pista);margin:4px 0}.barra.fina{height:2px}
.barra span{position:absolute;inset:0 auto 0 0;border-radius:inherit;background:linear-gradient(90deg,#CFCFCF,#F5F5F5)}.barra span.roja{background:linear-gradient(90deg,var(--rojo),var(--rojo2))}
.barra em{position:absolute;top:-1px;bottom:-1px;width:3px;margin-left:-1px;background:#121212;border:1px solid var(--texto);border-radius:2px}
.boton{display:inline-flex;align-items:center;gap:6px;justify-content:center;min-height:32px;padding:0 12px;border-radius:8px;border:1px solid #ffffff33;background:#ffffff10;color:var(--texto);font:inherit;font-size:13px;cursor:pointer}
.boton:hover{background:#ffffff1c}.boton:focus-visible,select:focus-visible,.sw:focus-visible,.tabs button:focus-visible{outline:2px solid var(--texto);outline-offset:2px}
.boton[aria-pressed="true"]{border-color:var(--texto)}.boton.mini{min-height:32px;min-width:32px;padding:0}
.ventana{background:var(--sup);border:1px solid #ffffff1f;border-radius:14px;box-shadow:0 10px 30px #0008;width:580px}
.ventana .tit{padding:14px 18px;border-bottom:1px solid #ffffff14;display:flex;justify-content:space-between;align-items:center;font-weight:600}
.ventana .cuerpo{padding:16px 18px}
.tabs{display:flex;gap:6px}.tabs button{min-height:32px;padding:0 12px;border-radius:7px;font:inherit;font-size:12px;color:var(--suave);background:none;border:0;cursor:pointer}.tabs button[aria-selected="true"]{background:var(--sup2);color:var(--texto)}
table{width:100%;border-collapse:collapse;font-size:12px}th{color:var(--suave);font-weight:600;text-align:left;padding:6px 4px;border-bottom:1px solid #ffffff14}td{padding:6px 4px;border-bottom:1px solid #ffffff0d}
.ajuste{display:flex;justify-content:space-between;align-items:center;padding:10px 0;border-bottom:1px solid #ffffff10;gap:16px}.ajuste:last-child{border:0}
.ajuste .t{font-weight:600;font-size:13px}.ajuste .d{font-size:12px;color:var(--suave)}
.sw{all:unset;flex:none;width:44px;height:32px;display:grid;place-items:center;cursor:pointer;border-radius:16px}
.sw span{width:40px;height:22px;border-radius:22px;background:var(--rojo);position:relative;border:1px solid var(--rojo)}.sw span::after{content:"";position:absolute;right:3px;top:3px;width:14px;height:14px;border-radius:9px;background:#fff}
.sw[aria-checked="false"] span{background:var(--sup2);border-color:var(--borde)}.sw[aria-checked="false"] span::after{right:auto;left:3px;background:var(--suave)}
select{background:var(--sup2);color:var(--texto);border:1px solid var(--borde);border-radius:8px;min-height:32px;padding:0 8px;font:inherit;font-size:13px}
.bandeja{display:inline-flex;align-items:center;gap:10px;background:#202022;border-radius:8px;padding:8px 12px;font-size:12px;color:var(--texto)}
.bandeja .ico{width:24px;height:24px;border-radius:6px;background:var(--sup2);border:1px solid var(--borde);display:grid;place-items:center;font:700 11px "Segoe UI";color:#fff}.bandeja .ico.roja{background:var(--rojo);border-color:var(--rojo)}
.escritorio{padding:22px;border-radius:12px}.escritorio.blanco{background:#F3F3F3}.escritorio.negro{background:#000}
`

// Grafica de 24 h (SVG): lo que QUEDA de la ventana corta. Series en claro y gris rotuladas, sin rojo.
function grafica(ancho = 540, alto = 120) {
  const serie = (pts, color, w, guion) => `<polyline fill="none" stroke="${color}" stroke-width="${w}" ${guion ? 'stroke-dasharray="5 4"' : ''} stroke-linejoin="round" points="${pts.map((v, i) => `${(i / (pts.length - 1)) * ancho},${alto - v / 100 * alto}`).join(' ')}"/>`
  const claude = [100, 96, 91, 85, 78, 70, 62, 54, 97, 92, 86, 80, 73, 67, 62, 58]
  const codex = [100, 100, 98, 98, 95, 93, 93, 92, 91, 91, 90, 90, 89, 89, 88, 88]
  const rejilla = [25, 50, 75].map((y) => `<line x1="0" x2="${ancho}" y1="${alto - y / 100 * alto}" y2="${alto - y / 100 * alto}" stroke="#ffffff14"/>`).join('')
  return `<svg width="${ancho}" height="${alto + 18}" role="img" aria-label="Lo que quedaba en las últimas 24 horas">${rejilla}${serie(claude, '#EDEDED', 2)}${serie(codex, '#A8A8A8', 1.5, true)}
  <text x="0" y="${alto + 14}" fill="#A8A8A8" font-size="12">ayer 20:00</text><text x="${ancho - 36}" y="${alto + 14}" fill="#A8A8A8" font-size="12">ahora</text></svg>`
}

const historial = `<div class="ventana"><div class="tit">Historial de consumo<div class="tabs" role="tablist"><button role="tab" aria-selected="true">24 h</button><button role="tab" aria-selected="false">7 días</button></div></div>
<div class="cuerpo"><div class="det" style="margin-bottom:6px">Lo que quedaba de la ventana de 5 h</div>${grafica()}
<div style="display:flex;gap:18px;margin:8px 0 14px;font-size:12px;flex-wrap:wrap"><span>━ Claude Code</span><span style="color:#A8A8A8">╍ Codex</span><span class="det">La subida de Claude a las 03:00 es el reinicio de su ventana.</span></div>
<table><thead><tr><th>Día</th><th>Claude: mínimo que quedó</th><th>Claude semana</th><th>Codex: mínimo</th><th>Codex semana</th><th>Incidencias</th></tr></thead><tbody>
<tr><td>sáb 13 dic</td><td>54 %</td><td>93 %</td><td>88 %</td><td>96 %</td><td>12 sondas (0,05 USD)</td></tr>
<tr><td>vie 12 dic</td><td>0 %</td><td>95 %</td><td>62 %</td><td>97 %</td><td>Claude agotado 1 h 40 min</td></tr>
<tr><td>jue 11 dic</td><td>29 %</td><td>98 %</td><td>94 %</td><td>99 %</td><td class="aviso">⚠ Codex no respondió 20:14–20:40</td></tr></tbody></table>
<div style="display:flex;justify-content:space-between;align-items:center;margin-top:14px;gap:12px"><span class="det">Se guarda en este equipo 90 días. El propio widget: 1,9 % de un núcleo, 52 MB.</span><button class="boton">Exportar CSV</button></div></div></div>`

const historialVacio = `<div class="ventana" style="width:360px"><div class="tit">Historial de consumo</div><div class="cuerpo" style="text-align:center;padding:28px 18px">
<div style="font-weight:600">Aún no hay historial</div><div class="det" style="margin-top:4px">Se guarda desde hoy: cada cambio de uso, cada sonda y lo que gasta el propio widget cada 15${nb}min.</div></div></div>`

const sw = (si, etiqueta) => `<button class="sw" role="switch" aria-checked="${si}" aria-label="${etiqueta}"><span></span></button>`
const ajustes = `<div class="ventana"><div class="tit">Ajustes</div><div class="cuerpo">
<div class="ajuste"><div><div class="t">Proveedores</div><div class="d">Encendidos y su orden. Cada uno tiene su gota.</div></div><div style="display:grid;gap:6px">
${['Claude Code', 'Codex'].map((n, i) => `<div style="display:flex;gap:6px;align-items:center"><button class="boton" aria-pressed="true" style="min-width:130px;justify-content:flex-start">✓ ${n}</button><button class="boton mini" aria-label="Subir ${n}" ${i === 0 ? 'disabled' : ''}>↑</button><button class="boton mini" aria-label="Bajar ${n}" ${i === 1 ? 'disabled' : ''}>↓</button></div>`).join('')}
<button class="boton">+ Añadir por archivo…</button></div></div>
<div class="ajuste"><div><div class="t">Sonda de Claude</div><div class="d">Lee el uso cuando trabajas en la app de Claude (no en la terminal). Como mucho 1 cada 5${nb}min y solo si estás usando Claude. ~0,004${nb}USD por sonda.</div></div>${sw(true, 'Sonda de Claude')}</div>
<div class="ajuste"><div><div class="t">Personaje</div><div class="d">Gota muestra con el líquido lo que queda.</div></div><select aria-label="Personaje"><option>Gota</option><option>Pulso</option><option>Bit</option></select></div>
<div class="ajuste"><div><div class="t">Vista</div><div class="d">También con doble clic en la mascota.</div></div><select aria-label="Vista"><option>Completa</option><option>Compacta</option><option>Mínima</option></select></div>
<div class="ajuste"><div><div class="t">Transparencia del panel</div><div class="d">Más transparente deja ver el escritorio; el texto mantiene el contraste.</div></div><select aria-label="Transparencia"><option>Opaco (95 %)</option><option>Medio (85 %)</option><option>Vidrio (75 %)</option></select></div>
<div class="ajuste"><div><div class="t">Siempre visible</div></div>${sw(true, 'Siempre visible')}</div>
<div class="ajuste"><div><div class="t">Iniciar con Windows</div></div>${sw(false, 'Iniciar con Windows')}</div>
<div class="ajuste"><div><div class="t">Historial</div><div class="d">90 días en este equipo.</div></div><button class="boton">Borrar historial…</button></div>
</div></div>`

const bandeja = (roja) => `<div class="bandeja"><span class="ico ${roja ? 'roja' : ''}">${roja ? '4' : '58'}</span>${roja ? `Claude: queda 4${nb}% · vuelve en 1${nb}h${nb}12${nb}min — Codex: queda 88${nb}%` : `Claude: queda 58${nb}% · renueva en 2${nb}h${nb}05${nb}min — Codex: queda 88${nb}%`}</div>`
const ninguno = `<div class="panel" style="width:300px"><div class="cab"><span class="marca">PULSO</span></div><div style="padding:14px 18px 18px;display:grid;gap:10px;justify-items:start"><div class="det">Ningún proveedor encendido.</div><button class="boton">Abrir Ajustes</button></div></div>`

// ---------- Variante A: Duo (una mascota grande por proveedor, en columnas) ----------
function colA(p) {
  if (p.sinDatos) return `<div class="col">${gota(p, 96)}<div class="nombre">${punto(p)}${p.corto}</div><div class="det">${p.sinDatos}</div></div>`
  return `<div class="col">${gota(p, 96)}<div class="nombre">${punto(p)}${p.corto}</div>
  ${cifra(p)}<div style="width:124px">${barra(queda(p), ritmo(p))}${p.sem != null ? barra(quedaSem(p), null, true) : '<div class="barra fina" style="visibility:hidden"></div>'}</div>
  <div class="det">${vuelve(p)}<br>${sem(p)}</div>${avisos(p)}${p.error ? '' : `<div class="det">${p.fuente}</div>`}</div>`
}
const panelA = (ps, est = 'con energía') => `<div class="panel" style="width:${ps.length * 160 + 24}px"><div class="cab"><span class="marca">PULSO</span><span class="estado">${est}</span></div>
<div style="display:flex;gap:6px;padding:6px 12px 16px">${ps.map(colA).join('')}</div></div>`
const compactaA = (ps) => `<div class="panel" style="padding:12px 16px;display:flex;gap:16px">${ps.map((p) => `<div style="text-align:center">${gota(p, 72)}<div class="cifra" style="font-size:15px">${queda(p)}<small>%</small></div><div class="det">${p.corto}</div></div>`).join('')}</div>`
const minima = (ps) => { const peor = ps.reduce((a, b) => (b.h5 > a.h5 ? b : a)); return `<div style="text-align:center;width:120px">${gota(peor, 110)}<div style="display:flex;gap:6px;justify-content:center" aria-label="${ps.map((p) => `${p.corto}: queda ${queda(p)} %`).join(', ')}">${ps.map((p) => `<span title="${p.corto}: queda ${queda(p)} %" style="width:9px;height:9px;border-radius:9px;background:${queda(p) <= 30 ? '#D8203C' : '#EDEDED'}"></span>`).join('')}</div><div class="det" style="color:#fff">la gota es ${peor.corto}</div></div>` }

// ---------- Variante B: Lista (filas apiladas, escala a N proveedores) ----------
function filaB(p) {
  if (p.sinDatos) return `<div class="filaB">${gota(p, 72)}<div style="flex:1"><div class="nombre">${punto(p)}${p.nombre}</div><div class="det">${p.sinDatos}</div></div></div>`
  return `<div class="filaB">${gota(p, 72)}<div style="flex:1;min-width:0">
  <div style="display:flex;justify-content:space-between;align-items:baseline;gap:8px"><div class="nombre">${punto(p)}${p.nombre}</div>${cifra(p, 20)}</div>
  ${barra(queda(p), ritmo(p))}${p.sem != null ? barra(quedaSem(p), null, true) : ''}
  <div class="det">${vuelve(p)} · ${sem(p)}</div>${avisos(p)}</div></div>`
}
const panelB = (ps, est = 'con energía') => `<div class="panel" style="width:360px"><div class="cab"><span class="marca">PULSO</span><span class="estado">${est}</span></div>
<div style="padding:8px 16px 16px;display:grid;gap:12px">${ps.map(filaB).join('')}</div></div>`
const compactaB = (ps) => `<div class="panel" style="width:250px;padding:10px 14px;display:grid;gap:4px">${ps.map((p) => `<div style="display:flex;align-items:center;gap:8px"><span style="width:52px;font-size:12px;font-weight:600">${p.corto}</span><div style="flex:1">${barra(queda(p), ritmo(p))}</div><div class="cifra" style="font-size:14px;width:42px;text-align:right">${queda(p)}<small>%</small></div></div>`).join('')}</div>`

// ---------- Variante C: Tira (barra horizontal fina, para el borde de la pantalla) ----------
function chipC(p) {
  if (p.sinDatos) return `<div class="chip">${gota(p, 72)}<div><div class="nombre">${punto(p)}${p.corto}</div><div class="det" style="max-width:150px">${p.sinDatos}</div></div></div>`
  return `<div class="chip">${gota(p, 72)}
  <div><div style="display:flex;gap:8px;align-items:baseline"><span class="nombre">${punto(p)}${p.corto}</span>${cifra(p, 18)}</div>
  <div style="width:120px">${barra(queda(p), ritmo(p))}</div><div class="det">${vuelve(p)} · ${p.sem != null ? `sem.${nb}${quedaSem(p)}${nb}%` : `1${nb}${p.ventana}`}</div>${avisos(p)}</div></div>`
}
const tiraC = (ps) => `<div class="panel" style="justify-self:start;border-radius:14px;display:inline-flex;align-items:center;padding:6px 10px 6px 14px;min-height:84px">
<span class="marca" style="writing-mode:vertical-rl;transform:rotate(180deg)">PULSO</span>${ps.map(chipC).join('')}
<div class="chip" style="padding-right:4px"><svg width="96" height="44" aria-label="Lo que quedaba en 24 h"><polyline fill="none" stroke="#EDEDED" stroke-width="1.5" points="0,0 12,4 24,9 36,16 48,24 54,2 66,8 78,14 96,18"/><polyline fill="none" stroke="#A8A8A8" stroke-dasharray="4 3" stroke-width="1.2" points="0,0 30,2 60,4 96,5"/></svg></div></div>`

const ps = [P.claude, P.codex]
const ps3 = [P.claude, P.codex, P.gemini]

const variantes = {
  'a-duo': {
    titulo: 'A · Dúo — una mascota grande por servicio',
    idea: 'Cada servicio tiene su gota, del mismo tamaño, una al lado de la otra. Lo que queda manda: la cifra, la barra y el líquido bajan juntos. La marca oscura en la barra es lo que quedaría con un gasto uniforme. Prioriza el vistazo y el personaje; con tres proveedores se ensancha.',
    completa: (x, e) => panelA(x, e), compacta: compactaA,
  },
  'b-lista': {
    titulo: 'B · Lista — filas por servicio, escala a N',
    idea: 'Una fila por proveedor con su gota a la izquierda, cifra a la derecha y dos barras. Más densa y más legible con 3–4 proveedores; el personaje pesa menos. La compacta son líneas con nombre y barra, sin gota.',
    completa: (x, e) => panelB(x, e), compacta: compactaB,
  },
  'c-tira': {
    titulo: 'C · Tira — barra horizontal para el borde de la pantalla',
    idea: 'Una tira horizontal pensada para pegarse arriba o encima de la barra de tareas: gota + cifra + cuenta atrás por servicio y la gráfica de 24 h dentro. Máxima densidad en el mínimo alto.',
    completa: (x) => tiraC(x), compacta: (x) => tiraC(x).replace(/<div class="chip" style="padding-right:4px">[\s\S]*?<\/svg><\/div>/, ''),
  },
}

for (const [id, v] of Object.entries(variantes)) {
  const cuerpo = `<h2>Completa (2 y 3 proveedores)</h2><div class="fila">${v.completa(ps)}${v.completa(ps3)}</div>
<h2>Compacta · Mínima · Bandeja</h2><div class="fila" style="align-items:center">${v.compacta(ps)}${minima(ps)}<div style="display:grid;gap:8px">${bandeja(false)}${bandeja(true)}</div></div>
<h2>Estados</h2><div class="fila">
<div><div class="etq">Claude agotado (dormido)</div>${v.completa([agotado, P.codex], 'Claude descansando')}</div>
<div><div class="etq">Sin datos de Claude · Codex con error</div>${v.completa([sinDatos, error], 'revisa Codex')}</div>
<div><div class="etq">Sonda apagada · dato viejo</div>${v.completa([sinSonda, viejo], 'datos viejos')}</div>
<div><div class="etq">Ningún proveedor encendido</div>${ninguno}</div></div>
<h2>Sobre escritorio claro y oscuro</h2><div class="fila"><div class="escritorio blanco">${v.completa(ps)}</div><div class="escritorio negro">${v.completa(ps)}</div></div>`
  const html = `<!doctype html><html lang="es-DO"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Pulso — ${v.titulo}</title><style>${css}.col{width:160px;display:grid;justify-items:center;align-content:start;gap:4px;text-align:center}.filaB{display:flex;gap:12px;align-items:center}.chip{display:flex;align-items:center;gap:8px;padding:0 12px;border-left:1px solid #ffffff14}</style></head>
<body><h1>${v.titulo}</h1><p class="nota">${v.idea}</p><p class="nota">Ejemplo con el uso real del 13-dic-2026: a Claude le queda 58 % de su ventana de 5 h (renueva en 2 h 05 min) y 93 % de la semana; a Codex, 88 % y 96 %. Gemini es un ejemplo de proveedor por archivo: hoy no está integrado. Rojo solo cuando queda 30 % o menos.</p>
${cuerpo}<h2>Historial (común a las tres)</h2><div class="fila">${historial}${historialVacio}</div>
<h2>Ajustes (común a las tres)</h2>${ajustes}</body></html>`
  writeFileSync(join(aqui, `${id}.html`), html)
  console.log(id, Math.round(html.length / 1024), 'KB')
}
