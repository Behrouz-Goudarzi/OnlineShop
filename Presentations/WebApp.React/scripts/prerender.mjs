// Turns the built SPA shell into real HTML per route: crawlers and answer engines that do not run
// JavaScript still get the title, description, canonical, Open Graph, JSON-LD and a readable body.
// It also writes dist/sitemap.xml and dist/robots.txt from the same catalogue snapshot.
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve, sep } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const dist = join(root, 'dist');
const site = (process.env.VITE_SITE_URL || process.env.SITE_URL || 'https://hobootein.ir').replace(/\/+$/, '');
const api = (process.env.VITE_API_BASE_URL || process.env.API_BASE_URL || 'https://api.hobootein.ir').replace(/\/+$/, '');

const SITE_NAME = 'حبوبات و خواربار تازه';
const DEFAULT_TITLE = `${SITE_NAME} | خرید آنلاین حبوبات، خشکبار و ادویه`;
const DEFAULT_DESCRIPTION =
  'فروشگاه اینترنتی حبوبات، خواربار، خشکبار و ادویه‌جات؛ خرید گرمی و کیلویی با قیمت شفاف، ارسال به سراسر ایران و دستور پخت‌های گام‌به‌گام.';
const OG_IMAGE = `${site}/icons/og-cover.png`;

const escapeHtml = (value) =>
  String(value ?? '')
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#39;');

const escapeXml = escapeHtml;

async function fetchJson(path) {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), 10000);
  try {
    const response = await fetch(`${api}${path}`, { signal: controller.signal, headers: { Accept: 'application/json' } });
    if (!response.ok) throw new Error(`HTTP ${response.status}`);
    return await response.json();
  } finally {
    clearTimeout(timer);
  }
}

async function fetchStoryDetail(slug) {
  const path = `/api/stories/${encodeURIComponent(slug)}`;
  try {
    return await fetchJson(path);
  } catch (error) {
    if (error instanceof SyntaxError) console.warn(`${path}: invalid detail JSON; using list data`);
    throw error;
  }
}

function requireArray(value, path) {
  if (!Array.isArray(value)) {
    const receivedType = value === null ? 'null' : typeof value;
    throw new Error(`${path} returned ${receivedType}; expected an array.`);
  }
  return value;
}

function validateRequiredText(items, path, key) {
  for (const [index, item] of items.entries()) {
    const row = index + 1;
    const value = item?.[key];
    let reason;

    if (!Object.hasOwn(item ?? {}, key)) reason = 'is missing';
    else if (value === null) reason = 'is null';
    else if (typeof value !== 'string') reason = `must be a string; received ${typeof value}`;
    else if (value.length === 0) reason = 'must not be empty';
    else if (value.trim().length === 0) reason = 'must not be blank';

    if (reason) throw new Error(`${path} row ${row} ${key} ${reason}.`);
  }
}

function validateRouteKeys(items, path, key) {
  const firstRowByKey = new Map();
  for (const [index, item] of items.entries()) {
    const row = index + 1;
    const value = item?.[key];
    let reason;

    if (!Object.hasOwn(item ?? {}, key)) reason = 'is missing';
    else if (value === null) reason = 'is null';
    else if (typeof value !== 'string') reason = `must be a string; received ${typeof value}`;
    else if (value.length === 0) reason = 'must not be empty';
    else if (value.trim().length === 0) reason = 'must not be blank';
    else if (firstRowByKey.has(value)) reason = `duplicates row ${firstRowByKey.get(value)}`;

    if (reason) throw new Error(`${path} row ${row} ${key} ${reason}.`);
    firstRowByKey.set(value, row);
  }
}

function validateStoryDetailSlug(detail, path, expectedSlug) {
  const hasSlug = detail !== null && typeof detail === 'object' && Object.hasOwn(detail, 'slug');
  if (!hasSlug) {
    throw new Error(`${path} expected slug ${JSON.stringify(expectedSlug)}; received slug is missing.`);
  }

  const receivedSlug = detail.slug;
  if (typeof receivedSlug !== 'string') {
    const receivedType = receivedSlug === null ? 'null' : typeof receivedSlug;
    throw new Error(`${path} expected slug ${JSON.stringify(expectedSlug)}; received slug type ${receivedType}.`);
  }
  if (receivedSlug !== expectedSlug) {
    throw new Error(`${path} expected slug ${JSON.stringify(expectedSlug)}; received slug ${JSON.stringify(receivedSlug)}.`);
  }
}

/** The public list caps pageSize at 100, so the snapshot walks the pages. */
async function fetchAllProducts() {
  const pageSize = 100;
  const maxPages = 20;
  const capacity = pageSize * maxPages;
  const items = [];
  const seenIds = new Set();
  let expectedTotal;
  for (let page = 1; page <= maxPages; page++) {
    const result = await fetchJson(`/api/catalog/products?page=${page}&pageSize=${pageSize}`);
    const pageItems = result?.items;
    if (!Array.isArray(pageItems)) {
      const receivedType = pageItems === null ? 'null' : pageItems === undefined ? 'missing' : typeof pageItems;
      throw new Error(`Product catalogue page ${page} has invalid items (${receivedType}); expected an array.`);
    }
    if (pageItems.length > pageSize) {
      throw new Error(`Product catalogue page ${page} returned too many rows: requested ${pageSize}, received ${pageItems.length}.`);
    }
    const batch = pageItems;
    const pageTotal = result?.totalCount;
    if (!Number.isSafeInteger(pageTotal) || pageTotal < 0) {
      throw new Error(`Product catalogue page ${page} has invalid totalCount; expected a non-negative safe integer, received ${pageTotal}.`);
    }

    if (expectedTotal === undefined) {
      expectedTotal = pageTotal;
      if (expectedTotal > capacity) {
        throw new Error(`Product catalogue page ${page} is incomplete: expected ${expectedTotal} products, capacity is ${capacity}.`);
      }
    } else if (pageTotal !== expectedTotal) {
      throw new Error(`Product catalogue page ${page} changed totalCount from ${expectedTotal} to ${pageTotal}.`);
    }

    const receivedTotal = items.length + batch.length;
    if (receivedTotal > expectedTotal) {
      throw new Error(`Product catalogue page ${page} returned too many rows: expected ${expectedTotal}, received ${receivedTotal}.`);
    }

    for (const [rowIndex, product] of batch.entries()) {
      const id = product?.id;
      if (typeof id !== 'string' || id.trim().length === 0) {
        throw new Error(`Product catalogue page ${page} row ${rowIndex + 1} has an invalid id; expected a non-empty string.`);
      }
      if (seenIds.has(id)) {
        throw new Error(`Product catalogue page ${page} row ${rowIndex + 1} has a duplicate id.`);
      }
      seenIds.add(id);
    }

    validateRequiredText(batch, `Product catalogue page ${page}`, 'name');
    validateRequiredText(batch, `Product catalogue page ${page}`, 'slug');
    items.push(...batch);
    if (items.length === expectedTotal) break;
    if (batch.length < pageSize) {
      throw new Error(`Product catalogue page ${page} was short: expected ${expectedTotal} products, received ${items.length}.`);
    }
  }
  validateRouteKeys(items, 'Product catalogue', 'slug');
  if (items.length < expectedTotal) {
    throw new Error(`Product catalogue page ${maxPages} is incomplete: expected ${expectedTotal} products, capacity is ${capacity}, received ${items.length}.`);
  }
  return items;
}

function money(amount, currency) {
  return currency === 'TOM' ? { price: Math.round(amount * 10), priceCurrency: 'IRR' } : { price: amount, priceCurrency: currency || 'IRR' };
}

function apiMediaUrl(url) {
  return url?.startsWith('/') && !url.startsWith('//') ? `${api}${url}` : url;
}

function currencyTitle(currency) {
  return currency === 'TOM' ? 'تومان' : currency === 'IRR' ? 'ریال' : currency;
}

function formatNumber(value) {
  return new Intl.NumberFormat('fa-IR', { maximumFractionDigits: 3 }).format(value);
}

function formatQuantity(value, policy, unitTitle) {
  if (policy?.byWeight) {
    return value >= 1000
      ? `${formatNumber(value / 1000)} کیلوگرم`
      : `${formatNumber(value)} گرم`;
  }

  return `${formatNumber(value)} ${unitTitle?.trim() || 'عدد'}`;
}

const unitPriceFor = (product) => product.quantityPolicy?.byWeight
  ? product.pricePerKilogram ?? product.price
  : product.pricePerUnit ?? product.price;

const faqFor = (product) => {
  const policy = product.quantityPolicy;
  const unit = product.unit;
  const currency = currencyTitle(product.currency);
  const unitPrice = unitPriceFor(product);
  return [
    {
      question: `قیمت ${product.name} چقدر است؟`,
      answer: policy?.byWeight
        ? `قیمت هر کیلوگرم ${formatNumber(unitPrice)} ${currency} است و مبلغ نهایی بر اساس وزن انتخابی محاسبه می‌شود.`
        : `قیمت هر ${unit} ${formatNumber(unitPrice)} ${currency} است.`
    },
    {
      question: 'حداقل مقدار سفارش و گام افزایش چقدر است؟',
      answer: policy
        ? `حداقل سفارش ${formatQuantity(policy.minimumQuantity, policy, unit)} و هر بار افزایش ${formatQuantity(policy.step, policy, unit)} است.`
        : 'مقدار سفارش این کالا یک واحد است.'
    },
    {
      question: `آیا ${product.name} موجود است؟`,
      answer: product.available ? 'بله، این کالا در حال حاضر قابل سفارش است.' : 'این کالا در حال حاضر ناموجود است.'
    }
  ];
};

function headTags(route) {
  const canonical = `${site}${route.path}`;
  const graphs = [
    {
      '@context': 'https://schema.org',
      '@graph': [
        {
          '@type': 'Organization',
          '@id': `${site}/#organization`,
          name: SITE_NAME,
          url: `${site}/`,
          logo: { '@type': 'ImageObject', url: `${site}/icons/icon-512.png`, width: 512, height: 512 }
        },
        {
          '@type': 'WebSite',
          '@id': `${site}/#website`,
          url: `${site}/`,
          name: SITE_NAME,
          inLanguage: 'fa-IR',
          publisher: { '@id': `${site}/#organization` },
          potentialAction: {
            '@type': 'SearchAction',
            target: { '@type': 'EntryPoint', urlTemplate: `${site}/search?q={search_term_string}` },
            'query-input': 'required name=search_term_string'
          }
        }
      ]
    },
    ...(route.jsonLd ?? [])
  ];

  return `<!--seo:start-->
    <title>${escapeHtml(route.title)}</title>
    <meta name="description" content="${escapeHtml(route.description)}" />
    <meta name="robots" content="${route.noIndex ? 'noindex, nofollow' : 'index, follow, max-image-preview:large, max-snippet:-1, max-video-preview:-1'}" />
    <link rel="canonical" href="${escapeHtml(canonical)}" />
    <link rel="alternate" hreflang="fa-IR" href="${escapeHtml(canonical)}" />
    <link rel="alternate" hreflang="x-default" href="${escapeHtml(canonical)}" />
    <meta property="og:type" content="${route.type ?? 'website'}" />
    <meta property="og:site_name" content="${SITE_NAME}" />
    <meta property="og:locale" content="fa_IR" />
    <meta property="og:title" content="${escapeHtml(route.title)}" />
    <meta property="og:description" content="${escapeHtml(route.description)}" />
    <meta property="og:url" content="${escapeHtml(canonical)}" />
    <meta property="og:image" content="${escapeHtml(route.image ?? OG_IMAGE)}" />
    <meta property="og:image:alt" content="${escapeHtml(route.title)}" />
    <meta name="twitter:card" content="summary_large_image" />
    <meta name="twitter:title" content="${escapeHtml(route.title)}" />
    <meta name="twitter:description" content="${escapeHtml(route.description)}" />
    <meta name="twitter:image" content="${escapeHtml(route.image ?? OG_IMAGE)}" />
${graphs
  .map((graph, index) =>
    index === 0
      ? `    <script type="application/ld+json" id="site-graph-jsonld">${JSON.stringify(graph).replaceAll('</', '<\\/')}</script>`
      : `    <script type="application/ld+json" data-seo-jsonld="true">${JSON.stringify(graph).replaceAll('</', '<\\/')}</script>`
  )
  .join('\n')}
    <!--seo:end-->`;
}

function bodyFallback(route) {
  const links = (route.links ?? []).map((link) => `<li><a href="${escapeHtml(link.href)}">${escapeHtml(link.label)}</a></li>`).join('');
  const steps = (route.steps ?? []).map((step) => `<li>${escapeHtml(step)}</li>`).join('');
  const faq = route.faq ?? [];
  const faqSection = faq.length
    ? `<section><h2>پرسش‌های متداول</h2><dl>${faq.map((item) => `<dt>${escapeHtml(item.question)}</dt><dd>${escapeHtml(item.answer)}</dd>`).join('')}</dl></section>`
    : '';
  return `<div id="root">
      <main style="max-width:760px;margin:32px auto;padding:0 20px;font-family:Vazirmatn,Tahoma,sans-serif;line-height:2">
        <h1>${escapeHtml(route.h1 ?? route.title)}</h1>
        <p>${escapeHtml(route.summary ?? route.description)}</p>
        ${faqSection}
        ${steps ? `<section><h2>مراحل پخت</h2><ol>${steps}</ol></section>` : ''}
        ${links ? `<ul>${links}</ul>` : ''}
        <p><a href="/categories">دسته‌بندی‌ها</a> · <a href="/search">جست‌وجوی محصولات</a> · <a href="/stories">دستور پخت‌ها</a></p>
      </main>
    </div>`;
}

function render(template, route) {
  const withHead = template.replace(/<!--seo:start-->[\s\S]*?<!--seo:end-->/, headTags(route));
  return withHead.replace(/<div id="root"><\/div>/, bodyFallback(route));
}

function writeRoute(template, route) {
  const segments = route.path.split('/').filter(Boolean).map((segment) => {
    const decoded = decodeURIComponent(segment);
    return decoded.includes('/') || decoded.includes('\\') || decoded === '.' || decoded === '..'
      ? segment
      : decoded;
  });
  const target = resolve(dist, ...segments, 'index.html');
  if (!target.startsWith(`${resolve(dist)}${sep}`)) throw new Error(`Route path escapes dist: ${route.path}`);
  mkdirSync(dirname(target), { recursive: true });
  writeFileSync(target, render(template, route), 'utf8');
}

const template = readFileSync(join(dist, 'index.html'), 'utf8');
const routes = [];
const sitemapEntries = [];
const publicStoryPaths = [];

const staticRoutes = [
  { path: '/', title: DEFAULT_TITLE, description: DEFAULT_DESCRIPTION, h1: 'خوبی‌های هر روز را از ما بگیرید', priority: '1.0', changefreq: 'daily' },
  { path: '/categories', title: 'دسته‌بندی محصولات | حبوبات، خشکبار و ادویه', description: 'همهٔ دسته‌های فروشگاه: خوار و بار، خشکبار و ادویه‌جات.', h1: 'دسته‌بندی‌ها', priority: '0.8', changefreq: 'weekly' },
  { path: '/search', title: 'فروشگاه | همه محصولات', description: 'جست‌وجو و خرید حبوبات، خشکبار، ادویه‌جات و خواربار.', h1: 'همه محصولات', priority: '0.8', changefreq: 'weekly' },
  { path: '/offers', title: 'پیشنهادهای ویژه | محصولات دارای تخفیف', description: 'کالاهایی که قیمت فعلی‌شان از قیمت پیشین کمتر است.', h1: 'پیشنهادهای ویژه', priority: '0.7', changefreq: 'daily' },
  { path: '/stories', title: 'داستان‌های آشپزی و دستور پخت | فروشگاه', description: 'دستور پخت گام‌به‌گام با تصویر و ویدئو و پکیج مواد اولیه.', h1: 'داستان‌های آشپزی', priority: '0.7', changefreq: 'weekly' },
  { path: '/articles', title: 'مقالات و راهنمای خرید | فروشگاه', description: 'مقاله‌ها و راهنماهای نگهداری حبوبات و خشکبار، شناخت ادویه‌ها و پخت غذاهای ایرانی.', h1: 'مقالات', priority: '0.6', changefreq: 'weekly' },
  { path: '/about', title: 'درباره ما | فروشگاه حبوبات، خشکبار و ادویه', description: 'داستان فروشگاه، شیوهٔ انتخاب حبوبات و خشکبار، فروش گرمی و کیلویی و قیمت شفاف.', h1: 'دربارهٔ ما', priority: '0.6', changefreq: 'monthly' },
  { path: '/contact', title: 'ارتباط با ما | پشتیبانی فروشگاه', description: 'تلفن، ایمیل، شبکه‌های اجتماعی و فرم پیام برای ارتباط با پشتیبانی فروشگاه.', h1: 'ارتباط با ما', priority: '0.6', changefreq: 'monthly' },
  { path: '/rules', title: 'قوانین خرید | ثبت سفارش، پرداخت و ارسال', description: 'شرایط ثبت سفارش، پرداخت، ارسال، انصراف و مرجوعی در فروشگاه.', h1: 'قوانین خرید', priority: '0.5', changefreq: 'monthly' },
  { path: '/faq', title: 'پرسش‌های پرتکرار | راهنمای خرید', description: 'پاسخ کوتاه به پرسش‌های رایج دربارهٔ سفارش، پرداخت، وزن محصول و ارسال.', h1: 'پرسش‌های پرتکرار', priority: '0.5', changefreq: 'monthly' }
];

for (const route of staticRoutes) {
  routes.push(route);
  sitemapEntries.push(route);
}

if (process.env.PRERENDER_CATALOG === 'true') {
  // API access at build time is opt-in. Runtime API configuration remains independent.
  // Production builds fail closed when a catalogue source is unavailable instead of silently
  // publishing static fallback pages as if they represented the live catalogue.
  const [products, categoriesResponse, storiesResponse] = await Promise.all([
    fetchAllProducts(),
    fetchJson('/api/catalog/categories'),
    fetchJson('/api/stories')
  ]);
  const categories = requireArray(categoriesResponse, '/api/catalog/categories');
  const stories = requireArray(storiesResponse, '/api/stories');
  validateRouteKeys(categories, '/api/catalog/categories', 'id');
  validateRouteKeys(stories, '/api/stories', 'slug');
  validateRequiredText(categories, '/api/catalog/categories', 'name');
  validateRequiredText(stories, '/api/stories', 'title');
  for (const product of products) {
    const path = `/products/${encodeURIComponent(product.slug)}`;
    const moneyValue = money(unitPriceFor(product), product.currency);
    const faq = faqFor(product);
    routes.push({
      path,
      title: `خرید ${product.name} | قیمت و مشخصات`,
      description: (product.description ?? '').slice(0, 300) || `خرید ${product.name} از فروشگاه.`,
      h1: product.name,
      summary: product.description,
      faq,
      image: apiMediaUrl(product.imageUrl) || undefined,
      type: 'product',
      links: [{ href: '/search', label: 'همه محصولات' }],
      jsonLd: [
        {
          '@context': 'https://schema.org',
          '@type': 'Product',
          '@id': `${site}${path}#product`,
          name: product.name,
          description: product.description,
          sku: product.id,
          image: product.imageUrl ? [apiMediaUrl(product.imageUrl)] : [OG_IMAGE],
          brand: { '@type': 'Brand', name: SITE_NAME },
          offers: {
            '@type': 'Offer',
            url: `${site}${path}`,
            price: moneyValue.price,
            priceCurrency: moneyValue.priceCurrency,
            availability: product.available ? 'https://schema.org/InStock' : 'https://schema.org/OutOfStock',
            itemCondition: 'https://schema.org/NewCondition',
            seller: { '@id': `${site}/#organization` }
          }
        },
        {
          '@context': 'https://schema.org',
          '@type': 'BreadcrumbList',
          itemListElement: [
            { '@type': 'ListItem', position: 1, name: 'خانه', item: `${site}/` },
            { '@type': 'ListItem', position: 2, name: 'فروشگاه', item: `${site}/search` },
            { '@type': 'ListItem', position: 3, name: product.name, item: `${site}${path}` }
          ]
        },
        {
          '@context': 'https://schema.org',
          '@type': 'FAQPage',
          mainEntity: faq.map((item) => ({
            '@type': 'Question',
            name: item.question,
            acceptedAnswer: { '@type': 'Answer', text: item.answer }
          }))
        }
      ]
    });
    sitemapEntries.push({ path, priority: '0.9', changefreq: 'weekly' });
  }

  for (const category of categories ?? []) {
    if (typeof category.slug !== 'string' || category.slug.trim() === '') {
      throw new Error(`Category catalogue row ${category.id ?? '(unknown)'} slug is missing.`);
    }
    const path = `/categories/${encodeURIComponent(category.slug)}`;
    const items = products.filter((product) => product.categoryId === category.id);
    routes.push({
      path,
      title: `خرید ${category.name} | قیمت و موجودی`,
      description: `خرید ${category.name} تازه از فروشگاه؛ قیمت هر کیلوگرم، موجودی و امکان سفارش گرمی.`,
      h1: category.name,
      image: apiMediaUrl(category.imageUrl) || undefined,
      links: items.slice(0, 40).map((product) => ({ href: `/products/${encodeURIComponent(product.slug)}`, label: product.name })),
      jsonLd: [
        {
          '@context': 'https://schema.org',
          '@type': 'CollectionPage',
          name: category.name,
          url: `${site}${path}`,
          inLanguage: 'fa-IR'
        },
        {
          '@context': 'https://schema.org',
          '@type': 'ItemList',
          name: category.name,
          numberOfItems: items.length,
          itemListElement: items.slice(0, 100).map((product, index) => ({
            '@type': 'ListItem',
            position: index + 1,
            name: product.name,
            url: `${site}/products/${encodeURIComponent(product.slug)}`
          }))
        }
      ]
    });
    sitemapEntries.push({ path, priority: '0.8', changefreq: 'weekly' });
  }

  const storyDetails = await Promise.allSettled(
    (stories ?? []).slice(0, 50).map((story) => fetchStoryDetail(story.slug))
  );

  for (const [storyIndex, story] of (stories ?? []).slice(0, 50).entries()) {
    const detailResult = storyDetails[storyIndex];
    if (detailResult?.status === 'fulfilled') {
      validateStoryDetailSlug(detailResult.value, `/api/stories/${encodeURIComponent(story.slug)}`, story.slug);
    }
  }

  for (const [storyIndex, story] of (stories ?? []).entries()) {
    const path = `/stories/${encodeURIComponent(story.slug)}`;
    publicStoryPaths.push(path);
    const detailResult = storyDetails[storyIndex];
    const detail = detailResult?.status === 'fulfilled' ? detailResult.value : null;
    const slides = detail?.slides ?? [];
    const ingredients = (story.productIds ?? [])
      .map((id) => products.find((product) => product.id === id)?.name)
      .filter(Boolean);
    const steps = slides
      .filter((slide) => slide.caption?.trim())
      .map((slide, index) => ({
        '@type': 'HowToStep',
        position: index + 1,
        name: slide.caption.trim().slice(0, 90),
        text: slide.caption.trim(),
        ...(slide.kind === 'Image' ? { image: apiMediaUrl(slide.mediaUrl) } : {})
      }));
    routes.push({
      path,
      title: `دستور پخت ${story.title} | داستان آشپزی`,
      description: story.summary ?? `${story.title} — دستور پخت گام‌به‌گام با مواد اولیهٔ فروشگاه.`,
      h1: story.title,
      summary: story.summary,
      steps: steps.map((step) => step.text),
      image: apiMediaUrl(story.coverImageUrl) || undefined,
      type: 'article',
      links: ingredients.map((name) => ({ href: '/search', label: name })),
      jsonLd: [
        {
          '@context': 'https://schema.org',
          '@type': 'Recipe',
          name: story.title,
          description: story.summary ?? story.title,
          image: story.coverImageUrl ? [apiMediaUrl(story.coverImageUrl)] : [OG_IMAGE],
          author: { '@id': `${site}/#organization` },
          inLanguage: 'fa-IR',
          ...(ingredients.length > 0 ? { recipeIngredient: ingredients } : {}),
          ...(steps.length > 0 ? { recipeInstructions: steps } : {})
        }
      ]
    });
    sitemapEntries.push({ path, priority: '0.6', changefreq: 'monthly' });
  }
  console.log(`prerender: ${products.length} products, ${(categories ?? []).length} categories, ${(stories ?? []).length} stories`);
} else {
  console.log('prerender: catalogue fetch disabled; static routes only (set PRERENDER_CATALOG=true for release builds)');
}

for (const route of routes) writeRoute(template, route);

const urls = sitemapEntries
  .map(
    (entry) => `  <url>
    <loc>${escapeXml(`${site}${entry.path}`)}</loc>
    <changefreq>${entry.changefreq ?? 'weekly'}</changefreq>
    <priority>${entry.priority ?? '0.5'}</priority>
  </url>`
  )
  .join('\n');

writeFileSync(
  join(dist, 'sitemap.xml'),
  `<?xml version="1.0" encoding="UTF-8"?>
<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
${urls}
</urlset>
`,
  'utf8'
);

writeFileSync(
  join(dist, 'robots.txt'),
  `User-agent: *
Allow: /
Disallow: /cart
Disallow: /checkout
Disallow: /account
Disallow: /orders
Disallow: /wishlist
Disallow: /compare
Disallow: /login
Disallow: /payment/
Disallow: /search?

User-agent: GPTBot
Allow: /
Disallow: /cart
Disallow: /checkout
Disallow: /account
Disallow: /orders
Disallow: /wishlist
Disallow: /compare
Disallow: /login
Disallow: /payment/
Disallow: /search?

User-agent: OAI-SearchBot
Allow: /
Disallow: /cart
Disallow: /checkout
Disallow: /account
Disallow: /orders
Disallow: /wishlist
Disallow: /compare
Disallow: /login
Disallow: /payment/
Disallow: /search?

User-agent: ChatGPT-User
Allow: /
Disallow: /cart
Disallow: /checkout
Disallow: /account
Disallow: /orders
Disallow: /wishlist
Disallow: /compare
Disallow: /login
Disallow: /payment/
Disallow: /search?

User-agent: PerplexityBot
Allow: /
Disallow: /cart
Disallow: /checkout
Disallow: /account
Disallow: /orders
Disallow: /wishlist
Disallow: /compare
Disallow: /login
Disallow: /payment/
Disallow: /search?

User-agent: ClaudeBot
Allow: /
Disallow: /cart
Disallow: /checkout
Disallow: /account
Disallow: /orders
Disallow: /wishlist
Disallow: /compare
Disallow: /login
Disallow: /payment/
Disallow: /search?

User-agent: Claude-SearchBot
Allow: /
Disallow: /cart
Disallow: /checkout
Disallow: /account
Disallow: /orders
Disallow: /wishlist
Disallow: /compare
Disallow: /login
Disallow: /payment/
Disallow: /search?

User-agent: Google-Extended
Allow: /
Disallow: /cart
Disallow: /checkout
Disallow: /account
Disallow: /orders
Disallow: /wishlist
Disallow: /compare
Disallow: /login
Disallow: /payment/
Disallow: /search?

User-agent: Applebot-Extended
Allow: /
Disallow: /cart
Disallow: /checkout
Disallow: /account
Disallow: /orders
Disallow: /wishlist
Disallow: /compare
Disallow: /login
Disallow: /payment/
Disallow: /search?

User-agent: CCBot
Allow: /
Disallow: /cart
Disallow: /checkout
Disallow: /account
Disallow: /orders
Disallow: /wishlist
Disallow: /compare
Disallow: /login
Disallow: /payment/
Disallow: /search?

User-agent: Bytespider
Allow: /
Disallow: /cart
Disallow: /checkout
Disallow: /account
Disallow: /orders
Disallow: /wishlist
Disallow: /compare
Disallow: /login
Disallow: /payment/
Disallow: /search?

User-agent: Amazonbot
Allow: /
Disallow: /cart
Disallow: /checkout
Disallow: /account
Disallow: /orders
Disallow: /wishlist
Disallow: /compare
Disallow: /login
Disallow: /payment/
Disallow: /search?

Sitemap: ${site}/sitemap.xml
`,
  'utf8'
);

writeFileSync(
  join(dist, 'public-routes.json'),
  `${JSON.stringify({ version: 1, storyPaths: publicStoryPaths }, null, 2)}\n`,
  'utf8'
);

console.log(`prerender: ${routes.length} HTML routes, sitemap for ${site}`);
