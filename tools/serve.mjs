// Minimal static file server for verifying the published docs site.
// Usage: node tools/serve.mjs artifacts/docs-web/wwwroot 5178
import { createServer } from 'node:http';
import { readFile, stat } from 'node:fs/promises';
import { extname, join, normalize } from 'node:path';

const root = process.argv[2] ?? 'artifacts/docs-web/wwwroot';
const port = Number(process.argv[3] ?? 5178);
const types = {
    '.html': 'text/html; charset=utf-8',
    '.js': 'text/javascript; charset=utf-8',
    '.json': 'application/json',
    '.wasm': 'application/wasm',
    '.dat': 'application/octet-stream',
    '.br': 'application/octet-stream',
    '.gz': 'application/gzip',
    '.css': 'text/css; charset=utf-8',
    '.png': 'image/png',
    '.ico': 'image/x-icon',
};

createServer(async (request, response) => {
    try {
        const url = decodeURIComponent((request.url ?? '/').split('?')[0]);
        const target = join(root, normalize(url === '/' ? '/index.html' : url));
        const info = await stat(target);
        if (!info.isFile()) throw new Error('not a file');
        const body = await readFile(target);
        response.writeHead(200, {
            'content-type': types[extname(target)] ?? 'application/octet-stream',
            'content-length': body.length,
            'cache-control': 'no-store',
        });
        response.end(body);
    } catch {
        response.writeHead(404, { 'content-type': 'text/plain; charset=utf-8' });
        response.end('not found');
    }
}).listen(port, '127.0.0.1', () => console.log(`serving ${root} on http://127.0.0.1:${port}/`));
