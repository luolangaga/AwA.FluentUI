// Compares the upstream component API (Vue props/emits) with the native C# surface.
// Output: tests/upstream-api.txt with one line per component/prop: name<TAB>prop<TAB>present|missing
// Run: node tools/api-parity.mjs
import { readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

const componentsDir = '.refs/Win/src/components';
const vueFiles = readdirSync(componentsDir).filter(n => n.endsWith('.vue'));
const lines = [];

/** Extracts the top-level keys of a defineProps({ ... }) object literal. */
function propsOf(source) {
    const start = source.indexOf('defineProps(');
    if (start < 0) return [];
    let index = source.indexOf('{', start);
    if (index < 0) return [];
    let depth = 0;
    let body = '';
    for (; index < source.length; index++) {
        const ch = source[index];
        if (ch === '{') depth++;
        if (ch === '}') depth--;
        body += ch;
        if (depth === 0) break;
    }
    const names = [];
    depth = 0;
    let current = '';
    for (const ch of body) {
        if (ch === '{' || ch === '[' || ch === '(') depth++;
        else if (ch === '}' || ch === ']' || ch === ')') depth--;
        if (depth === 1 && ch === ',') {
            const key = current.trim().match(/^['"]?([A-Za-z_$][\w$]*)['"]?\s*:/);
            if (key) names.push(key[1]);
            current = '';
            continue;
        }
        if (depth >= 1) current += ch;
    }
    const key = current.trim().match(/^['"]?([A-Za-z_$][\w$]*)['"]?\s*:/);
    if (key) names.push(key[1]);
    return [...new Set(names)];
}

function eventsOf(source) {
    const names = new Set();
    for (const match of source.matchAll(/defineEmits\(\s*\[([^\]]*)\]/g))
        for (const item of match[1].matchAll(/['"]([\w:-]+)['"]/g)) names.add(item[1]);
    for (const match of source.matchAll(/emit\(\s*['"]([\w:-]+)['"]/g)) names.add(match[1]);
    return [...names];
}

for (const file of vueFiles) {
    const source = readFileSync(join(componentsDir, file), 'utf8');
    const name = file.slice(0, -4);
    for (const prop of propsOf(source)) lines.push(`${name}\tprop\t${prop}`);
    for (const event of eventsOf(source)) lines.push(`${name}\tevent\t${event}`);
}

writeFileSync('tests/upstream-api.txt', lines.join('\n') + '\n');
console.log(`${vueFiles.length} components, ${lines.length} api entries`);
