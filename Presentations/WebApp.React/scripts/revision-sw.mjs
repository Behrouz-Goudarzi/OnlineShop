import { createHash } from 'node:crypto';
import { readFile, writeFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

export function renderVersionedServiceWorker(source, revision) {
  if (!/^[a-f0-9]{12}$/.test(revision)) throw new Error('Service worker revision must be 12 lowercase hex characters.');
  const token = "'__BUILD_REVISION__'";
  if (!source.includes(token)) throw new Error('Service worker build revision token was not found.');
  return source.replaceAll(token, `'${revision}'`);
}

export async function createBuildRevision(distDirectory) {
  const inputs = await Promise.all(['index.html', 'manifest.webmanifest', 'sw.js'].map((name) => readFile(resolve(distDirectory, name))));
  return createHash('sha256').update(Buffer.concat(inputs)).digest('hex').slice(0, 12);
}

async function main() {
  const distDirectory = resolve('dist');
  const workerPath = resolve(distDirectory, 'sw.js');
  const worker = await readFile(workerPath, 'utf8');
  const revision = await createBuildRevision(distDirectory);
  await writeFile(workerPath, renderVersionedServiceWorker(worker, revision));
  process.stdout.write(`Service worker caches revised to ${revision}\n`);
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) await main();
