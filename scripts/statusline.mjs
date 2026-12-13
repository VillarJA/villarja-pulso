#!/usr/bin/env node
// Linea de estado de Claude Code para Villar JA Pulso.
// Claude Code la ejecuta con un JSON por stdin que trae `rate_limits` (five_hour, seven_day) en los
// planes de suscripcion. Este script guarda esos limites en
// %LOCALAPPDATA%\VillarJA\Pulso\claude.json (lo vigila el widget) y pinta una linea corta.
// No toca credenciales ni hace llamadas de red.
// settings.json: "statusLine": { "type": "command", "command": "node D:/VillarJA/corporate/villarja-pulso/scripts/statusline.mjs" }
import { mkdirSync, renameSync, writeFileSync } from 'node:fs'
import { basename, join } from 'node:path'

const leer = async () => {
  let s = ''
  for await (const c of process.stdin) s += c
  return s
}

const carpeta = join(process.env.LOCALAPPDATA || join(process.env.USERPROFILE || '.', 'AppData', 'Local'), 'VillarJA', 'Pulso')

try {
  const datos = JSON.parse((await leer()) || '{}')
  const rl = datos.rate_limits
  // Diagnostico: cuando corrio y que trajo (solo nombres de campos y si hubo limites; nada mas).
  mkdirSync(carpeta, { recursive: true })
  writeFileSync(join(carpeta, 'statusline.json'), JSON.stringify({
    corrio: new Date().toISOString(),
    version: datos.version ?? null,
    campos: Object.keys(datos),
    limites: rl ? Object.keys(rl) : null,
  }))
  if (rl && (rl.five_hour || rl.seven_day)) {
    mkdirSync(carpeta, { recursive: true })
    const destino = join(carpeta, 'claude.json')
    const tmp = `${destino}.${process.pid}.tmp`
    writeFileSync(tmp, JSON.stringify({ rate_limits: rl, actualizado: Date.now(), modelo: datos.model?.display_name ?? null }))
    renameSync(tmp, destino)
  }

  const pct = (v) => (v == null ? '–' : `${Math.round(v)}%`)
  const partes = []
  if (datos.model?.display_name) partes.push(datos.model.display_name)
  const dir = datos.workspace?.current_dir || datos.cwd
  if (dir) partes.push(basename(dir))
  if (rl) partes.push(`5h ${pct(rl.five_hour?.used_percentage)} · sem ${pct(rl.seven_day?.used_percentage)}`)
  process.stdout.write(partes.join('  ·  '))
} catch {
  // Una linea de estado nunca debe romper Claude Code.
  process.stdout.write('')
}
