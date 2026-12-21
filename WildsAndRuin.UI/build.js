import { build } from 'esbuild';
import { copyFile, mkdir } from 'node:fs/promises';
import { resolve } from 'node:path';

const outdir = resolve('..', 'WildsAndRuin.API', 'wwwroot');
await mkdir(outdir, { recursive: true });
await build({ entryPoints: ['game.js'], bundle: true, minify: true, target: 'es2022', outdir });
await copyFile('index.html', resolve(outdir, 'index.html'));
