// Collects source characters for the embedded browser fonts.
// Run: node tools/collect-chars.mjs
import { mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

const roots = ["samples/AwA.FluentUI.Gallery", "samples/AwA.FluentUI.Gallery.Browser", "samples/AwA.FluentUI.QuickStart", "src/AwA.FluentUI"];
const files = [];
const walk = dir => {
    for (const entry of readdirSync(dir, { withFileTypes: true })) {
        const path = join(dir, entry.name);
        if (entry.isDirectory()) {
            if (!["obj", "bin", "Assets"].includes(entry.name)) walk(path);
        }
        else if (/\.(cs|css)$/.test(entry.name)) files.push(path);
    }
};
roots.forEach(walk);

const chars = new Set();
// Latin, digits, punctuation, CJK punctuation and the box-drawing glyphs used in diagrams.
for (let c = 0x20; c <= 0x7e; c++) chars.add(String.fromCharCode(c));
for (let c = 0xa0; c <= 0xff; c++) chars.add(String.fromCharCode(c));
for (let c = 0x2000; c <= 0x206f; c++) chars.add(String.fromCharCode(c));
for (let c = 0x2190; c <= 0x21ff; c++) chars.add(String.fromCharCode(c));
for (let c = 0x2500; c <= 0x257f; c++) chars.add(String.fromCharCode(c));
for (let c = 0x3000; c <= 0x303f; c++) chars.add(String.fromCharCode(c));
for (let c = 0xff00; c <= 0xffef; c++) chars.add(String.fromCharCode(c));

for (const file of files) {
    for (const char of readFileSync(file, 'utf8')) {
        const code = char.codePointAt(0);
        if ((code >= 0x3400 && code <= 0x4dbf) || (code >= 0x4e00 && code <= 0x9fff)) chars.add(char);
    }
}

mkdirSync('artifacts', { recursive: true });
writeFileSync('artifacts/gallery-chars.txt', [...chars].sort().join(''));
console.log(`${files.length} files, ${chars.size} characters`);
