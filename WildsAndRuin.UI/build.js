import { build } from 'esbuild';
import { createHash } from 'node:crypto';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { resolve } from 'node:path';

const outdir = resolve('..', 'WildsAndRuin.API', 'wwwroot');
await mkdir(outdir, { recursive: true });
await build({ entryPoints: ['game.js'], bundle: true, minify: true, target: 'es2022', outdir });
const [html, js, css] = await Promise.all([
  readFile('index.html', 'utf8'), readFile(resolve(outdir, 'game.js')), readFile(resolve(outdir, 'game.css'))
]);
const version = createHash('sha256').update(html).update(js).update(css).digest('hex');
await writeFile(resolve(outdir, 'index.html'), html.replaceAll('__GAME_VERSION__', version));
await writeFile(resolve(outdir, 'version.json'), JSON.stringify({ version }));
