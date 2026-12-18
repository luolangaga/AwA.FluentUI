// Offline conversion only. The application reads vector frames with AwAUI.Svg.
// Run with Node 24 and a checkout of WinUIonWeb at 0f3a373 (MIT).
import { readFileSync, writeFileSync, readdirSync } from 'node:fs'
import { stripTypeScriptTypes } from 'node:module'
import { gzipSync } from 'node:zlib'
import { join } from 'node:path'

const src = join(process.argv[2] ?? '.refs/Win', 'src')
const read = file => readFileSync(join(src, file), 'utf8').replace(/\r\n/g, '\n')
const controls = file => read(`components/${file}`)
const out = 'src/AwA.FluentUI'
const components = readdirSync(join(src,'components')).filter(n=>n.endsWith('.vue')).map(n=>n.slice(0,-4))
writeFileSync('tests/WinUIonWeb.txt', components.sort().join('\n')+'\n')

// Keep the original timeline sampler, including expressions and cubic easing.
// Remove module imports and stop at the Vue registration boundary.
const copy = controls('copyFeedbackAnimation.ts').replace(/^import .*$/gm, '')
const visuals = controls('animatedIconVisuals.ts').split('export const animatedIconVisualSourceComponents')[0].replace(/^import .*$/gm, '')
const source = stripTypeScriptTypes(`const data=${controls('copyFeedback.lottie.json')};\n${copy}\nconst visualData=${controls('animatedIconVisualData.json')};\n${visuals}`)
const { animatedIconVisualSourceNames, createAnimatedIconSource, renderVisual } = await import('data:text/javascript;base64,'+Buffer.from(source).toString('base64'))
const logo = JSON.parse(controls('galleryLottieLogoData.json'))
const sources = animatedIconVisualSourceNames.map(createAnimatedIconSource)
sources.push({name:'LottieLogo1', size:{width:logo.size[0], height:logo.size[1]}, duration:logo.duration, markers:{}, FrameCount:()=>Math.round(logo.duration*60), render:p=>renderVisual(logo,p,'currentColor')})
for (const s of sources) {
  const n = s.FrameCount()
  const frames = Array.from({length:n+1}, (_,i)=>`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${s.size.width} ${s.size.height}">${s.render(i/n)}</svg>`)
  const payload = [s.duration,JSON.stringify(s.markers),...frames].join('\n')
  writeFileSync(`${out}/Visuals/Resources/${s.name}.gz`,gzipSync(payload,{level:9}))
  console.log(s.name, n, s.duration)
}
const symbols = [...controls('symbolGlyphs.ts').matchAll(/^  (\w+): \[(0x\w+), (0x\w+)\]/gm)]
writeFileSync(`${out}/Visuals/Symbol.g.cs`, `// Generated from WinUIonWeb symbolGlyphs.ts (MIT).\nnamespace AwA.FluentUI;\n\npublic enum Symbol\n{\n${symbols.map(([,name,,glyph])=>`    ${name} = ${glyph},`).join('\n')}\n}\n`)

// AwAUI resolves custom properties in its native style pipeline. Avoid installing
// browser layout resets and html selectors. Preserve the theme dictionaries.
const brushes = read('styles/winuiThemeBrushes.css').replace(':root:not(.theme-light):not([data-theme="light"])',':root:not([data-theme])')
writeFileSync(`${out}/Theme/Brushes.css`,brushes)
const styles = ['theme','buttonResources','dropDownButtonResources'].map(n=>read(`styles/${n}.css`)).join('\n')
const dict = {light:new Map(),dark:new Map(),contrast:new Map()}
const stack = []
for (const [,head,brace] of styles.replace(/\/\*[\s\S]*?\*\//g,'').matchAll(/([^{}]*)([{}])/g)) {
  if (brace === '{') { stack.push(head.trim()); continue }
  const selector = stack.pop()
  if (!/(:root|\.theme-|\.win-theme-scope)/.test(selector)) continue
  const forced = stack.some(s=>s.includes('forced-colors'))
  const dark = stack.some(s=>s.includes('prefers-color-scheme: dark'))
  for (const [,key,value] of head.matchAll(/(--[\w-]+):\s*([^;{}]+);/g)) {
    if (/url\(|env\(/.test(value)) continue
    if (forced || selector.includes('theme-high')) dict.contrast.set(key,value)
    if (forced) continue
    if (!dark && (selector.includes(':root') || selector.includes('theme-light'))) dict.light.set(key,value)
    if (dark || selector.includes('theme-dark')) dict.dark.set(key,value)
  }
}
const block = (sel,values)=>`${sel} {\n${[...values].map(([k,v])=>`  ${k}: ${v};`).join('\n')}\n}\n`
writeFileSync(`${out}/Theme/Metrics.css`, `/* Extracted from WinUIonWeb theme resources (MIT) */\n`+block(':root',dict.light)+block('[data-theme="dark"]',dict.dark)+block('[data-theme="high-contrast"]',dict.contrast)+`@media (prefers-color-scheme: dark) {\n${block(':root:not([data-theme])',dict.dark)}}\n`)
