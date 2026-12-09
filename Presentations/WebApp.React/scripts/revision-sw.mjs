import { createHash } from 'node:crypto';
import { access, readFile, writeFile } from 'node:fs/promises';
import { isAbsolute, relative, resolve, sep } from 'node:path';
import { fileURLToPath } from 'node:url';

export function renderVersionedServiceWorker(source, revision) {
  if (!/^[a-f0-9]{12}$/.test(revision)) throw new Error('Service worker revision must be 12 lowercase hex characters.');
  const token = "'__BUILD_REVISION__'";
  if (!source.includes(token)) throw new Error('Service worker build revision token was not found.');
  return source.replaceAll(token, `'${revision}'`);
}

export function getIndexBuildAssets(indexHtml) {
  const assets = [];
  for (const match of indexHtml.matchAll(/<(script|link)\b[^>]*>/gi)) {
    const tagName = match[1];
    const tag = match[0];
    const isScript = tagName.toLowerCase() === 'script';
    const rel = tag.match(/\brel\s*=\s*(['"])(.*?)\1/i)?.[2]?.toLowerCase().split(/\s+/) ?? [];
    if (!isScript && !rel.some((value) => ['stylesheet', 'modulepreload'].includes(value))) continue;

    const attribute = isScript ? 'src' : 'href';
    const reference = tag.match(new RegExp(`\\b${attribute}\\s*=\\s*(['"])(.*?)\\1`, 'i'))?.[2];
    if (!reference) continue;

    const url = new URL(reference, 'https://build-assets.invalid');
    if (url.origin !== 'https://build-assets.invalid') continue;
    const pathname = decodeURIComponent(url.pathname);
    if (!pathname.startsWith('/') || pathname.startsWith('//')) continue;
    assets.push(pathname);
  }
  return [...new Set(assets)];
}

export async function renderBuildServiceWorker(source, indexHtml, distDirectory) {
  const precacheMatch = source.match(/const PRECACHE = \[([\s\S]*?)\];/);
  if (!precacheMatch) throw new Error('Service worker PRECACHE list was not found.');

  const declaredPaths = [...precacheMatch[1].matchAll(/(['"])(\/[^'"]*)\1/g)].map(([, , path]) => path);
  const indexAssets = getIndexBuildAssets(indexHtml);
  const paths = [...new Set([...declaredPaths, ...indexAssets])];
  const distRoot = resolve(distDirectory);

  for (const path of paths) {
    const target = resolve(distRoot, `.${path}`);
    const relativePath = relative(distRoot, target);
    if (relativePath === '..' || relativePath.startsWith(`..${sep}`) || isAbsolute(relativePath)) {
      throw new Error(`Service worker PRECACHE path escapes dist: ${path}.`);
    }
    try {
      await access(target);
    } catch {
      throw new Error(`Service worker PRECACHE asset is missing from dist: ${path}.`);
    }
  }

  const renderedList = `const PRECACHE = [\n${paths.map((path) => `  ${JSON.stringify(path)}`).join(',\n')}\n];`;
  return source.replace(precacheMatch[0], renderedList);
}

export async function createBuildRevision(distDirectory, serviceWorkerSource) {
  const [indexHtml, manifest] = await Promise.all(
    ['index.html', 'manifest.webmanifest'].map((name) => readFile(resolve(distDirectory, name)))
  );
  const serviceWorker = serviceWorkerSource ?? await readFile(resolve(distDirectory, 'sw.js'));
  return createHash('sha256').update(Buffer.concat([indexHtml, manifest, Buffer.from(serviceWorker)])).digest('hex').slice(0, 12);
}

async function main() {
  const distDirectory = resolve('dist');
  const workerPath = resolve(distDirectory, 'sw.js');
  const [worker, indexHtml] = await Promise.all([
    readFile(workerPath, 'utf8'),
    readFile(resolve(distDirectory, 'index.html'), 'utf8')
  ]);
  const workerWithAssets = await renderBuildServiceWorker(worker, indexHtml, distDirectory);
  const revision = await createBuildRevision(distDirectory, workerWithAssets);
  await writeFile(workerPath, renderVersionedServiceWorker(workerWithAssets, revision));
  process.stdout.write(`Service worker caches revised to ${revision}\n`);
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) await main();
