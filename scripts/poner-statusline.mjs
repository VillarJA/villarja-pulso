#!/usr/bin/env node
// Pone la linea de estado de Pulso en ~/.claude/settings.json sin tocar nada mas.
// Se hace en Node y no en PowerShell: Windows PowerShell 5.1 lee el JSON como ANSI y estropea los
// caracteres no ASCII al reescribirlo (paso el 13-dic-2026 con «—» en autoMode).
// Uso: node scripts/poner-statusline.mjs [--reemplazar | --quitar]
// Salida: ya | otra:<comando> | puesta | quitada | no-habia
import { copyFileSync, existsSync, readFileSync, writeFileSync } from 'node:fs'
import { homedir } from 'node:os'
import { dirname, join, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const settings = join(homedir(), '.claude', 'settings.json')
const script = resolve(dirname(fileURLToPath(import.meta.url)), 'statusline.mjs').replaceAll('\\', '/')
const comando = `node "${script}"`

const crudo = existsSync(settings) ? readFileSync(settings, 'utf8') : '{}'
const bom = crudo.startsWith('\uFEFF')
const json = JSON.parse(crudo.replace(/^\uFEFF/, ''))
const actual = json.statusLine

if (process.argv.includes('--quitar')) {
  // Solo quita la linea de estado si es la de Pulso; otra, no se toca.
  if (actual?.command === comando) {
    delete json.statusLine
    writeFileSync(settings, `${bom ? '\uFEFF' : ''}${JSON.stringify(json, null, 2)}\n`, 'utf8')
    console.log('quitada')
  } else console.log(actual ? 'otra' : 'no-habia')
} else if (actual?.command === comando) {
  console.log('ya')
} else if (actual && !process.argv.includes('--reemplazar')) {
  console.log(`otra:${actual.command}`)
} else {
  if (existsSync(settings)) copyFileSync(settings, `${settings}.antes-de-pulso`)
  json.statusLine = { type: 'command', command: comando, padding: 0 }
  writeFileSync(settings, `${bom ? '\uFEFF' : ''}${JSON.stringify(json, null, 2)}\n`, 'utf8')
  console.log('puesta')
}
