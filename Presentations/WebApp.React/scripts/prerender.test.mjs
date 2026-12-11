import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { createServer } from 'node:http';
import { existsSync, mkdtempSync, mkdirSync, readFileSync, rmSync, writeFileSync, copyFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import test from 'node:test';

const sourceRoot = fileURLToPath(new URL('..', import.meta.url));
const blockedFetchPorts = new Set([
  1, 7, 9, 11, 13, 15, 17, 19, 20, 21, 22, 23, 25, 37, 42, 43, 53, 69, 77, 79, 87, 95,
  101, 102, 103, 104, 109, 110, 111, 113, 115, 117, 119, 123, 135, 139, 143, 179, 389,
  427, 465, 512, 513, 514, 515, 526, 530, 531, 532, 540, 548, 554, 556, 563, 587, 601,
  636, 989, 990, 993, 995, 1719, 1720, 1723, 2049, 3659, 4045, 5060, 5061, 6000, 6566,
  6665, 6666, 6667, 6668, 6669, 6697, 10080
]);
const maxFixturePortAttempts = 5;

function closeFixtureListener(server) {
  return new Promise((resolve, reject) => {
    server.close((error) => error ? reject(error) : resolve());
  });
}

async function withFetchAllowedListener(server, run, maxAttempts = maxFixturePortAttempts) {
  for (let attempt = 0; attempt < maxAttempts; attempt++) {
    await new Promise((resolve, reject) => {
      const onError = (error) => {
        server.off('error', onError);
        reject(error);
      };
      server.once('error', onError);
      server.listen(0, '127.0.0.1', () => {
        server.off('error', onError);
        resolve();
      });
    });

    const port = server.address()?.port;
    if (port && !blockedFetchPorts.has(port)) {
      try {
        return await run(port);
      } finally {
        await closeFixtureListener(server);
      }
    }
    await closeFixtureListener(server);
  }

  throw new Error(`Could not allocate a fetch-allowed fixture port after ${maxAttempts} attempts.`);
}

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
import { appendFileSync } from 'node:fs';
const nativeFetch = globalThis.fetch;
globalThis.fetch = (input, init) => {
  const url = new URL(typeof input === 'string' ? input : input.url);
  if (process.env.PRERENDER_FETCH_TRACE) appendFileSync(process.env.PRERENDER_FETCH_TRACE, url.pathname + url.search + '\\n', 'utf8');
  if (url.hostname !== '127.0.0.1' && url.hostname !== 'localhost') {
    throw new Error('Blocked non-loopback fetch in prerender test.');
  }
  if (process.env.PRERENDER_FETCH_REJECT_PATH === url.pathname) {
    return Promise.reject(new TypeError('Mocked network failure from prerender test.'));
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

async function withFixtureApi(run, storyFixture = null) {
  const requests = [];
  const product = {
    id: 'fixture-product',
    slug: 'fixture-product',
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
      const page = Number(new URL(request.url, 'http://fixture').searchParams.get('page') ?? 1);
      const products = (storyFixture?.productsByPage?.[page] ?? storyFixture?.products ?? [product])
        .map((item) => item.slug === undefined ? { ...item, slug: item.id } : item);
      const pageItems = storyFixture?.itemsByPage ?? {};
      const pageTotals = storyFixture?.totalCountByPage ?? {};
      const totalCount = Object.hasOwn(pageTotals, page) ? pageTotals[page] : storyFixture?.totalCount ?? products.length;
      const responseBody = {};
      if (!storyFixture?.omitItemsPages?.includes(page)) {
        responseBody.items = Object.hasOwn(pageItems, page) ? pageItems[page] : products;
      }
      if (!storyFixture?.omitTotalCountPages?.includes(page)) responseBody.totalCount = totalCount;
      response.end(JSON.stringify(responseBody));
    } else if (request.url === '/api/catalog/categories') {
      response.end(JSON.stringify(storyFixture && Object.hasOwn(storyFixture, 'categories') ? storyFixture.categories : []));
    } else if (request.url === '/api/stories') {
      response.end(JSON.stringify(storyFixture && Object.hasOwn(storyFixture, 'stories') ? storyFixture.stories : []));
    } else if (request.url.startsWith('/api/stories/')) {
      const slug = decodeURIComponent(request.url.slice('/api/stories/'.length));
      if (storyFixture?.failedSlug === slug) {
        response.statusCode = 503;
        response.end('{}');
      } else if (storyFixture?.strictStoryDetails && !Object.hasOwn(storyFixture.details ?? {}, slug)) {
        response.statusCode = 500;
        response.end(JSON.stringify({ error: 'Unexpected story detail request', slug }));
      } else if (Object.hasOwn(storyFixture?.storyDetailBodies ?? {}, slug)) {
        response.end(storyFixture.storyDetailBodies[slug]);
      } else {
        response.end(JSON.stringify(storyFixture?.details?.[slug] ?? { slides: [] }));
      }
    } else {
      response.statusCode = 404;
      response.end('{}');
    }
  });
  await withFetchAllowedListener(server, (port) => run(`http://127.0.0.1:${port}`, requests));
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

for (const endpointCase of [
  { endpoint: 'categories', path: '/api/catalog/categories', value: null, received: 'null' },
  { endpoint: 'categories', path: '/api/catalog/categories', value: 'invalid', received: 'string' },
  { endpoint: 'categories', path: '/api/catalog/categories', value: { items: [] }, received: 'object' },
  { endpoint: 'stories', path: '/api/stories', value: null, received: 'null' },
  { endpoint: 'stories', path: '/api/stories', value: 'invalid', received: 'string' },
  { endpoint: 'stories', path: '/api/stories', value: { items: [] }, received: 'object' }
]) {
  test(`catalog prerender rejects ${endpointCase.received} ${endpointCase.path} response before writing dynamic output`, async () => {
    const fixture = endpointCase.endpoint === 'categories'
      ? { categories: endpointCase.value, stories: [{ slug: 'valid-story', title: 'Valid story' }] }
      : { categories: [], stories: endpointCase.value };

    await withFixtureApi(async (api, requests) => {
      const { root, guard } = createBuildRoot();
      try {
        const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
        assert.notEqual(build.code, 0, 'malformed list must fail the prerender command');
        assert.match(build.stderr, new RegExp(`${endpointCase.path.replaceAll('/', '\\/')}.*${endpointCase.received}.*array`, 'i'));
        assert.equal(existsSync(join(root, 'dist', 'products', 'fixture-product', 'index.html')), false);
        assert.equal(existsSync(join(root, 'dist', 'categories', 'category-fixture', 'index.html')), false);
        assert.equal(existsSync(join(root, 'dist', 'stories', 'valid-story', 'index.html')), false);
        assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
        assert.equal(requests.some((request) => request.startsWith('/api/stories/')), false, 'no story details fetched for invalid list response');
      } finally {
        rmSync(root, { recursive: true, force: true });
      }
    }, fixture);
  });
}

for (const keyCase of [
  { endpoint: 'categories', path: '/api/catalog/categories', key: 'id', label: 'missing id', rows: [{}], row: 1, reason: 'is missing' },
  { endpoint: 'categories', path: '/api/catalog/categories', key: 'id', label: 'null id', rows: [{ id: null }], row: 1, reason: 'is null' },
  { endpoint: 'categories', path: '/api/catalog/categories', key: 'id', label: 'non-string id', rows: [{ id: 17 }], row: 1, reason: 'must be a string; received number' },
  { endpoint: 'categories', path: '/api/catalog/categories', key: 'id', label: 'empty id', rows: [{ id: '' }], row: 1, reason: 'must not be empty' },
  { endpoint: 'categories', path: '/api/catalog/categories', key: 'id', label: 'whitespace id', rows: [{ id: '  ' }], row: 1, reason: 'must not be blank' },
  { endpoint: 'categories', path: '/api/catalog/categories', key: 'id', label: 'duplicate id', rows: [{ id: 'same' }, { id: 'same' }], row: 2, reason: 'duplicates row 1' },
  { endpoint: 'stories', path: '/api/stories', key: 'slug', label: 'missing slug', rows: [{ slug: 'valid-story' }, {}], row: 2, reason: 'is missing' },
  { endpoint: 'stories', path: '/api/stories', key: 'slug', label: 'null slug', rows: [{ slug: 'valid-story' }, { slug: null }], row: 2, reason: 'is null' },
  { endpoint: 'stories', path: '/api/stories', key: 'slug', label: 'non-string slug', rows: [{ slug: 'valid-story' }, { slug: 17 }], row: 2, reason: 'must be a string; received number' },
  { endpoint: 'stories', path: '/api/stories', key: 'slug', label: 'empty slug', rows: [{ slug: 'valid-story' }, { slug: '' }], row: 2, reason: 'must not be empty' },
  { endpoint: 'stories', path: '/api/stories', key: 'slug', label: 'whitespace slug', rows: [{ slug: 'valid-story' }, { slug: '  ' }], row: 2, reason: 'must not be blank' },
  { endpoint: 'stories', path: '/api/stories', key: 'slug', label: 'duplicate slug', rows: [{ slug: 'valid-story' }, { slug: 'same' }, { slug: 'same' }], row: 3, reason: 'duplicates row 2' }
]) {
  test(`catalog prerender rejects ${keyCase.label} before writing routes or fetching story details`, async () => {
    const fixture = keyCase.endpoint === 'categories'
      ? { categories: keyCase.rows, stories: [{ slug: 'valid-story', title: 'Valid story' }] }
      : { categories: [], stories: keyCase.rows };
    const expectedMessage = `${keyCase.path} row ${keyCase.row} ${keyCase.key} ${keyCase.reason}`;

    await withFixtureApi(async (api, requests) => {
      const { root, guard } = createBuildRoot();
      try {
        const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
        const storyDetailRequests = requests.filter((request) => request.startsWith('/api/stories/'));
        assert.notEqual(build.code, 0, `invalid route keys must fail prerender; exit=${build.code}, story-detail requests=${storyDetailRequests.join(', ') || 'none'}`);
        assert.ok(build.stderr.includes(expectedMessage), `expected diagnostic containing ${expectedMessage}, got: ${build.stderr}`);
        assert.equal(existsSync(join(root, 'dist', 'products', 'fixture-product', 'index.html')), false);
        assert.equal(existsSync(join(root, 'dist', 'categories', 'undefined', 'index.html')), false);
        assert.equal(existsSync(join(root, 'dist', 'categories', 'same', 'index.html')), false);
        assert.equal(existsSync(join(root, 'dist', 'stories', 'undefined', 'index.html')), false);
        assert.equal(existsSync(join(root, 'dist', 'stories', 'same', 'index.html')), false);
        assert.equal(existsSync(join(root, 'dist', 'stories', 'valid-story', 'index.html')), false);
        assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
        assert.equal(requests.filter((request) => request.startsWith('/api/stories/')).length, 0, 'no story details may be requested before all keys are validated');
      } finally {
        rmSync(root, { recursive: true, force: true });
      }
    }, fixture);
  });
}

test('catalog and story route keys may match across their separate lists', async () => {
  const sharedKey = 'shared-route-key';
  await withFixtureApi(async (api) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.equal(build.code, 0, build.stderr || build.stdout);
      assert.equal(existsSync(join(root, 'dist', 'categories', sharedKey, 'index.html')), true);
      assert.equal(existsSync(join(root, 'dist', 'stories', sharedKey, 'index.html')), true);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, {
    categories: [{ id: sharedKey, slug: sharedKey, name: 'Shared key category' }],
    stories: [{ slug: sharedKey, title: 'Shared key story' }],
    details: { [sharedKey]: { slug: sharedKey, slides: [] } }
  });
});

test('fixture listener closes blocked port 6667 and runs the body once on an allowed port', async () => {
  const selectedPorts = [6667, 41000];
  const events = [];
  let currentPort = null;
  const errorHandlers = new Map();
  const fakeServer = {
    once(event, handler) {
      errorHandlers.set(event, handler);
      return this;
    },
    off(event, handler) {
      if (errorHandlers.get(event) === handler) errorHandlers.delete(event);
      return this;
    },
    listen(port, host, callback) {
      assert.equal(port, 0, 'fixture port must be selected dynamically');
      assert.equal(host, '127.0.0.1', 'fixture server must bind only to loopback');
      currentPort = selectedPorts.shift();
      events.push(`listen:${currentPort}`);
      queueMicrotask(callback);
      return this;
    },
    address() {
      return { port: currentPort };
    },
    close(callback) {
      events.push(`close:${currentPort}`);
      currentPort = null;
      queueMicrotask(() => callback(null));
      return this;
    }
  };
  let bodyRuns = 0;

  await withFetchAllowedListener(fakeServer, async (port) => {
    bodyRuns++;
    events.push(`body:${port}`);
    assert.equal(port, 41000);
  });

  assert.equal(bodyRuns, 1);
  assert.deepEqual(events, [
    'listen:6667',
    'close:6667',
    'listen:41000',
    'body:41000',
    'close:41000'
  ]);
});

for (const detailCase of [
  {
    label: 'mismatched slug',
    detail: { slug: 'B', slides: [{ kind: 'Text', caption: 'MISMATCHED_DETAIL_MARKER' }] },
    diagnostic: /\/api\/stories\/A expected slug "A"; received slug "B"/i
  },
  {
    label: 'missing slug',
    detail: { slides: [{ kind: 'Text', caption: 'MISSING_SLUG_DETAIL_MARKER' }] },
    diagnostic: /\/api\/stories\/A expected slug "A"; received slug is missing/i
  },
  {
    label: 'non-string slug',
    detail: { slug: 17, slides: [{ kind: 'Text', caption: 'WRONG_TYPE_DETAIL_MARKER' }] },
    diagnostic: /\/api\/stories\/A expected slug "A"; received slug type number/i
  },
  {
    label: 'null slug',
    detail: { slug: null, slides: [{ kind: 'Text', caption: 'NULL_SLUG_DETAIL_MARKER' }] },
    diagnostic: /\/api\/stories\/A expected slug "A"; received slug type null/i
  }
]) {
  test(`catalog prerender rejects a story detail with ${detailCase.label} before writing dynamic output`, async () => {
    const fixture = {
      categories: [],
      stories: [{ slug: 'A', title: 'Story A', summary: 'List summary A', productIds: [] }],
      details: { A: detailCase.detail },
      strictStoryDetails: true
    };

    await withFixtureApi(async (api, requests) => {
      const { root, guard } = createBuildRoot();
      try {
        const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
        assert.notEqual(build.code, 0, 'invalid story detail identity must fail catalog prerender');
        assert.match(build.stderr, detailCase.diagnostic);
        assert.deepEqual(requests.filter((request) => request.startsWith('/api/stories/')), ['/api/stories/A']);
        assert.equal(existsSync(join(root, 'dist', 'stories', 'A', 'index.html')), false);
        assert.equal(existsSync(join(root, 'dist', 'stories', 'B', 'index.html')), false);
        assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
      } finally {
        rmSync(root, { recursive: true, force: true });
      }
    }, fixture);
  });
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
      const sitemap = readFileSync(join(root, 'dist', 'sitemap.xml'), 'utf8');
      assert.doesNotMatch(sitemap, /fixture-product|\/stories\/A/);
      assert.equal(existsSync(join(root, 'dist', 'stories', 'A', 'index.html')), false);
      assert.doesNotMatch(readFileSync(join(root, 'dist', 'index.html'), 'utf8'), /OPTIONAL_MISMATCH_MARKER/);

      const releaseVerify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), {
        ...testEnv(api, 'false'),
        PRERENDER_REQUIRE_CATALOG: 'true'
      });
      assert.notEqual(releaseVerify.code, 0, 'release verification must reject static-only output');
      assert.match(releaseVerify.stderr, /requires at least one prerendered product, category, or story route/);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, {
    categories: [],
    stories: [{ slug: 'A', title: 'Optional story A', summary: 'Fallback summary', productIds: [] }],
    details: { A: { slug: 'B', slides: [{ kind: 'Text', caption: 'OPTIONAL_MISMATCH_MARKER' }] } },
    strictStoryDetails: true
  });
});

function storyDetailCapFixture(mismatchStory50 = false) {
  const stories = Array.from({ length: 51 }, (_, index) => {
    const number = String(index + 1).padStart(2, '0');
    return { slug: `story-${number}`, title: `Story ${number} Title`, summary: `Summary ${number}`, productIds: [] };
  });
  const details = Object.fromEntries(stories.slice(0, 50).map((story) => [story.slug, {
    slug: story.slug,
    slides: story.slug === 'story-50' ? [{ kind: 'Text', caption: 'DETAIL_CAP_MARKER_STORY_50' }] : []
  }]));
  if (mismatchStory50) details['story-50'] = { ...details['story-50'], slug: 'story-51' };

  return { products: [], totalCount: 0, categories: [], stories, details, strictStoryDetails: true };
}

test('catalog prerender validates only the first 50 story details and renders story 51 from its list row', async () => {
  const fixture = storyDetailCapFixture();
  const expectedDetailRequests = fixture.stories.slice(0, 50).map((story) => `/api/stories/${story.slug}`).sort();
  const expectedStoryPaths = fixture.stories.map((story) => `/stories/${story.slug}`).sort();
  const expectedRequests = [
    '/api/catalog/products?page=1&pageSize=100',
    '/api/catalog/categories',
    '/api/stories',
    ...expectedDetailRequests
  ].sort();

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.equal(build.code, 0, build.stderr || build.stdout);
      const detailRequests = requests.filter((request) => request.startsWith('/api/stories/'));
      assert.deepEqual(detailRequests.slice().sort(), expectedDetailRequests);
      assert.equal(detailRequests.includes('/api/stories/story-51'), false, 'story 51 must not receive a detail request');
      assert.deepEqual(requests.slice().sort(), expectedRequests, 'unexpected fixture requests must fail this test');

      const story50 = readFileSync(join(root, 'dist', 'stories', 'story-50', 'index.html'), 'utf8');
      const story51 = readFileSync(join(root, 'dist', 'stories', 'story-51', 'index.html'), 'utf8');
      const manifest = JSON.parse(readFileSync(join(root, 'dist', 'public-routes.json'), 'utf8'));
      const recipe50 = [...story50.matchAll(/<script type="application\/ld\+json"[^>]*>([\s\S]*?)<\/script>/g)]
        .map(([, json]) => JSON.parse(json))
        .find((graph) => graph['@type'] === 'Recipe');
      const sitemap = readFileSync(join(root, 'dist', 'sitemap.xml'), 'utf8');
      const sitemapStoryPaths = [...sitemap.matchAll(/<loc>([^<]+)<\/loc>/g)]
        .map(([, url]) => new URL(url).pathname)
        .filter((path) => path.startsWith('/stories/'))
        .sort();

      assert.deepEqual(manifest.storyPaths.slice().sort(), expectedStoryPaths, 'manifest must exactly match all input story paths');
      assert.deepEqual(sitemapStoryPaths, expectedStoryPaths, 'sitemap story paths must exactly match all input story paths');
      assert.deepEqual(recipe50.recipeInstructions.map((step) => step.text), ['DETAIL_CAP_MARKER_STORY_50']);
      assert.doesNotMatch(story51, /DETAIL_CAP_MARKER_STORY_50/);
      assert.match(story51, /<h1>Story 51 Title<\/h1>/);

      const verify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), {
        ...testEnv(api, 'true'),
        PRERENDER_REQUIRE_CATALOG: 'true'
      });
      assert.equal(verify.code, 0, verify.stderr || verify.stdout);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, fixture);
});

test('catalog prerender refreshes story manifest and sitemap on successive builds in one dist', async () => {
  const story = (slug) => ({ slug, title: `Story ${slug}`, summary: `Summary ${slug}`, productIds: [] });
  const detail = (slug) => ({ slug, slides: [] });
  const fixture = {
    products: [],
    totalCount: 0,
    categories: [],
    stories: [story('A'), story('B')],
    details: { A: detail('A'), B: detail('B') },
    strictStoryDetails: true
  };

  await withFixtureApi(async (api) => {
    const { root, guard } = createBuildRoot();
    try {
      const env = testEnv(api, 'true');
      const buildFirst = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), env);
      assert.equal(buildFirst.code, 0, buildFirst.stderr || buildFirst.stdout);

      const assertStoryOutputs = (inputStories, stage) => {
        const expectedPaths = inputStories.map((story) => `/stories/${story.slug}`).sort();
        const manifest = JSON.parse(readFileSync(join(root, 'dist', 'public-routes.json'), 'utf8'));
        const sitemap = readFileSync(join(root, 'dist', 'sitemap.xml'), 'utf8');
        const sitemapPaths = [...sitemap.matchAll(/<loc>([^<]+)<\/loc>/g)]
          .map(([, url]) => new URL(url).pathname)
          .filter((path) => path.startsWith('/stories/'))
          .sort();
        assert.deepEqual(manifest.storyPaths.slice().sort(), expectedPaths, `${stage}: manifest story paths must match its input`);
        assert.deepEqual(sitemapPaths, expectedPaths, `${stage}: sitemap story paths must match its input exactly once`);
      };

      assertStoryOutputs(fixture.stories, 'first build');
      const verifyFirst = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), {
        ...env,
        PRERENDER_REQUIRE_CATALOG: 'true'
      });
      assert.equal(verifyFirst.code, 0, verifyFirst.stderr || verifyFirst.stdout);

      fixture.stories = [story('B'), story('C')];
      fixture.details = { B: detail('B'), C: detail('C') };
      const buildSecond = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), env);
      assert.equal(buildSecond.code, 0, buildSecond.stderr || buildSecond.stdout);

      assertStoryOutputs(fixture.stories, 'second build');
      const verifySecond = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), {
        ...env,
        PRERENDER_REQUIRE_CATALOG: 'true'
      });
      assert.equal(verifySecond.code, 0, verifySecond.stderr || verifySecond.stdout);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, fixture);
});

test('catalog prerender rejects a story-50 detail slug mismatch before writing story HTML or sitemap', async () => {
  const fixture = storyDetailCapFixture(true);
  const expectedDetailRequests = fixture.stories.slice(0, 50).map((story) => `/api/stories/${story.slug}`).sort();
  const expectedRequests = [
    '/api/catalog/products?page=1&pageSize=100',
    '/api/catalog/categories',
    '/api/stories',
    ...expectedDetailRequests
  ].sort();

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.notEqual(build.code, 0, 'a detail slug mismatch must fail the required catalog prerender');
      assert.match(build.stderr, /\/api\/stories\/story-50 expected slug "story-50"; received slug "story-51"/);

      const detailRequests = requests.filter((request) => request.startsWith('/api/stories/'));
      assert.deepEqual(detailRequests.slice().sort(), expectedDetailRequests);
      assert.deepEqual(requests.slice().sort(), expectedRequests, 'unexpected fixture requests or retries must fail this test');
      for (const story of fixture.stories) {
        assert.equal(existsSync(join(root, 'dist', 'stories', story.slug, 'index.html')), false, `${story.slug} must not be written`);
      }
      assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, fixture);
});

test('catalog prerender rejects a catalogue larger than its page capacity', async () => {
  const productsByPage = Object.fromEntries(Array.from({ length: 20 }, (_, pageIndex) => {
    const page = pageIndex + 1;
    return [page, Array.from({ length: 100 }, (_, itemIndex) => ({
      id: `overflow-${page}-${itemIndex + 1}`,
      name: `محصول ${page}-${itemIndex + 1}`,
      categoryId: 'fixture-category',
      price: 1000,
      currency: 'IRR',
      unit: 'بسته',
      available: true
    }))];
  }));

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.notEqual(build.code, 0, 'a partial catalogue must not be reported as a successful prerender');
      assert.match(build.stderr, /page 1.*expected 2001 products.*capacity is 2000/i);
      assert.equal(requests.filter((request) => request.startsWith('/api/catalog/products?')).length, 1);
      assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false, 'failure must happen before sitemap output');
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, { totalCount: 2001, productsByPage });
});

test('catalog prerender rejects a short page before totalCount', async () => {
  const products = Array.from({ length: 99 }, (_, index) => ({
    id: `short-${index + 1}`,
    name: `محصول ${index + 1}`,
    categoryId: 'fixture-category',
    price: 1000,
    currency: 'IRR',
    unit: 'بسته',
    available: true
  }));

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.notEqual(build.code, 0, 'a short page before totalCount must fail the prerender');
      assert.match(build.stderr, /page 1.*expected 101 products, received 99/i);
      assert.equal(requests.filter((request) => request.startsWith('/api/catalog/products?')).length, 1);
      assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false, 'failure must happen before sitemap output');
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, { totalCount: 101, products });
});

test('catalog prerender rejects 101 rows on page 1 before output or requesting page 2', async () => {
  const product = (id) => ({
    id: `overfull-first-${id}`,
    name: `Ù…Ø­ØµÙˆÙ„ ${id}`,
    categoryId: 'fixture-category',
    price: 1000,
    currency: 'IRR',
    unit: 'Ø¨Ø³ØªÙ‡',
    available: true
  });
  const firstPage = Array.from({ length: 101 }, (_, index) => product(index + 1));

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.notEqual(build.code, 0, 'page 1 must not exceed its requested page size');
      assert.match(build.stderr, /page 1.*requested 100.*received 101/i);
      assert.equal(existsSync(join(root, 'dist', 'products', 'overfull-first-1', 'index.html')), false);
      assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
      const productRequests = requests.filter((request) => request.startsWith('/api/catalog/products?'));
      assert.deepEqual(productRequests.map((request) => Number(new URL(request, 'http://fixture').searchParams.get('page'))), [1]);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, { totalCount: 101, productsByPage: { 1: firstPage } });
});

test('catalog prerender rejects 101 rows on page 2 before output or requesting page 3', async () => {
  const product = (id) => ({
    id: `overfull-second-${id}`,
    name: `Ù…Ø­ØµÙˆÙ„ ${id}`,
    categoryId: 'fixture-category',
    price: 1000,
    currency: 'IRR',
    unit: 'Ø¨Ø³ØªÙ‡',
    available: true
  });
  const firstPage = Array.from({ length: 100 }, (_, index) => product(index + 1));
  const secondPage = Array.from({ length: 101 }, (_, index) => product(index + 101));

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.notEqual(build.code, 0, 'page 2 must not exceed its requested page size');
      assert.match(build.stderr, /page 2.*requested 100.*received 101/i);
      assert.equal(existsSync(join(root, 'dist', 'products', 'overfull-second-1', 'index.html')), false);
      assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
      const productRequests = requests.filter((request) => request.startsWith('/api/catalog/products?'));
      assert.deepEqual(productRequests.map((request) => Number(new URL(request, 'http://fixture').searchParams.get('page'))), [1, 2]);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, { totalCount: 201, productsByPage: { 1: firstPage, 2: secondPage } });
});

test('catalog prerender includes product 101 and accepts an empty catalogue', async () => {
  const product = (id) => ({
    id: `catalog-${id}`,
    name: `محصول ${id}`,
    categoryId: 'fixture-category',
    price: 1000,
    currency: 'IRR',
    unit: 'بسته',
    available: true
  });
  const firstPage = Array.from({ length: 100 }, (_, index) => product(index + 1));

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.equal(build.code, 0, build.stderr || build.stdout);
      const productRequests = requests.filter((request) => request.startsWith('/api/catalog/products?'));
      assert.deepEqual(productRequests.map((request) => Number(new URL(request, 'http://fixture').searchParams.get('page'))), [1, 2]);
      assert.equal(existsSync(join(root, 'dist', 'products', 'catalog-101', 'index.html')), true);
      assert.match(readFileSync(join(root, 'dist', 'sitemap.xml'), 'utf8'), /https:\/\/storefront\.test\/products\/catalog-101/);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, { totalCount: 101, productsByPage: { 1: firstPage, 2: [product(101)] } });

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.equal(build.code, 0, build.stderr || build.stdout);
      assert.equal(requests.filter((request) => request.startsWith('/api/catalog/products?')).length, 1);
      assert.doesNotMatch(readFileSync(join(root, 'dist', 'sitemap.xml'), 'utf8'), /\/products\//);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, { totalCount: 0, products: [] });
});

test('catalog prerender rejects a missing first-page totalCount before output', async () => {
  const product = (id) => ({
    id: `missing-total-${id}`,
    name: `محصول ${id}`,
    categoryId: 'fixture-category',
    price: 1000,
    currency: 'IRR',
    unit: 'بسته',
    available: true
  });
  const firstPage = Array.from({ length: 100 }, (_, index) => product(index + 1));

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.notEqual(build.code, 0, 'missing totalCount must not be inferred from the rows in the page');
      assert.match(build.stderr, /page 1.*invalid totalCount/i);
      assert.equal(requests.filter((request) => request.startsWith('/api/catalog/products?')).length, 1);
      assert.equal(existsSync(join(root, 'dist', 'products', 'missing-total-1', 'index.html')), false);
      assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, {
    totalCountByPage: { 1: 101, 2: 101 },
    omitTotalCountPages: [1],
    productsByPage: { 1: firstPage, 2: [product(101)] }
  });
});

test('catalog prerender rejects a changed totalCount before output or another request', async () => {
  const product = (id) => ({
    id: `changed-total-${id}`,
    name: `محصول ${id}`,
    categoryId: 'fixture-category',
    price: 1000,
    currency: 'IRR',
    unit: 'بسته',
    available: true
  });
  const firstPage = Array.from({ length: 100 }, (_, index) => product(index + 1));

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.notEqual(build.code, 0, 'changing totalCount must not permit a partial catalogue');
      assert.match(build.stderr, /page 2.*changed totalCount from 101 to 100/i);
      assert.equal(requests.filter((request) => request.startsWith('/api/catalog/products?')).length, 2);
      assert.equal(existsSync(join(root, 'dist', 'products', 'changed-total-1', 'index.html')), false);
      assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, {
    totalCountByPage: { 1: 101, 2: 100 },
    productsByPage: { 1: firstPage, 2: [] }
  });
});

test('catalog prerender rejects invalid totalCounts and rows beyond the declared total', async () => {
  const invalidTotals = [
    ['negative', -1],
    ['fractional', 1.5],
    ['unsafe', Number.MAX_SAFE_INTEGER + 1],
    ['string', '1'],
    ['null', null]
  ];
  for (const [name, totalCount] of invalidTotals) {
    const product = {
      id: `invalid-total-${name}`,
      name: `محصول ${name}`,
      categoryId: 'fixture-category',
      price: 1000,
      currency: 'IRR',
      unit: 'بسته',
      available: true
    };

    await withFixtureApi(async (api, requests) => {
      const { root, guard } = createBuildRoot();
      try {
        const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
        assert.notEqual(build.code, 0, `${name} totalCount must fail the prerender`);
        assert.match(build.stderr, /page 1.*invalid totalCount/i);
        assert.equal(requests.filter((request) => request.startsWith('/api/catalog/products?')).length, 1);
        assert.equal(existsSync(join(root, 'dist', 'products', product.id, 'index.html')), false);
        assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
      } finally {
        rmSync(root, { recursive: true, force: true });
      }
    }, { totalCountByPage: { 1: totalCount }, productsByPage: { 1: [product] } });
  }

  const products = [
    { id: 'excess-1', name: 'محصول اول', categoryId: 'fixture-category', price: 1000, currency: 'IRR', unit: 'بسته', available: true },
    { id: 'excess-2', name: 'محصول دوم', categoryId: 'fixture-category', price: 1000, currency: 'IRR', unit: 'بسته', available: true }
  ];
  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.notEqual(build.code, 0, 'received rows beyond totalCount must fail the prerender');
      assert.match(build.stderr, /page 1.*expected 1, received 2/i);
      assert.equal(requests.filter((request) => request.startsWith('/api/catalog/products?')).length, 1);
      assert.equal(existsSync(join(root, 'dist', 'products', 'excess-1', 'index.html')), false);
      assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, { totalCount: 1, products });
});

test('catalog prerender rejects missing, non-string, empty, or whitespace product ids before output', async () => {
  const invalidProducts = [
    ['missing', { name: 'شناسه مفقود' }],
    ['non-string', { id: 42, name: 'شناسه غیررشته‌ای' }],
    ['empty', { id: '', name: 'شناسه خالی' }],
    ['whitespace', { id: '   ', name: 'شناسه فاصله‌ای' }]
  ];

  for (const [name, product] of invalidProducts) {
    await withFixtureApi(async (api, requests) => {
      const { root, guard } = createBuildRoot();
      try {
        const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
        assert.notEqual(build.code, 0, `${name} product id must fail prerender`);
        assert.match(build.stderr, /page 1 row 1.*id/i);
        assert.equal(requests.filter((request) => request.startsWith('/api/catalog/products?')).length, 1);
        assert.equal(existsSync(join(root, 'dist', 'products')), false);
        assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
      } finally {
        rmSync(root, { recursive: true, force: true });
      }
    }, { totalCount: 1, products: [product] });
  }
});

test('catalog prerender rejects a product missing its required name and preserves existing dist files', async () => {
  await withFixtureApi(async (api) => {
    const { root, guard } = createBuildRoot();
    const existingPagePath = join(root, 'dist', 'products', 'existing', 'index.html');
    const existingSitemapPath = join(root, 'dist', 'sitemap.xml');
    try {
      mkdirSync(join(root, 'dist', 'products', 'existing'), { recursive: true });
      writeFileSync(existingPagePath, 'previous product page', 'utf8');
      writeFileSync(existingSitemapPath, 'previous sitemap', 'utf8');

      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));

      assert.notEqual(build.code, 0, 'a product without a display name must fail before output');
      assert.match(build.stderr, /Product catalogue page 1 row 1.*name/i);
      assert.equal(readFileSync(existingPagePath, 'utf8'), 'previous product page');
      assert.equal(readFileSync(existingSitemapPath, 'utf8'), 'previous sitemap');
      assert.equal(existsSync(join(root, 'dist', 'products', 'fixture-product', 'index.html')), false);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, { totalCount: 1, products: [{ id: 'fixture-product' }] });
});

test('catalog prerender rejects categories or stories missing their required display text before output', async () => {
  const scenarios = [
    {
      name: 'category name',
      fixture: { totalCount: 0, products: [], categories: [{ id: 'fixture-category', slug: 'fixture-category' }], stories: [] },
      diagnostic: /\/api\/catalog\/categories row 1 name is missing/i
    },
    {
      name: 'story title',
      fixture: { totalCount: 0, products: [], categories: [], stories: [{ slug: 'fixture-story' }] },
      diagnostic: /\/api\/stories row 1 title is missing/i
    }
  ];

  for (const scenario of scenarios) {
    await withFixtureApi(async (api) => {
      const { root, guard } = createBuildRoot();
      const existingSitemapPath = join(root, 'dist', 'sitemap.xml');
      try {
        writeFileSync(existingSitemapPath, 'previous sitemap', 'utf8');
        const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));

        assert.notEqual(build.code, 0, `${scenario.name} must fail prerender`);
        assert.match(build.stderr, scenario.diagnostic);
        assert.equal(readFileSync(existingSitemapPath, 'utf8'), 'previous sitemap');
        assert.equal(existsSync(join(root, 'dist', 'categories', 'fixture-category', 'index.html')), false);
        assert.equal(existsSync(join(root, 'dist', 'stories', 'fixture-story', 'index.html')), false);
      } finally {
        rmSync(root, { recursive: true, force: true });
      }
    }, scenario.fixture);
  }
});

test('catalog prerender rejects duplicate ids within one page before output', async () => {
  const products = [
    { id: 'duplicate-in-page', name: 'محصول اول', categoryId: 'fixture-category', price: 1000, currency: 'IRR', unit: 'بسته', available: true },
    { id: 'duplicate-in-page', name: 'محصول دوم', categoryId: 'fixture-category', price: 1000, currency: 'IRR', unit: 'بسته', available: true }
  ];

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.notEqual(build.code, 0, 'a repeated id within one page must fail prerender');
      assert.match(build.stderr, /page 1 row 2.*duplicate id/i);
      assert.equal(requests.filter((request) => request.startsWith('/api/catalog/products?')).length, 1);
      assert.equal(existsSync(join(root, 'dist', 'products')), false);
      assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, { totalCount: 2, products });
});

test('catalog prerender rejects an id repeated across pages before output', async () => {
  const product = (id) => ({
    id,
    name: `محصول ${id}`,
    categoryId: 'fixture-category',
    price: 1000,
    currency: 'IRR',
    unit: 'بسته',
    available: true
  });
  const firstPage = Array.from({ length: 100 }, (_, index) => product(`catalog-${index + 1}`));
  const repeatedId = firstPage[99].id;

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.notEqual(build.code, 0, 'an id repeated across pages must fail prerender');
      assert.match(build.stderr, /page 2 row 1.*duplicate id/i);
      assert.equal(requests.filter((request) => request.startsWith('/api/catalog/products?')).length, 2);
      assert.equal(existsSync(join(root, 'dist', 'products')), false);
      assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, {
    totalCountByPage: { 1: 101, 2: 101 },
    productsByPage: { 1: firstPage, 2: [product(repeatedId)] }
  });
});

test('catalog prerender rejects missing items instead of treating it as empty', async () => {
  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.notEqual(build.code, 0, 'missing items must not be accepted as an empty catalogue');
      assert.match(build.stderr, /page 1.*items.*array/i);
      assert.equal(requests.filter((request) => request.startsWith('/api/catalog/products?')).length, 1);
      assert.equal(existsSync(join(root, 'dist', 'products')), false);
      assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, { totalCount: 0, products: [], omitItemsPages: [1] });
});

test('catalog prerender rejects null items instead of treating it as empty', async () => {
  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.notEqual(build.code, 0, 'null items must not be accepted as an empty catalogue');
      assert.match(build.stderr, /page 1.*items.*array/i);
      assert.equal(requests.filter((request) => request.startsWith('/api/catalog/products?')).length, 1);
      assert.equal(existsSync(join(root, 'dist', 'products')), false);
      assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, { totalCount: 0, itemsByPage: { 1: null } });
});

test('catalog prerender rejects non-array items on later pages before output', async () => {
  const product = (id) => ({
    id: `items-${id}`,
    name: `محصول ${id}`,
    categoryId: 'fixture-category',
    price: 1000,
    currency: 'IRR',
    unit: 'بسته',
    available: true
  });
  const firstPage = Array.from({ length: 100 }, (_, index) => product(index + 1));

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.notEqual(build.code, 0, 'a non-array items field on page 2 must fail prerender');
      assert.match(build.stderr, /page 2.*items.*array/i);
      assert.equal(requests.filter((request) => request.startsWith('/api/catalog/products?')).length, 2);
      assert.equal(existsSync(join(root, 'dist', 'products')), false);
      assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, {
    totalCountByPage: { 1: 101, 2: 101 },
    productsByPage: { 1: firstPage, 2: [product(101)] },
    itemsByPage: { 2: null }
  });
});

test('catalog prerender rejects string and object items on the first page', async () => {
  const invalidItems = [
    ['string', 'not-an-array'],
    ['object', { length: 0 }]
  ];
  for (const [name, items] of invalidItems) {
    await withFixtureApi(async (api, requests) => {
      const { root, guard } = createBuildRoot();
      try {
        const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
        assert.notEqual(build.code, 0, `${name} items must fail prerender`);
        assert.match(build.stderr, /page 1.*items.*array/i);
        assert.equal(requests.filter((request) => request.startsWith('/api/catalog/products?')).length, 1);
        assert.equal(existsSync(join(root, 'dist', 'products')), false);
        assert.equal(existsSync(join(root, 'dist', 'sitemap.xml')), false);
      } finally {
        rmSync(root, { recursive: true, force: true });
      }
    }, { totalCount: 0, itemsByPage: { 1: items } });
  }
});

test('story prerender publishes the same documented steps in readable HTML and Recipe JSON-LD', async () => {
  const storyFixture = {
    stories: [
      { slug: 'documented', title: 'آش آزمایشی', summary: 'خلاصهٔ داستان', productIds: [] },
      { slug: 'empty', title: 'خوراک بی‌مرحله', summary: 'خلاصهٔ بی‌مرحله', productIds: [] },
      { slug: 'unavailable', title: 'داستان در دسترس نیست', summary: 'خلاصهٔ پایدار', productIds: [] }
    ],
    details: {
      documented: {
        slug: 'documented',
        slides: [
          { kind: 'Image', mediaUrl: '/one.jpg', caption: 'حبوبات را بشویید.' },
          { kind: 'Video', mediaUrl: '/two.mp4', caption: '   ' },
          { kind: 'Image', mediaUrl: '/three.jpg', caption: 'آب را بجوشانید.' }
        ]
      },
      empty: { slug: 'empty', slides: [{ kind: 'Image', mediaUrl: '/empty.jpg', caption: '  ' }] }
    },
    failedSlug: 'unavailable'
  };

  await withFixtureApi(async (api) => {
    const { root, guard } = createBuildRoot();
    try {
      const env = testEnv(api, 'true');
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), env);
      assert.equal(build.code, 0, build.stderr || build.stdout);

      const storyHtml = readFileSync(join(root, 'dist', 'stories', 'documented', 'index.html'), 'utf8');
      const body = storyHtml.match(/<main[\s\S]*?<\/main>/)?.[0] ?? '';
      const visibleSteps = [...body.matchAll(/<li>([\s\S]*?)<\/li>/g)].map(([, step]) => step.replace(/<[^>]+>/g, '').trim());
      const recipe = [...storyHtml.matchAll(/<script type="application\/ld\+json"[^>]*>([\s\S]*?)<\/script>/g)]
        .map(([, json]) => JSON.parse(json))
        .find((graph) => graph['@type'] === 'Recipe');
      const schemaSteps = recipe.recipeInstructions.map((step) => step.text);
      assert.deepEqual(visibleSteps, ['حبوبات را بشویید.', 'آب را بجوشانید.']);
      assert.deepEqual(visibleSteps, schemaSteps);
      assert.deepEqual(recipe.recipeInstructions.map((step) => step.position), [1, 2]);

      for (const slug of ['empty', 'unavailable']) {
        const html = readFileSync(join(root, 'dist', 'stories', slug, 'index.html'), 'utf8');
        const routeRecipe = [...html.matchAll(/<script type="application\/ld\+json"[^>]*>([\s\S]*?)<\/script>/g)]
          .map(([, json]) => JSON.parse(json))
          .find((graph) => graph['@type'] === 'Recipe');
        const routeBody = html.match(/<main[\s\S]*?<\/main>/)?.[0] ?? '';
        assert.equal(Object.hasOwn(routeRecipe, 'recipeInstructions'), false, `${slug} must not publish fabricated steps`);
        assert.doesNotMatch(routeBody, /<ol\b|<li\b/, `${slug} must not render fabricated steps`);
        assert.match(routeBody, new RegExp(slug === 'empty' ? 'خوراک بی‌مرحله' : 'داستان در دسترس نیست'));
        assert.match(routeBody, new RegExp(slug === 'empty' ? 'خلاصهٔ بی‌مرحله' : 'خلاصهٔ پایدار'));
      }
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, storyFixture);
});

test('story prerender keeps neighboring details attached when a middle detail fetch fails', async () => {
  const markerBySlug = {
    A: 'DETAIL_MARKER_ONLY_A',
    B: 'DETAIL_MARKER_ONLY_B',
    C: 'DETAIL_MARKER_ONLY_C'
  };
  const stories = ['A', 'B', 'C'].map((slug) => ({
    slug,
    title: `Story ${slug} from list`,
    summary: `Summary ${slug} from list`,
    productIds: []
  }));
  const storyFixture = {
    products: [],
    totalCount: 0,
    categories: [],
    stories,
    details: Object.fromEntries(stories.map((story) => [story.slug, {
      slug: story.slug,
      slides: [{ kind: 'Text', caption: markerBySlug[story.slug] }]
    }])),
    strictStoryDetails: true
  };
  const expectedFetches = [
    '/api/catalog/products?page=1&pageSize=100',
    '/api/catalog/categories',
    '/api/stories',
    '/api/stories/A',
    '/api/stories/B',
    '/api/stories/C'
  ];

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const trace = join(root, 'fetch-trace.log');
      writeFileSync(trace, '', 'utf8');
      const env = {
        ...testEnv(api, 'true'),
        PRERENDER_FETCH_TRACE: trace,
        PRERENDER_FETCH_REJECT_PATH: '/api/stories/B'
      };
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), env);
      assert.equal(build.code, 0, build.stderr || build.stdout);

      const fetchPaths = readFileSync(trace, 'utf8').trim().split(/\r?\n/).filter(Boolean);
      assert.deepEqual(fetchPaths.slice().sort(), expectedFetches.slice().sort(), 'every fetch path and count must match the mock, regardless of order');
      assert.deepEqual(requests.slice().sort(), expectedFetches.filter((path) => path !== '/api/stories/B').sort(), 'the rejected B fetch must not reach the fixture server');
      for (const slug of ['A', 'B', 'C']) assert.equal(fetchPaths.filter((path) => path === `/api/stories/${slug}`).length, 1);

      const htmlBySlug = Object.fromEntries(stories.map(({ slug }) => [
        slug,
        readFileSync(join(root, 'dist', 'stories', slug, 'index.html'), 'utf8')
      ]));
      const sitemap = readFileSync(join(root, 'dist', 'sitemap.xml'), 'utf8');
      const sitemapStoryUrls = [...sitemap.matchAll(/<loc>([^<]+)<\/loc>/g)]
        .map(([, url]) => url)
        .filter((url) => url.startsWith('https://storefront.test/stories/'));
      const recipeTextsBySlug = Object.fromEntries(['A', 'C'].map((slug) => {
        const recipe = [...htmlBySlug[slug].matchAll(/<script type="application\/ld\+json"[^>]*>([\s\S]*?)<\/script>/g)]
          .map(([, json]) => JSON.parse(json))
          .find((graph) => graph['@type'] === 'Recipe');
        return [slug, recipe?.recipeInstructions?.map((step) => step.text) ?? []];
      }));

      assert.deepEqual(sitemapStoryUrls.sort(), ['A', 'B', 'C'].map((slug) => `https://storefront.test/stories/${slug}`));
      assert.deepEqual(recipeTextsBySlug.A, [markerBySlug.A]);
      assert.deepEqual(recipeTextsBySlug.C, [markerBySlug.C]);
      assert.match(htmlBySlug.B, /<h1>Story B from list<\/h1>/);
      for (const html of Object.values(htmlBySlug)) assert.doesNotMatch(html, new RegExp(markerBySlug.B));
      assert.doesNotMatch(htmlBySlug.B, new RegExp(markerBySlug.A));
      assert.doesNotMatch(htmlBySlug.B, new RegExp(markerBySlug.C));
      assert.doesNotMatch(htmlBySlug.C, new RegExp(markerBySlug.A));
      assert.doesNotMatch(htmlBySlug.A, new RegExp(markerBySlug.C));
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, storyFixture);
});

test('story prerender warns on malformed detail JSON and preserves list fallback', async () => {
  const story = { slug: 'A', title: 'Story A list title', summary: 'Story A list summary', productIds: [] };
  const marker = 'DETAIL_MARKER_VALID_A';
  const expectedWarning = '/api/stories/A: invalid detail JSON; using list data';
  const storyFixture = {
    products: [],
    totalCount: 0,
    categories: [],
    stories: [story],
    details: { A: { slug: 'A', slides: [{ kind: 'Text', caption: marker }] } },
    storyDetailBodies: {},
    strictStoryDetails: true
  };
  const expectedFetches = [
    '/api/catalog/products?page=1&pageSize=100',
    '/api/catalog/categories',
    '/api/stories',
    '/api/stories/A'
  ];

  await withFixtureApi(async (api, requests) => {
    for (const scenario of [
      { name: 'valid', malformed: false },
      { name: 'malformed', malformed: true }
    ]) {
      const { root, guard } = createBuildRoot();
      const requestStart = requests.length;
      try {
        storyFixture.storyDetailBodies = scenario.malformed ? { A: '{"slug":"A",' } : {};
        const env = testEnv(api, 'true');
        const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), env);
        assert.equal(build.code, 0, `${scenario.name} detail JSON should preserve successful prerender fallback: ${build.stderr || build.stdout}`);

        const paths = requests.slice(requestStart);
        assert.deepEqual(paths.slice().sort(), expectedFetches.slice().sort(), `${scenario.name} must request each expected mocked path exactly once`);
        assert.equal(paths.filter((path) => path === '/api/stories/A').length, 1, `${scenario.name} detail request must not retry`);

        const storyPath = join(root, 'dist', 'stories', 'A', 'index.html');
        const sitemapPath = join(root, 'dist', 'sitemap.xml');
        assert.equal(existsSync(storyPath), true, `${scenario.name} must write story A`);
        assert.equal(existsSync(sitemapPath), true, `${scenario.name} must write sitemap`);
        const html = readFileSync(storyPath, 'utf8');
        const sitemap = readFileSync(sitemapPath, 'utf8');
        assert.deepEqual(
          [...sitemap.matchAll(/<loc>([^<]+)<\/loc>/g)].map(([, url]) => url).filter((url) => url.startsWith('https://storefront.test/stories/')),
          ['https://storefront.test/stories/A']
        );
        const recipe = [...html.matchAll(/<script type="application\/ld\+json"[^>]*>([\s\S]*?)<\/script>/g)]
          .map(([, json]) => JSON.parse(json))
          .find((graph) => graph['@type'] === 'Recipe');

        if (scenario.malformed) {
          assert.match(html, /<h1>Story A list title<\/h1>/);
          assert.equal(recipe?.recipeInstructions?.length ?? 0, 0, 'malformed detail JSON must not fabricate recipe steps');
          assert.deepEqual(build.stderr.trim().split(/\r?\n/), [expectedWarning], 'emit exactly one sanitized diagnostic and no parser details');
        } else {
          assert.deepEqual(recipe?.recipeInstructions?.map((step) => step.text), [marker]);
          assert.doesNotMatch(build.stderr, /invalid detail JSON/);
        }
      } finally {
        rmSync(root, { recursive: true, force: true });
      }
    }
    storyFixture.storyDetailBodies = {};
  }, storyFixture);
});

test('Persian story slugs keep encoded public URLs and decoded single-segment files', async () => {
  const storyFixture = {
    stories: [
      { slug: 'سوپ-عدس', title: 'سوپ عدس', summary: 'داستان سوپ عدس', productIds: [] },
      { slug: 'lentil-soup', title: 'Lentil soup', summary: 'Lentil soup story', productIds: [] }
    ],
    details: {
      'سوپ-عدس': { slug: 'سوپ-عدس', slides: [] },
      'lentil-soup': { slug: 'lentil-soup', slides: [] }
    }
  };

  await withFixtureApi(async (api) => {
    const { root, guard } = createBuildRoot();
    try {
      const env = testEnv(api, 'true');
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), env);
      assert.equal(build.code, 0, build.stderr || build.stdout);

      const sitemap = readFileSync(join(root, 'dist', 'sitemap.xml'), 'utf8');
      const storyUrl = 'https://storefront.test/stories/%D8%B3%D9%88%D9%BE-%D8%B9%D8%AF%D8%B3';
      const sitemapUrls = [...sitemap.matchAll(/<loc>([^<]+)<\/loc>/g)].map(([, url]) => url);
      assert.ok(sitemapUrls.includes(storyUrl));
      assert.ok(sitemapUrls.includes('https://storefront.test/stories/lentil-soup'));
      const persianHtml = readFileSync(join(root, 'dist', 'stories', 'سوپ-عدس', 'index.html'), 'utf8');
      const asciiHtml = readFileSync(join(root, 'dist', 'stories', 'lentil-soup', 'index.html'), 'utf8');
      for (const [html, title, canonical] of [
        [persianHtml, 'سوپ عدس', storyUrl],
        [asciiHtml, 'Lentil soup', 'https://storefront.test/stories/lentil-soup']
      ]) {
        assert.match(html, new RegExp(`<h1>${title}</h1>`));
        assert.ok(html.includes(`<link rel="canonical" href="${canonical}" />`));
      }
      assert.equal(existsSync(join(root, 'dist', 'stories', 'سوپ-عدس')), true);
      assert.equal(existsSync(join(root, 'dist', 'stories', '%D8%B3%D9%88%D9%BE-%D8%B9%D8%AF%D8%B3')), false);

      const verify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), {
        ...env,
        PRERENDER_REQUIRE_CATALOG: 'true'
      });
      assert.equal(verify.code, 0, verify.stderr || verify.stdout);
      assert.match(verify.stdout, /Verified \d+ prerendered routes/);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, storyFixture);
});

test('story image URLs use the API origin while preserving absolute URLs and storefront defaults', async () => {
  const storyFixture = {
    stories: [
      { slug: 'api-images', title: 'داستان با تصاویر API', summary: 'جلد و مرحله از API', coverImageUrl: '/Uploads/cover.jpg', productIds: [] },
      { slug: 'absolute-images', title: 'داستان با تصاویر مطلق', summary: 'نشانی مطلق حفظ می‌شود', coverImageUrl: 'https://cdn.example/cover.jpg', productIds: [] },
      { slug: 'default-image', title: 'داستان بدون جلد', summary: 'تصویر پیش‌فرض فروشگاه', productIds: [] }
    ],
    details: {
      'api-images': { slug: 'api-images', slides: [{ kind: 'Image', mediaUrl: '/Uploads/step.jpg', caption: 'مرحلهٔ آزمایشی.' }] },
      'absolute-images': { slug: 'absolute-images', slides: [{ kind: 'Image', mediaUrl: 'https://cdn.example/step.jpg', caption: 'Absolute step.' }] },
      'default-image': { slug: 'default-image', slides: [] }
    }
  };

  await withFixtureApi(async (api) => {
    const { root, guard } = createBuildRoot();
    try {
      const env = testEnv(api, 'true');
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), env);
      assert.equal(build.code, 0, build.stderr || build.stdout);

      const htmlFor = (slug) => readFileSync(join(root, 'dist', 'stories', slug, 'index.html'), 'utf8');
      const jsonLdFor = (html, type) => [...html.matchAll(/<script type="application\/ld\+json"[^>]*>([\s\S]*?)<\/script>/g)]
        .map(([, json]) => JSON.parse(json))
        .find((graph) => graph['@type'] === type);
      const metaContent = (html, attribute, name) => html.match(new RegExp(`<meta ${attribute}="${name}" content="([^"]+)"`))?.[1];
      const apiCover = `${api}/Uploads/cover.jpg`;
      const apiStep = `${api}/Uploads/step.jpg`;
      const apiHtml = htmlFor('api-images');
      const apiRecipe = jsonLdFor(apiHtml, 'Recipe');
      assert.equal(metaContent(apiHtml, 'property', 'og:image'), apiCover);
      assert.equal(metaContent(apiHtml, 'name', 'twitter:image'), apiCover);
      assert.deepEqual(apiRecipe.image, [apiCover]);
      assert.equal(apiRecipe.recipeInstructions[0].image, apiStep);

      const absoluteHtml = htmlFor('absolute-images');
      const absoluteRecipe = jsonLdFor(absoluteHtml, 'Recipe');
      assert.equal(metaContent(absoluteHtml, 'property', 'og:image'), 'https://cdn.example/cover.jpg');
      assert.equal(metaContent(absoluteHtml, 'name', 'twitter:image'), 'https://cdn.example/cover.jpg');
      assert.deepEqual(absoluteRecipe.image, ['https://cdn.example/cover.jpg']);
      assert.equal(absoluteRecipe.recipeInstructions[0].image, 'https://cdn.example/step.jpg');

      const defaultHtml = htmlFor('default-image');
      const defaultRecipe = jsonLdFor(defaultHtml, 'Recipe');
      const storefrontImage = 'https://storefront.test/icons/og-cover.png';
      assert.equal(metaContent(defaultHtml, 'property', 'og:image'), storefrontImage);
      assert.equal(metaContent(defaultHtml, 'name', 'twitter:image'), storefrontImage);
      assert.deepEqual(defaultRecipe.image, [storefrontImage]);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, storyFixture);
});

test('product and category image URLs use the API origin and keep CDN and storefront defaults', async () => {
  const storyFixture = {
    products: [
      { id: 'api-product', name: 'عدس API', categoryId: 'api-category', price: 1000, currency: 'IRR', unit: 'بسته', available: true, imageUrl: '/Uploads/lentils.jpg' },
      { id: 'absolute-product', name: 'عدس CDN', categoryId: 'api-category', price: 1000, currency: 'IRR', unit: 'بسته', available: true, imageUrl: 'https://cdn.example/lentils.jpg' },
      { id: 'default-product', name: 'عدس پیش‌فرض', categoryId: 'api-category', price: 1000, currency: 'IRR', unit: 'بسته', available: true, imageUrl: '' }
    ],
    categories: [
      { id: 'api-category', slug: 'api-pulses', name: 'حبوبات API', imageUrl: '/Uploads/pulses.jpg' },
      { id: 'absolute-category', slug: 'cdn-pulses', name: 'حبوبات CDN', imageUrl: 'https://cdn.example/pulses.jpg' },
      { id: 'default-category', slug: 'default-pulses', name: 'حبوبات پیش‌فرض' }
    ],
    stories: []
  };

  await withFixtureApi(async (api) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.equal(build.code, 0, build.stderr || build.stdout);

      const htmlFor = (kind, id) => readFileSync(join(root, 'dist', kind, id, 'index.html'), 'utf8');
      const productFor = (html) => [...html.matchAll(/<script type="application\/ld\+json"[^>]*>([\s\S]*?)<\/script>/g)]
        .map(([, json]) => JSON.parse(json))
        .find((graph) => graph['@type'] === 'Product');
      const metaContent = (html, attribute, name) => html.match(new RegExp(`<meta ${attribute}="${name}" content="([^"]+)"`))?.[1];
      const storefrontImage = 'https://storefront.test/icons/og-cover.png';

      const apiProductHtml = htmlFor('products', 'api-product');
      const apiProduct = productFor(apiProductHtml);
      const apiProductImage = `${api}/Uploads/lentils.jpg`;
      assert.equal(metaContent(apiProductHtml, 'property', 'og:image'), apiProductImage);
      assert.equal(metaContent(apiProductHtml, 'name', 'twitter:image'), apiProductImage);
      assert.deepEqual(apiProduct.image, [apiProductImage]);

      const absoluteProductHtml = htmlFor('products', 'absolute-product');
      const absoluteProduct = productFor(absoluteProductHtml);
      assert.equal(metaContent(absoluteProductHtml, 'property', 'og:image'), 'https://cdn.example/lentils.jpg');
      assert.equal(metaContent(absoluteProductHtml, 'name', 'twitter:image'), 'https://cdn.example/lentils.jpg');
      assert.deepEqual(absoluteProduct.image, ['https://cdn.example/lentils.jpg']);

      const defaultProductHtml = htmlFor('products', 'default-product');
      const defaultProduct = productFor(defaultProductHtml);
      assert.equal(metaContent(defaultProductHtml, 'property', 'og:image'), storefrontImage);
      assert.equal(metaContent(defaultProductHtml, 'name', 'twitter:image'), storefrontImage);
      assert.deepEqual(defaultProduct.image, [storefrontImage]);

      const apiCategoryHtml = htmlFor('categories', 'api-pulses');
      const apiCategoryImage = `${api}/Uploads/pulses.jpg`;
      assert.equal(metaContent(apiCategoryHtml, 'property', 'og:image'), apiCategoryImage);
      assert.equal(metaContent(apiCategoryHtml, 'name', 'twitter:image'), apiCategoryImage);

      const absoluteCategoryHtml = htmlFor('categories', 'cdn-pulses');
      assert.equal(metaContent(absoluteCategoryHtml, 'property', 'og:image'), 'https://cdn.example/pulses.jpg');
      assert.equal(metaContent(absoluteCategoryHtml, 'name', 'twitter:image'), 'https://cdn.example/pulses.jpg');

      const defaultCategoryHtml = htmlFor('categories', 'default-pulses');
      assert.equal(metaContent(defaultCategoryHtml, 'property', 'og:image'), storefrontImage);
      assert.equal(metaContent(defaultCategoryHtml, 'name', 'twitter:image'), storefrontImage);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, storyFixture);
});

test('product detail routes, category links, canonical URLs and sitemap use the public catalog slug', async () => {
  const storyFixture = {
    products: [{
      id: 'internal-product-id', slug: 'public-beras', name: 'برنج تازه', categoryId: 'rice-internal-id',
      price: 1000, currency: 'IRR', unit: 'بسته', available: true, imageUrl: '', description: 'برنج'
    }],
    categories: [{ id: 'rice-internal-id', slug: 'rice', name: 'برنج' }],
    stories: []
  };

  await withFixtureApi(async (api) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.equal(build.code, 0, build.stderr || build.stdout);

      const productHtmlPath = join(root, 'dist', 'products', 'public-beras', 'index.html');
      assert.equal(existsSync(productHtmlPath), true);
      assert.equal(existsSync(join(root, 'dist', 'products', 'internal-product-id', 'index.html')), false);
      const productHtml = readFileSync(productHtmlPath, 'utf8');
      assert.match(productHtml, /<link rel="canonical" href="https:\/\/storefront\.test\/products\/public-beras"/);
      const categoryHtml = readFileSync(join(root, 'dist', 'categories', 'rice', 'index.html'), 'utf8');
      assert.equal(existsSync(join(root, 'dist', 'categories', 'rice-internal-id', 'index.html')), false);
      assert.match(categoryHtml, /href="\/products\/public-beras"/);
      assert.match(readFileSync(join(root, 'dist', 'sitemap.xml'), 'utf8'), /https:\/\/storefront\.test\/products\/public-beras/);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, storyFixture);
});

test('catalog prerender fails closed when a product slug is missing', async () => {
  const storyFixture = {
    products: [{ id: 'no-public-slug', name: 'محصول بدون slug' }],
    itemsByPage: { 1: [{ id: 'no-public-slug', name: 'محصول بدون slug' }] },
    categories: [],
    stories: []
  };

  await withFixtureApi(async (api) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.notEqual(build.code, 0);
      assert.match(build.stderr, /Product catalogue page 1 row 1 slug is missing/);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, storyFixture);
});

test('release verifier requires a Product JSON-LD node on each product route', async () => {
  const storyFixture = {
    products: [{
      id: 'lentils', name: 'عدس آزمایشی', categoryId: 'pulses', price: 1000, currency: 'IRR',
      unit: 'بسته', available: true, imageUrl: '/Uploads/lentils.jpg'
    }],
    categories: [],
    stories: []
  };

  await withFixtureApi(async (api) => {
    const { root, guard } = createBuildRoot();
    try {
      const env = testEnv(api, 'true');
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), env);
      assert.equal(build.code, 0, build.stderr || build.stdout);

      const verify = () => runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), {
        ...env,
        PRERENDER_REQUIRE_CATALOG: 'true'
      });
      const healthy = await verify();
      assert.equal(healthy.code, 0, healthy.stderr || healthy.stdout);

      const productFile = join(root, 'dist', 'products', 'lentils', 'index.html');
      const html = readFileSync(productFile, 'utf8');
      const productBlock = [...html.matchAll(/<script\s+type="application\/ld\+json"[^>]*>[\s\S]*?<\/script>/gi)]
        .map(([block]) => block)
        .find((block) => JSON.parse(block.match(/>([\s\S]*?)<\/script>/i)[1])['@type'] === 'Product');
      assert.ok(productBlock, 'the healthy product fixture must contain its Product JSON-LD block');
      writeFileSync(productFile, html.replace(productBlock, ''), 'utf8');

      const missingProduct = await verify();
      assert.notEqual(missingProduct.code, 0, 'verification must reject a product route without Product JSON-LD');
      assert.match(missingProduct.stderr, /Missing Product JSON-LD node on \/products\/lentils\./);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, storyFixture);
});

test('product FAQ body matches every ordered FAQPage question and answer', async () => {
  const weightPolicy = { byWeight: true, minimumQuantity: 100, step: 100, maximumQuantity: 5000 };
  const countPolicy = { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 20 };
  const products = [
    {
      id: 'weighted-available', name: 'پسته', categoryId: 'category-1', unit: 'گرم',
      price: 100000, pricePerKilogram: 245000, currency: 'IRR', available: true,
      quantityPolicy: weightPolicy, imageUrl: '', description: 'محصول وزنی موجود'
    },
    {
      id: 'count-unavailable', name: 'خرما', categoryId: 'category-1', unit: 'بسته',
      price: 11000, currency: 'IRR', available: false,
      quantityPolicy: countPolicy, imageUrl: '', description: 'محصول عددی ناموجود'
    }
  ];
  const decodeHtml = (value) => value
    .replaceAll('&quot;', '"')
    .replaceAll('&#39;', "'")
    .replaceAll('&gt;', '>')
    .replaceAll('&lt;', '<')
    .replaceAll('&amp;', '&');

  await withFixtureApi(async (api) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.equal(build.code, 0, build.stderr || build.stdout);

      for (const product of products) {
        const html = readFileSync(join(root, 'dist', 'products', product.id, 'index.html'), 'utf8');
        const main = html.match(/<main[\s\S]*?<\/main>/)?.[0] ?? '';
        const faqSection = main.match(/<section>[\s\S]*?<dl>([\s\S]*?)<\/dl>[\s\S]*?<\/section>/)?.[1] ?? '';
        const visiblePairs = [...faqSection.matchAll(/<dt>([\s\S]*?)<\/dt>\s*<dd>([\s\S]*?)<\/dd>/g)]
          .map(([, question, answer]) => ({ question: decodeHtml(question), answer: decodeHtml(answer) }));
        const faqPage = [...html.matchAll(/<script type="application\/ld\+json"[^>]*>([\s\S]*?)<\/script>/g)]
          .map(([, json]) => JSON.parse(json))
          .find((graph) => graph['@type'] === 'FAQPage');
        const structuredPairs = faqPage.mainEntity.map((item) => ({ question: item.name, answer: item.acceptedAnswer.text }));

        assert.deepEqual(visiblePairs, structuredPairs, `${product.id}: visible FAQ pairs must match FAQPage in order`);
      }
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, { products });
});

test('quantity policy FAQ formats weight and count values like the storefront', async () => {
  const products = [
    {
      id: 'weighted-quantity', name: 'عدس وزنی', categoryId: 'category-1', unit: 'گرم',
      price: 100000, currency: 'IRR', available: true, imageUrl: '', description: 'محصول وزنی',
      quantityPolicy: { byWeight: true, minimumQuantity: 1500, step: 250, maximumQuantity: 10000 }
    },
    {
      id: 'count-quantity', name: 'بستهٔ عددی', categoryId: 'category-1', unit: 'بسته',
      price: 10000, currency: 'IRR', available: true, imageUrl: '', description: 'محصول عددی',
      quantityPolicy: { byWeight: false, minimumQuantity: 3, step: 2, maximumQuantity: 20 }
    },
    {
      id: 'no-quantity-policy', name: 'کالای ساده', categoryId: 'category-1', unit: 'بسته',
      price: 10000, currency: 'IRR', available: true, imageUrl: '', description: 'بدون سیاست مقدار'
    }
  ];
  const expectedAnswer = 'حداقل سفارش ۱٫۵ کیلوگرم و هر بار افزایش ۲۵۰ گرم است.';
  const question = 'حداقل مقدار سفارش و گام افزایش چقدر است؟';

  await withFixtureApi(async (api) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.equal(build.code, 0, build.stderr || build.stdout);

      const decodeHtml = (value) => value
        .replaceAll('&quot;', '"')
        .replaceAll('&#39;', "'")
        .replaceAll('&gt;', '>')
        .replaceAll('&lt;', '<')
        .replaceAll('&amp;', '&');

      for (const product of products) {
        const html = readFileSync(join(root, 'dist', 'products', product.id, 'index.html'), 'utf8');
        const main = html.match(/<main[\s\S]*?<\/main>/)?.[0] ?? '';
        const faqSection = main.match(/<section>[\s\S]*?<dl>([\s\S]*?)<\/dl>[\s\S]*?<\/section>/)?.[1] ?? '';
        const bodyPair = [...faqSection.matchAll(/<dt>([\s\S]*?)<\/dt>\s*<dd>([\s\S]*?)<\/dd>/g)]
          .map(([, name, answer]) => ({ name: decodeHtml(name), answer: decodeHtml(answer) }))
          .find((item) => item.name === question);
        const faqPage = [...html.matchAll(/<script type="application\/ld\+json"[^>]*>([\s\S]*?)<\/script>/g)]
          .map(([, json]) => JSON.parse(json))
          .find((graph) => graph['@type'] === 'FAQPage');
        const structuredAnswer = faqPage.mainEntity.find((item) => item.name === question)?.acceptedAnswer.text;
        const expected = product.id === 'weighted-quantity'
          ? expectedAnswer
          : product.id === 'count-quantity'
            ? 'حداقل سفارش ۳ بسته و هر بار افزایش ۲ بسته است.'
            : 'مقدار سفارش این کالا یک واحد است.';

        assert.equal(bodyPair?.answer, expected, `${product.id}: visible quantity FAQ answer`);
        assert.equal(structuredAnswer, expected, `${product.id}: FAQPage quantity answer`);
      }
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, { products });
});

test('product price FAQ matches the rendered product answer for explicit and fallback unit prices', async () => {
  const weightPolicy = { byWeight: true, minimumQuantity: 100, step: 100, maximumQuantity: 5000 };
  const countPolicy = { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 20 };
  const productFixture = (overrides) => ({
    id: 'fixture-product', name: 'محصول آزمایشی', categoryId: 'category-1', unit: 'بسته',
    price: 100000, currency: 'IRR', imageUrl: '', description: 'توضیح آزمون', available: true,
    quantityPolicy: countPolicy, ...overrides
  });
  const fixtures = [
    { id: 'weighted-explicit', product: productFixture({ id: 'weighted-explicit', name: 'پسته', unit: 'گرم', quantityPolicy: weightPolicy, pricePerKilogram: 245000 }), expected: 'قیمت هر کیلوگرم ۲۴۵٬۰۰۰ ریال است و مبلغ نهایی بر اساس وزن انتخابی محاسبه می‌شود.', offer: { price: 245000, priceCurrency: 'IRR' } },
    { id: 'weighted-null', product: productFixture({ id: 'weighted-null', name: 'لوبیا', unit: 'گرم', quantityPolicy: weightPolicy, price: 180000, pricePerKilogram: null }), expected: 'قیمت هر کیلوگرم ۱۸۰٬۰۰۰ ریال است و مبلغ نهایی بر اساس وزن انتخابی محاسبه می‌شود.', offer: { price: 180000, priceCurrency: 'IRR' } },
    { id: 'count-explicit', product: productFixture({ id: 'count-explicit', name: 'خرما', price: 11000, pricePerUnit: 14500 }), expected: 'قیمت هر بسته ۱۴٬۵۰۰ ریال است.', offer: { price: 14500, priceCurrency: 'IRR' } },
    { id: 'count-missing', product: productFixture({ id: 'count-missing', name: 'نخود', price: 9200 }), expected: 'قیمت هر بسته ۹٬۲۰۰ ریال است.', offer: { price: 9200, priceCurrency: 'IRR' } },
    { id: 'weighted-toman', product: productFixture({ id: 'weighted-toman', name: 'زعفران', unit: 'گرم', quantityPolicy: weightPolicy, price: 100000, pricePerKilogram: 245000, currency: 'TOM' }), expected: 'قیمت هر کیلوگرم ۲۴۵٬۰۰۰ تومان است و مبلغ نهایی بر اساس وزن انتخابی محاسبه می‌شود.', offer: { price: 2450000, priceCurrency: 'IRR' } }
  ];

  await withFixtureApi(async (api) => {
    const { root, guard } = createBuildRoot();
    try {
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), testEnv(api, 'true'));
      assert.equal(build.code, 0, build.stderr || build.stdout);

      for (const fixture of fixtures) {
        const html = readFileSync(join(root, 'dist', 'products', fixture.id, 'index.html'), 'utf8');
        const body = html.match(/<main[\s\S]*?<\/main>/)?.[0] ?? '';
        const question = `قیمت ${fixture.product.name} چقدر است؟`;
        const bodyQuestionIndex = body.indexOf(question);
        const bodyAnswer = bodyQuestionIndex < 0 ? null : body.slice(bodyQuestionIndex).match(/<dd>([\s\S]*?)<\/dd>/)?.[1] ?? null;
        const faq = [...html.matchAll(/<script type="application\/ld\+json"[^>]*>([\s\S]*?)<\/script>/g)]
          .map(([, json]) => JSON.parse(json))
          .find((graph) => graph['@type'] === 'FAQPage');
        const structuredAnswer = faq.mainEntity.find((item) => item.name === question)?.acceptedAnswer.text;
        const product = [...html.matchAll(/<script type="application\/ld\+json"[^>]*>([\s\S]*?)<\/script>/g)]
          .map(([, json]) => JSON.parse(json))
          .find((graph) => graph['@type'] === 'Product');
        const offer = product.offers;

        assert.deepEqual(
          { bodyAnswer, structuredAnswer },
          { bodyAnswer: fixture.expected, structuredAnswer: fixture.expected },
          `${fixture.id}: static page and FAQPage price answers`
        );
        assert.deepEqual(
          { price: offer.price, priceCurrency: offer.priceCurrency, hasPriceValidUntil: Object.hasOwn(offer, 'priceValidUntil') },
          { ...fixture.offer, hasPriceValidUntil: false },
          `${fixture.id}: Product.offers facts`
        );
      }
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, { products: fixtures.map((fixture) => fixture.product) });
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

test('release verifier rejects a missing story page still listed in the sitemap', async () => {
  const stories = ['A', 'B'].map((slug) => ({
    slug,
    title: `Story ${slug} list title`,
    summary: `Story ${slug} unique summary`,
    productIds: []
  }));
  const storyFixture = {
    products: [],
    totalCount: 0,
    categories: [],
    stories,
    details: Object.fromEntries(stories.map((story) => [story.slug, {
      slug: story.slug,
      slides: [{ kind: 'Text', caption: `Story ${story.slug} detail marker` }]
    }])),
    strictStoryDetails: true
  };
  const expectedRequests = [
    '/api/catalog/products?page=1&pageSize=100',
    '/api/catalog/categories',
    '/api/stories',
    '/api/stories/A',
    '/api/stories/B'
  ];

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      const env = testEnv(api, 'true');
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), env);
      assert.equal(build.code, 0, build.stderr || build.stdout);
      assert.deepEqual(requests.slice().sort(), expectedRequests.slice().sort(), 'the mocked build must request only the fixture paths');

      const dist = join(root, 'dist');
      const storyAPath = join(dist, 'stories', 'A', 'index.html');
      const storyBPath = join(dist, 'stories', 'B', 'index.html');
      const sitemapPath = join(dist, 'sitemap.xml');
      const manifestPath = join(dist, 'public-routes.json');
      const sitemapBefore = readFileSync(sitemapPath);
      const manifestBefore = readFileSync(manifestPath);
      const sitemapUrls = [...sitemapBefore.toString('utf8').matchAll(/<loc>([^<]+)<\/loc>/g)].map(([, url]) => url);
      assert.equal(existsSync(storyAPath), true);
      assert.equal(existsSync(storyBPath), true);
      assert.ok(sitemapUrls.includes('https://storefront.test/stories/A'));
      assert.ok(sitemapUrls.includes('https://storefront.test/stories/B'));
      assert.deepEqual(JSON.parse(manifestBefore.toString('utf8')), { version: 1, storyPaths: ['/stories/A', '/stories/B'] });

      const verifyEnv = { ...env, PRERENDER_REQUIRE_CATALOG: 'true' };
      const controlVerify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), verifyEnv);
      assert.equal(controlVerify.code, 0, controlVerify.stderr || controlVerify.stdout);

      rmSync(storyAPath);
      assert.equal(existsSync(storyAPath), false);
      assert.equal(existsSync(storyBPath), true, 'story B must remain in the incomplete dist');
      assert.deepEqual(readFileSync(sitemapPath), sitemapBefore, 'only story A HTML is removed; sitemap bytes remain unchanged');
      assert.deepEqual(readFileSync(manifestPath), manifestBefore, 'the public route manifest bytes remain unchanged');

      const incompleteVerify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), verifyEnv);
      assert.equal(incompleteVerify.code, 1, incompleteVerify.stderr || incompleteVerify.stdout);
      assert.match(incompleteVerify.stderr, /Sitemap route has no prerendered HTML: \/stories\/A/);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, storyFixture);
});

test('release verifier rejects a public story route missing from the sitemap', async () => {
  const stories = ['A', 'B'].map((slug) => ({
    slug,
    title: `Story ${slug} list title`,
    summary: `Story ${slug} unique summary`,
    productIds: []
  }));
  const storyFixture = {
    products: [],
    totalCount: 0,
    categories: [],
    stories,
    details: Object.fromEntries(stories.map((story) => [story.slug, {
      slug: story.slug,
      slides: [{ kind: 'Text', caption: `Story ${story.slug} detail marker` }]
    }])),
    strictStoryDetails: true
  };
  const expectedRequests = [
    '/api/catalog/products?page=1&pageSize=100',
    '/api/catalog/categories',
    '/api/stories',
    '/api/stories/A',
    '/api/stories/B'
  ];

  await withFixtureApi(async (api, requests) => {
    const { root, guard } = createBuildRoot();
    try {
      writeFileSync(join(root, 'dist', 'public-routes.json'), '{"version":1,"storyPaths":["/stories/stale"]}', 'utf8');
      const env = testEnv(api, 'true');
      const build = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), env);
      assert.equal(build.code, 0, build.stderr || build.stdout);
      assert.deepEqual(requests.slice().sort(), expectedRequests.slice().sort(), 'the mocked build must request only the fixture paths');

      const dist = join(root, 'dist');
      const storyAPath = join(dist, 'stories', 'A', 'index.html');
      const storyBPath = join(dist, 'stories', 'B', 'index.html');
      const sitemapPath = join(dist, 'sitemap.xml');
      const manifestPath = join(dist, 'public-routes.json');
      const sitemapBefore = readFileSync(sitemapPath);
      const storyAHtmlBefore = readFileSync(storyAPath);
      const storyBHtmlBefore = readFileSync(storyBPath);
      const manifestBefore = readFileSync(manifestPath);
      const sitemapUrls = [...sitemapBefore.toString('utf8').matchAll(/<loc>([^<]+)<\/loc>/g)].map(([, url]) => url);
      assert.equal(existsSync(storyAPath), true);
      assert.equal(existsSync(storyBPath), true);
      assert.ok(manifestBefore, 'the successful build must write its public story route manifest');
      assert.deepEqual(JSON.parse(manifestBefore.toString('utf8')), { version: 1, storyPaths: ['/stories/A', '/stories/B'] });
      assert.ok(sitemapUrls.includes('https://storefront.test/stories/A'));
      assert.ok(sitemapUrls.includes('https://storefront.test/stories/B'));

      const verifyEnv = { ...env, PRERENDER_REQUIRE_CATALOG: 'true' };
      const controlVerify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), verifyEnv);
      assert.equal(controlVerify.code, 0, controlVerify.stderr || controlVerify.stdout);

      const storyAEntry = /  <url>\r?\n    <loc>https:\/\/storefront\.test\/stories\/A<\/loc>[\s\S]*?\r?\n  <\/url>\r?\n?/;
      const incompleteSitemap = sitemapBefore.toString('utf8').replace(storyAEntry, '');
      assert.notEqual(incompleteSitemap, sitemapBefore.toString('utf8'), 'the complete A sitemap entry must be removed');
      writeFileSync(sitemapPath, incompleteSitemap, 'utf8');
      assert.doesNotMatch(incompleteSitemap, /<loc>https:\/\/storefront\.test\/stories\/A<\/loc>/);
      assert.match(incompleteSitemap, /<loc>https:\/\/storefront\.test\/stories\/B<\/loc>/);
      assert.deepEqual(readFileSync(storyAPath), storyAHtmlBefore, 'story A HTML bytes must remain unchanged');
      assert.deepEqual(readFileSync(storyBPath), storyBHtmlBefore, 'story B HTML bytes must remain unchanged');
      assert.deepEqual(readFileSync(manifestPath), manifestBefore, 'the build manifest must remain unchanged');

      const incompleteVerify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), verifyEnv);
      assert.equal(incompleteVerify.code, 1, incompleteVerify.stderr || incompleteVerify.stdout);
      assert.match(incompleteVerify.stderr, /Public story route is missing from sitemap: \/stories\/A/);

      writeFileSync(sitemapPath, sitemapBefore);
      rmSync(manifestPath);
      const missingManifestVerify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), verifyEnv);
      assert.equal(missingManifestVerify.code, 1, missingManifestVerify.stderr || missingManifestVerify.stdout);
      assert.match(missingManifestVerify.stderr, /Public story route manifest is missing/);

      writeFileSync(manifestPath, '{ invalid json', 'utf8');
      const invalidManifestVerify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), verifyEnv);
      assert.equal(invalidManifestVerify.code, 1, invalidManifestVerify.stderr || invalidManifestVerify.stdout);
      assert.match(invalidManifestVerify.stderr, /Public story route manifest is invalid JSON/);
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, storyFixture);
});

test('release verifier rejects a sitemap story route absent from the current manifest', async () => {
  const story = (slug) => ({
    slug,
    title: `Story ${slug} list title`,
    summary: `Story ${slug} unique summary`,
    productIds: []
  });
  const storyDetail = (slug) => ({
    slug,
    slides: [{ kind: 'Text', caption: `Story ${slug} detail marker` }]
  });
  const storyFixture = {
    products: [],
    totalCount: 0,
    categories: [],
    stories: [story('A'), story('B')],
    details: { A: storyDetail('A'), B: storyDetail('B') },
    strictStoryDetails: true
  };

  await withFixtureApi(async (api) => {
    const { root, guard } = createBuildRoot();
    try {
      const env = testEnv(api, 'true');
      const firstBuild = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), env);
      assert.equal(firstBuild.code, 0, firstBuild.stderr || firstBuild.stdout);

      const dist = join(root, 'dist');
      const storyAPath = join(dist, 'stories', 'A', 'index.html');
      const sitemapPath = join(dist, 'sitemap.xml');
      const manifestPath = join(dist, 'public-routes.json');
      const firstSitemap = readFileSync(sitemapPath, 'utf8');
      const storyAEntry = firstSitemap.match(/  <url>\r?\n    <loc>https:\/\/storefront\.test\/stories\/A<\/loc>[\s\S]*?\r?\n  <\/url>\r?\n?/);
      assert.ok(storyAEntry, 'the first sitemap must contain the full A URL entry');
      assert.deepEqual(JSON.parse(readFileSync(manifestPath, 'utf8')).storyPaths, ['/stories/A', '/stories/B']);
      const firstStoryPaths = [...firstSitemap.matchAll(/<loc>([^<]+)<\/loc>/g)]
        .map(([, url]) => new URL(url).pathname)
        .filter((path) => path.startsWith('/stories/'))
        .sort();
      assert.deepEqual(firstStoryPaths, ['/stories/A', '/stories/B']);
      const storyAHtml = readFileSync(storyAPath);

      storyFixture.stories = [story('B'), story('C')];
      storyFixture.details = { B: storyDetail('B'), C: storyDetail('C') };
      const secondBuild = await runNode(root, guard, join(root, 'scripts', 'prerender.mjs'), env);
      assert.equal(secondBuild.code, 0, secondBuild.stderr || secondBuild.stdout);
      assert.equal(existsSync(storyAPath), true, 'the old A HTML must remain in the reused dist');
      assert.deepEqual(readFileSync(storyAPath), storyAHtml, 'the old A HTML must not change');

      const secondSitemap = readFileSync(sitemapPath);
      const secondSitemapText = secondSitemap.toString('utf8');
      const secondManifest = readFileSync(manifestPath);
      assert.deepEqual(JSON.parse(secondManifest.toString('utf8')).storyPaths, ['/stories/B', '/stories/C']);
      const secondStoryPaths = [...secondSitemapText.matchAll(/<loc>([^<]+)<\/loc>/g)]
        .map(([, url]) => new URL(url).pathname)
        .filter((path) => path.startsWith('/stories/'))
        .sort();
      assert.deepEqual(secondStoryPaths, ['/stories/B', '/stories/C']);
      assert.equal(existsSync(join(dist, 'stories', 'B', 'index.html')), true);
      assert.equal(existsSync(join(dist, 'stories', 'C', 'index.html')), true);

      const verifyEnv = { ...env, PRERENDER_REQUIRE_CATALOG: 'true' };
      const controlVerify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), verifyEnv);
      assert.equal(controlVerify.code, 0, controlVerify.stderr || controlVerify.stdout);

      const sitemapWithStaleStory = secondSitemapText.replace('</urlset>', `${storyAEntry[0]}</urlset>`);
      assert.notEqual(sitemapWithStaleStory, secondSitemapText, 'only the saved A sitemap entry is added');
      const storyPathsWithStaleStory = [...sitemapWithStaleStory.matchAll(/<loc>([^<]+)<\/loc>/g)]
        .map(([, url]) => new URL(url).pathname)
        .filter((path) => path.startsWith('/stories/'))
        .sort();
      assert.deepEqual(storyPathsWithStaleStory, ['/stories/A', '/stories/B', '/stories/C']);
      assert.deepEqual(readFileSync(manifestPath), secondManifest, 'the B/C manifest must remain unchanged');
      assert.deepEqual(readFileSync(storyAPath), storyAHtml, 'the old A HTML must remain unchanged');
      writeFileSync(sitemapPath, sitemapWithStaleStory, 'utf8');

      const extraStoryVerify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), verifyEnv);
      assert.equal(extraStoryVerify.code, 1, extraStoryVerify.stderr || extraStoryVerify.stdout);
      assert.match(extraStoryVerify.stderr, /Public story route is not in manifest: \/stories\/A/);

      writeFileSync(sitemapPath, secondSitemap);
      const restoredVerify = await runNode(root, guard, join(root, 'scripts', 'verify-prerender.mjs'), verifyEnv);
      assert.equal(restoredVerify.code, 0, restoredVerify.stderr || restoredVerify.stdout);
      assert.deepEqual(readFileSync(sitemapPath), secondSitemap, 'the original second sitemap bytes must be restored');
    } finally {
      rmSync(root, { recursive: true, force: true });
    }
  }, storyFixture);
});
