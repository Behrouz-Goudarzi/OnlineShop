import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { createServer } from 'node:http';
import { mkdtempSync, mkdirSync, readFileSync, rmSync, writeFileSync, copyFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import test from 'node:test';

const sourceRoot = fileURLToPath(new URL('..', import.meta.url));

function createBuildRoot() {
  const root = mkdtempSync(join(tmpdir(), 'onlineshop-prerender-'));
  mkdirSync(join(root, 'scripts'), { recursive: true });
  mkdirSync(join(root, 'dist'), { recursive: true });
  copyFileSync(join(sourceRoot, 'scripts', 'prerender.mjs'), join(root, 'scripts', 'prerender.mjs'));
  copyFileSync(join(sourceRoot, 'scripts', 'verify-prerender.mjs'), join(root, 'scripts', 'verify-prerender.mjs'));
  writeFileSync(
    join(root, 'dist', 'index.html'),
    '<!doctype html><html><head><!--seo:start--><!--seo:end--></head><body><div id="root"></div></body></html>',
    'utf8'
  );
  const guard = join(root, 'scripts', 'deny-non-loopback-fetch.mjs');
  writeFileSync(guard, `
const nativeFetch = globalThis.fetch;
globalThis.fetch = (input, init) => {
  const url = new URL(typeof input === 'string' ? input : input.url);
  if (url.hostname !== '127.0.0.1' && url.hostname !== 'localhost') {
    throw new Error('Blocked non-loopback fetch in prerender test.');
  }
  return nativeFetch(input, init);
};
`, 'utf8');
  return { root, guard };
}

function runNode(root, guard, script, env) {
  return new Promise((resolve, reject) => {
    const child = spawn(process.execPath, ['--import', pathToFileURL(guard).href, script], { cwd: root, env, stdio: ['ignore', 'pipe', 'pipe'] });
    let stdout = '';
    let stderr = '';
    child.stdout.setEncoding('utf8').on('data', (chunk) => { stdout += chunk; });
    child.stderr.setEncoding('utf8').on('data', (chunk) => { stderr += chunk; });
    child.once('error', reject);
    child.once('close', (code) => resolve({ code, stdout, stderr }));
  });
}

async function withFixtureApi(run) {
  const requests = [];
  const product = {
    id: 'fixture-product',
    name: 'محصول آزمایشی',
    description: 'توضیح نمونه برای صفحهٔ پویا',
    price: 125000,
    currency: 'IRR',
    unit: 'بسته',
    available: true,
    quantityPolicy: { byWeight: false, minimumQuantity: 1, step: 1 }
  };
  const server = createServer((request, response) => {
    requests.push(request.url);
    response.setHeader('content-type', 'application/json; charset=utf-8');
    if (request.url.startsWith('/api/catalog/products?')) {
      response.end(JSON.stringify({ items: [product], totalCount: 1 }));
    } else if (request.url === '/api/catalog/categories' || request.url === '/api/stories') {
      response.end('[]');
    } else {
      response.statusCode = 404;
      response.end('{}');
    }
  });
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  try {
    await run(`http://127.0.0.1:${server.address().port}`, requests);
  } finally {
    await new Promise((resolve, reject) => server.close((error) => error ? reject(error) : resolve()));
  }
}

function testEnv(api, catalogMode) {
  return {
    ...process.env,
    VITE_API_BASE_URL: api,
    API_BASE_URL: api,
    VITE_SITE_URL: 'https://storefront.test',
    SITE_URL: 'https://storefront.test',
    PRERENDER_CATALOG: catalogMode
  };
}

test('default prerender is offline and does not call the configured API', async () => {
  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'false'));
      assert.equal(build.code, 0, build.stderr || build.stdout);
      assert.equal(requests.length, 0, `default build made ${requests.length} API request(s)`);
      const verify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), testEnv(api, 'false'));
      assert.equal(verify.code, 0, verify.stderr || verify.stdout);
      assert.match(verify.stdout, /Verified \d+ prerendered routes/);
      assert.doesNotMatch(readFileSync(join(root, 'dist', 'sitemap.xml'), 'utf8'), /fixture-product/);

      const releaseVerify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), {
        ...testEnv(api, 'false'),
        PRERENDER_REQUIRE_CATALOG: 'true'
      });
      assert.notEqual(releaseVerify.code, 0, 'release verification must reject static-only output');
      assert.match(releaseVerify.stderr, /requires at least one prerendered product, category, or story route/);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  });
});

test('explicit catalogue prerender writes dynamic HTML and sitemap entries from a local fixture', async () => {
  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const env = testEnv(api, 'true');
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), env);
      assert.equal(build.code, 0, build.stderr || build.stdout);
      assert.ok(requests.length >= 3, `expected catalogue fixture requests, got ${requests.length}`);

      const html = readFileSync(join(root, 'dist', 'products', 'fixture-product', 'index.html'), 'utf8');
      const sitemap = readFileSync(join(root, 'dist', 'sitemap.xml'), 'utf8');
      assert.match(html, /<h1>محصول آزمایشی<\/h1>/);
      assert.match(html, /"@type":"Product"/);
      assert.match(sitemap, /https:\/\/storefront\.test\/products\/fixture-product/);

      const verify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), {
        ...env,
        PRERENDER_REQUIRE_CATALOG: 'true'
      });
      assert.equal(verify.code, 0, verify.stderr || verify.stdout);
      assert.match(verify.stdout, /Verified \d+ prerendered routes/);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  });
});
