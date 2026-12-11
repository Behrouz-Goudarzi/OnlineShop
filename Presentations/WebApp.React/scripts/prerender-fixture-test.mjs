import { spawn } from 'node:child_process';
import { cpSync, existsSync, lstatSync, mkdirSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { dirname, join, resolve, sep } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const scriptsRoot = dirname(fileURLToPath(import.meta.url));
const outputRoot = join(scriptsRoot, '.prerender-fixture-output');
const outputMarker = join(outputRoot, '.fixture-owned-by-prerender-fixture-test');
const sourceScript = join(scriptsRoot, 'prerender.mjs');
const blockedFetchPorts = new Set([
  1, 7, 9, 11, 13, 15, 17, 19, 20, 21, 22, 23, 25, 37, 42, 43, 53, 69, 77, 79, 87, 95,
  101, 102, 103, 104, 109, 110, 111, 113, 115, 117, 119, 123, 135, 139, 143, 179, 389,
  427, 465, 512, 513, 514, 515, 526, 530, 531, 532, 540, 548, 554, 556, 563, 587, 601,
  636, 989, 990, 993, 995, 1719, 1720, 1723, 2049, 3659, 4045, 5060, 5061, 6000, 6566,
  6665, 6666, 6667, 6668, 6669, 6697, 10080
]);
const fixtureProduct = Object.freeze({
  id: 'fixture-product-1',
  slug: 'deterministic-fixture-product',
  name: 'Deterministic Fixture Product',
  description: 'A fixed product record for offline prerender verification.',
  price: 125000,
  currency: 'IRR',
  unit: 'package',
  available: true,
  categoryId: 'fixture-category-1',
  imageUrl: null,
  quantityPolicy: { byWeight: false, minimumQuantity: 1, step: 1 }
});
const fixtureCategory = Object.freeze({
  id: 'fixture-category-1',
  slug: 'deterministic-fixture-category',
  name: 'Deterministic Fixture Category',
  imageUrl: null
});
const fixtureStory = Object.freeze({
  slug: 'deterministic-fixture-story',
  title: 'Deterministic Fixture Story',
  summary: 'A fixed story record for offline prerender verification.',
  productIds: [fixtureProduct.id],
  coverImageUrl: null
});
const fixtureStoryDetail = Object.freeze({
  slug: fixtureStory.slug,
  slides: [{ kind: 'Text', caption: 'Fixed fixture story step.' }]
});
const fixtureShell = '<!doctype html><html lang="fa"><head><meta charset="utf-8"><!--seo:start--><!--seo:end--></head><body><div id="root"></div></body></html>\n';
const fetchGuard = `
const nativeFetch = globalThis.fetch;
globalThis.fetch = (input, init) => {
  const url = new URL(typeof input === 'string' ? input : input.url);
  if (url.hostname !== '127.0.0.1' && url.hostname !== 'localhost') {
    throw new Error('Blocked non-loopback fetch in the deterministic prerender fixture.');
  }
  return nativeFetch(input, init);
};
`;

function ensureOutputRoot() {
  if (existsSync(outputRoot)) {
    if (lstatSync(outputRoot).isSymbolicLink()) {
      throw new Error(`Refusing to use a symbolic-link fixture output root: ${outputRoot}`);
    }
    if (!existsSync(outputMarker) || readFileSync(outputMarker, 'utf8') !== 'Owned by prerender-fixture-test.\n') {
      throw new Error(`Fixture output already exists without its ownership marker: ${outputRoot}`);
    }
    return;
  }

  mkdirSync(outputRoot, { recursive: true });
  writeFileSync(outputMarker, 'Owned by prerender-fixture-test.\n', 'utf8');
}

function ownedOutputPath(...segments) {
  const target = resolve(outputRoot, ...segments);
  if (!target.startsWith(`${resolve(outputRoot)}${sep}`)) {
    throw new Error(`Fixture output path escapes its owned root: ${target}`);
  }
  return target;
}

function removeOwnedOutput(target) {
  if (!existsSync(target)) return;
  const resolved = resolve(target);
  if (!resolved.startsWith(`${resolve(outputRoot)}${sep}`) || resolved === resolve(outputRoot)) {
    throw new Error(`Refusing to remove a path outside the fixture output root: ${resolved}`);
  }
  rmSync(resolved, { recursive: true, force: true });
}

function sendJson(response, body, statusCode = 200) {
  response.writeHead(statusCode, { 'content-type': 'application/json; charset=utf-8' });
  response.end(JSON.stringify(body));
}

function createFixtureServer() {
  return createServer((request, response) => {
    const url = new URL(request.url ?? '/', 'http://127.0.0.1');
    if (url.pathname === '/api/catalog/products') {
      sendJson(response, { items: [fixtureProduct], totalCount: 1 });
    } else if (url.pathname === '/api/catalog/categories') {
      sendJson(response, [fixtureCategory]);
    } else if (url.pathname === '/api/stories') {
      sendJson(response, [fixtureStory]);
    } else if (url.pathname === `/api/stories/${encodeURIComponent(fixtureStory.slug)}`) {
      sendJson(response, fixtureStoryDetail);
    } else {
      sendJson(response, { error: 'No deterministic fixture is registered for this path.' }, 404);
    }
  });
}

async function listenOnAllowedPort(server, maxAttempts = 8) {
  for (let attempt = 0; attempt < maxAttempts; attempt++) {
    await new Promise((resolveListen, rejectListen) => {
      const onError = (error) => {
        server.off('error', onError);
        rejectListen(error);
      };
      server.once('error', onError);
      server.listen(0, '127.0.0.1', () => {
        server.off('error', onError);
        resolveListen();
      });
    });

    const port = server.address()?.port;
    if (port && !blockedFetchPorts.has(port)) return port;
    await new Promise((resolveClose, rejectClose) => {
      server.close((error) => error ? rejectClose(error) : resolveClose());
    });
  }

  throw new Error(`Could not allocate a loopback fixture port after ${maxAttempts} attempts.`);
}

function runNode(script, guard, cwd, environment) {
  return new Promise((resolveRun, rejectRun) => {
    const child = spawn(process.execPath, ['--import', pathToFileURL(guard).href, script], {
      cwd,
      env: environment,
      stdio: ['ignore', 'pipe', 'pipe']
    });
    let stdout = '';
    let stderr = '';
    child.stdout.setEncoding('utf8').on('data', (chunk) => { stdout += chunk; });
    child.stderr.setEncoding('utf8').on('data', (chunk) => { stderr += chunk; });
    child.once('error', rejectRun);
    child.once('close', (code) => resolveRun({ code, stdout, stderr }));
  });
}

async function withFixtureServer(run) {
  const server = createFixtureServer();
  const port = await listenOnAllowedPort(server);
  try {
    return await run(`http://127.0.0.1:${port}`);
  } finally {
    await new Promise((resolveClose, rejectClose) => {
      server.close((error) => error ? rejectClose(error) : resolveClose());
    });
  }
}

async function runFixture(runNumber) {
  ensureOutputRoot();
  const runName = `run-${runNumber}`;
  const workspace = ownedOutputPath('workspaces', runName);
  const output = ownedOutputPath('dist', runName);
  removeOwnedOutput(workspace);
  removeOwnedOutput(output);
  mkdirSync(join(workspace, 'scripts'), { recursive: true });
  mkdirSync(join(workspace, 'dist'), { recursive: true });
  writeFileSync(join(workspace, 'dist', 'index.html'), fixtureShell, 'utf8');
  writeFileSync(join(workspace, 'scripts', 'prerender.mjs'), readFileSync(sourceScript), 'utf8');
  const guard = join(workspace, 'scripts', 'deny-non-loopback-fetch.mjs');
  writeFileSync(guard, fetchGuard, 'utf8');

  await withFixtureServer(async (api) => {
    const environment = {
      ...process.env,
      API_BASE_URL: api,
      VITE_API_BASE_URL: api,
      SITE_URL: 'https://fixture.storefront.invalid',
      VITE_SITE_URL: 'https://fixture.storefront.invalid',
      PRERENDER_CATALOG: 'true',
      TZ: 'UTC'
    };
    const result = await runNode(join(workspace, 'scripts', 'prerender.mjs'), guard, workspace, environment);
    if (result.code !== 0) {
      throw new Error(`Fixture run ${runNumber} failed (exit ${result.code}).\n${result.stdout}\n${result.stderr}`);
    }
    process.stdout.write(result.stdout);
  });

  mkdirSync(dirname(output), { recursive: true });
  cpSync(join(workspace, 'dist'), output, { recursive: true, force: false, errorOnExist: true });
  removeOwnedOutput(workspace);
  process.stdout.write(`Deterministic fixture output written to ${output}\n`);
}

function listFiles(root, relative = '') {
  const current = join(root, relative);
  return readdirSync(current, { withFileTypes: true })
    .sort((left, right) => left.name.localeCompare(right.name, 'en'))
    .flatMap((entry) => {
      const childRelative = relative ? join(relative, entry.name) : entry.name;
      return entry.isDirectory() ? listFiles(root, childRelative) : [childRelative];
    });
}

function assertOutputsMatch() {
  const first = ownedOutputPath('dist', 'run-1');
  const second = ownedOutputPath('dist', 'run-2');
  if (!existsSync(first) || !existsSync(second)) {
    throw new Error('Generate both runs first with --run=1 and --run=2, or use --run=both.');
  }

  const firstFiles = listFiles(first);
  const secondFiles = listFiles(second);
  if (JSON.stringify(firstFiles) !== JSON.stringify(secondFiles)) {
    throw new Error(`Fixture output file lists differ. run-1=${JSON.stringify(firstFiles)} run-2=${JSON.stringify(secondFiles)}`);
  }

  const mismatches = firstFiles.filter((relative) => !readFileSync(join(first, relative)).equals(readFileSync(join(second, relative))));
  if (mismatches.length > 0) {
    throw new Error(`Fixture output bytes differ: ${mismatches.join(', ')}`);
  }

  process.stdout.write(`Deterministic fixture outputs match byte-for-byte across ${firstFiles.length} files.\n`);
}

const runArgument = process.argv.slice(2).find((argument) => argument.startsWith('--run='))?.slice('--run='.length);
if (!['1', '2', 'both'].includes(runArgument)) {
  throw new Error('Usage: node scripts/prerender-fixture-test.mjs --run=1|2|both');
}

if (runArgument === 'both') {
  await runFixture(1);
  await runFixture(2);
  assertOutputsMatch();
} else {
  await runFixture(Number(runArgument));
}
