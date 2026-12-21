// Loopback server for the published browser Gallery.
// Usage: node tools/serve.mjs artifacts/gallery-web/wwwroot 5178
import { createServer } from 'node:http';
import { createReadStream } from 'node:fs';
import { realpath, stat } from 'node:fs/promises';
import { extname, isAbsolute, relative, resolve, sep } from 'node:path';
import { pipeline } from 'node:stream/promises';

const root = await realpath(process.argv[2] ?? 'artifacts/gallery-web/wwwroot');
const port = Number(process.argv[3] ?? 5178);
const types = {
    '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8',
    '.mjs': 'text/javascript; charset=utf-8', '.json': 'application/json; charset=utf-8',
    '.wasm': 'application/wasm', '.dat': 'application/octet-stream',
    '.css': 'text/css; charset=utf-8', '.png': 'image/png', '.svg': 'image/svg+xml',
    '.jpeg': 'image/jpeg', '.jpg': 'image/jpeg', '.webp': 'image/webp', '.ico': 'image/x-icon',
    '.woff2': 'font/woff2', '.ttf': 'font/ttf', '.mp4': 'video/mp4', '.webm': 'video/webm',
};

function encodingPreferences(header) {
    const qualities = new Map();
    for (const item of (header ?? '').toLowerCase().split(',')) {
        const [name, ...parameters] = item.split(';').map(value => value.trim());
        if (!name) continue;
        const q = parameters.find(value => value.startsWith('q='));
        const quality = q ? Number(q.slice(2)) : 1;
        qualities.set(name, Number.isFinite(quality) && quality >= 0 && quality <= 1 ? quality : 0);
    }
    const get = name => qualities.get(name) ?? qualities.get('*') ?? 0;
    return [['br', 'br'], ['gzip', 'gz']]
        .map(([name, extension]) => ({ name, extension, weight: get(name) }))
        .filter(entry => entry.weight > 0)
        .sort((a, b) => b.weight - a.weight);
}

async function insideRoot(file) {
    const actual = await realpath(file);
    const path = relative(root, actual);
    if (!path || path === '..' || path.startsWith('..' + sep) || isAbsolute(path)) throw new Error('outside root');
    const info = await stat(actual);
    if (!info.isFile()) throw new Error('not a file');
    return { actual, info };
}

createServer(async (request, response) => {
    if (request.method !== 'GET' && request.method !== 'HEAD') {
        response.writeHead(405, { allow: 'GET, HEAD' });
        response.end();
        return;
    }
    try {
        const pathname = decodeURIComponent(new URL(request.url ?? '/', 'http://localhost').pathname);
        const logical = resolve(root, '.' + (pathname.endsWith('/') ? pathname + 'index.html' : pathname));
        let file = await insideRoot(logical);
        let encoding;
        for (const entry of encodingPreferences(request.headers['accept-encoding'])) {
            try {
                file = await insideRoot(logical + '.' + entry.extension);
                encoding = entry.name;
                break;
            } catch { /* An uncompressed file is always a valid candidate. */ }
        }
        const fingerprinted = /\.[a-z0-9]{10}\.(?:wasm|js|json|dat)$/i.test(logical);
        const headers = {
            'content-type': types[extname(logical).toLowerCase()] ?? 'application/octet-stream',
            'content-length': file.info.size,
            'cache-control': fingerprinted ? 'public, max-age=31536000, immutable' : 'no-cache',
            'vary': 'Accept-Encoding',
        };
        if (encoding) headers['content-encoding'] = encoding;
        response.writeHead(200, headers);
        if (request.method === 'HEAD') response.end();
        else await pipeline(createReadStream(file.actual), response);
    } catch {
        if (!response.headersSent) {
            response.writeHead(404, { 'content-type': 'text/plain; charset=utf-8' });
            response.end('not found');
        } else if (!response.destroyed) response.destroy();
    }
}).listen(port, '127.0.0.1', () => console.log('serving ' + root + ' on http://127.0.0.1:' + port + '/'));
