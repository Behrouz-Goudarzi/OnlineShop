import { readFileSync, existsSync } from 'node:fs';
import { join, resolve, sep } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(fileURLToPath(new URL('..', import.meta.url)));
const dist = join(root, 'dist');
const sitemap = readFileSync(join(dist, 'sitemap.xml'), 'utf8');
const robots = readFileSync(join(dist, 'robots.txt'), 'utf8');
const sitemapUrl = robots.match(/^Sitemap:\s*(\S+)$/m)?.[1];
if (!sitemapUrl || !/^https?:\/\//i.test(sitemapUrl)) throw new Error('robots.txt must declare an absolute sitemap URL.');

const expectedCrawlers = [
  'GPTBot', 'OAI-SearchBot', 'ChatGPT-User', 'PerplexityBot', 'ClaudeBot', 'Claude-SearchBot',
  'Google-Extended', 'Applebot-Extended', 'CCBot', 'Bytespider', 'Amazonbot'
];
const privatePaths = ['/cart', '/checkout', '/account', '/orders', '/wishlist', '/compare', '/login', '/payment/', '/search?'];
const groups = new Map(robots.split(/\r?\n\r?\n/).map((block) => {
  const [header, ...rules] = block.split(/\r?\n/);
  const agent = header?.match(/^User-agent:\s*(\S+)$/)?.[1];
  return [agent, rules.join('\n')];
}).filter(([agent]) => agent));
for (const agent of expectedCrawlers) {
  const rules = groups.get(agent);
  if (!rules?.includes('Allow: /')) throw new Error(`robots.txt has no public crawl policy for ${agent}.`);
  for (const path of privatePaths)
    if (!rules.includes(`Disallow: ${path}`)) throw new Error(`${agent} can crawl private path ${path}.`);
}

const urls = [...sitemap.matchAll(/<loc>([^<]+)<\/loc>/g)].map(([, value]) => value);
if (urls.length === 0 || urls.length > 50000) throw new Error(`Unexpected sitemap URL count: ${urls.length}.`);
if (process.env.PRERENDER_REQUIRE_CATALOG === 'true' &&
    !urls.some((value) => /^\/(products|categories|stories)\//.test(new URL(value).pathname))) {
  throw new Error('Release verification requires at least one prerendered product, category, or story route.');
}
if (process.env.PRERENDER_REQUIRE_CATALOG === 'true') {
  const manifestPath = join(dist, 'public-routes.json');
  if (!existsSync(manifestPath)) throw new Error('Public story route manifest is missing: public-routes.json.');

  let manifest;
  try {
    manifest = JSON.parse(readFileSync(manifestPath, 'utf8'));
  } catch {
    throw new Error('Public story route manifest is invalid JSON.');
  }

  const storyPaths = manifest?.version === 1 ? manifest.storyPaths : null;
  if (!Array.isArray(storyPaths) ||
      storyPaths.some((path) => typeof path !== 'string' || !/^\/stories\/[^/]+$/.test(path)) ||
      new Set(storyPaths).size !== storyPaths.length) {
    throw new Error('Public story route manifest is invalid: expected unique /stories/<slug> paths in storyPaths.');
  }

  const sitemapPaths = new Set(urls.map((value) => new URL(value).pathname));
  for (const path of storyPaths) {
    if (!sitemapPaths.has(path)) throw new Error(`Public story route is missing from sitemap: ${path}`);
  }
  const publicStoryPaths = new Set(storyPaths);
  for (const path of sitemapPaths) {
    if (/^\/stories\/[^/]+$/.test(path) && !publicStoryPaths.has(path)) {
      throw new Error(`Public story route is not in manifest: ${path}`);
    }
  }
}
const seenTitles = new Set();
const seenDescriptions = new Set();
for (const value of urls) {
  const url = new URL(value);
  const segments = url.pathname.split('/').filter(Boolean).map((segment) => {
    const decoded = decodeURIComponent(segment);
    return decoded.includes('/') || decoded.includes('\\') || decoded === '.' || decoded === '..'
      ? segment
      : decoded;
  });
  const file = resolve(dist, ...segments, 'index.html');
  if (!file.startsWith(`${resolve(dist)}${sep}`)) throw new Error(`Sitemap route escapes dist: ${url.pathname}`);
  if (!existsSync(file)) throw new Error(`Sitemap route has no prerendered HTML: ${url.pathname}`);
  const html = readFileSync(file, 'utf8');
  const title = html.match(/<title>([^<]+)<\/title>/i)?.[1]?.trim();
  const description = html.match(/<meta\s+name="description"\s+content="([^"]+)"/i)?.[1]?.trim();
  const canonical = html.match(/<link\s+rel="canonical"\s+href="([^"]+)"/i)?.[1];
  const renderedHtml = html.replace(/<noscript\b[^>]*>[\s\S]*?<\/noscript>/gi, '');
  const h1Count = [...renderedHtml.matchAll(/<h1(?:\s|>)/gi)].length;
  if (!title || !description || !canonical || h1Count !== 1)
    throw new Error(`Missing unique page metadata, canonical or single h1 on ${url.pathname}.`);
  if (canonical !== value) throw new Error(`Canonical ${canonical} does not match sitemap URL ${value}.`);
  if (seenTitles.has(title) || seenDescriptions.has(description))
    throw new Error(`Duplicate title or description on ${url.pathname}.`);
  seenTitles.add(title);
  seenDescriptions.add(description);

  const jsonLdGraphs = [...html.matchAll(/<script\s+type="application\/ld\+json"[^>]*>([\s\S]*?)<\/script>/gi)]
    .map(([, json]) => JSON.parse(json));
  if (url.pathname.startsWith('/products/') && !jsonLdGraphs.some((graph) => graph?.['@type'] === 'Product'))
    throw new Error(`Missing Product JSON-LD node on ${url.pathname}.`);
}
console.log(`Verified ${urls.length} prerendered routes, unique metadata, canonical links, JSON-LD, private crawler exclusions and absolute sitemap.`);
