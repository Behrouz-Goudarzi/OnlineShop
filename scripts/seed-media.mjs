/**
 * Generates the deterministic storefront artwork used by the catalog/content seeders.
 *
 * Every file lands in Presentations/Api/wwwroot/Uploads/seed and is referenced from the
 * seeders by the same key, so the dataset and its artwork stay in sync:
 *   node scripts/seed-media.mjs
 */
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const projectRoot = join(dirname(fileURLToPath(import.meta.url)), '..');
const outputDir = join(projectRoot, 'Presentations', 'Api', 'wwwroot', 'Uploads', 'seed');
mkdirSync(outputDir, { recursive: true });

const ink = '#2f2a22';
const muted = '#8a7f6a';
const brand = '#4d7c3a';
const font = "Vazirmatn, 'Segoe UI', Tahoma, sans-serif";

const palettes = {
  legume: ['#b5651d', '#e2a763'],
  rice: ['#c2a066', '#efe1c0'],
  nut: ['#8a5a2b', '#c9905a'],
  dried: ['#7a3b2e', '#bb6f52'],
  spice: ['#b33a1f', '#e88f4c'],
  saffron: ['#b8122c', '#f2b705'],
  package: [brand, '#93c26d'],
  oil: ['#c9a227', '#f1d76c'],
  tea: ['#3f2a1d', '#7d5638'],
  dairy: ['#b9ac93', '#e9e2d2'],
  salt: ['#9aa3a8', '#e3e8ea']
};

/** Small deterministic PRNG so regenerating the artwork never changes the layout. */
function seeded(seed) {
  let state = seed % 2147483647;
  if (state <= 0) state += 2147483646;
  return () => {
    state = (state * 16807) % 2147483647;
    return (state - 1) / 2147483646;
  };
}

function grains(seed, count, cx, cy, rx, ry, colors) {
  const random = seeded(seed);
  const dots = [];
  for (let index = 0; index < count; index += 1) {
    const angle = random() * Math.PI * 2;
    const radius = Math.sqrt(random());
    const x = cx + Math.cos(angle) * rx * radius;
    const y = cy + Math.sin(angle) * ry * radius;
    const size = 9 + random() * 11;
    const color = colors[index % colors.length];
    dots.push(
      `<ellipse cx="${x.toFixed(1)}" cy="${y.toFixed(1)}" rx="${size.toFixed(1)}" ry="${(size * 0.72).toFixed(1)}" fill="${color}" opacity="0.92" transform="rotate(${(random() * 180).toFixed(1)} ${x.toFixed(1)} ${y.toFixed(1)})"/>`
    );
  }
  return dots.join('');
}

function bowl(seed, colors) {
  return `
    <ellipse cx="400" cy="392" rx="196" ry="58" fill="#fffdf8" opacity="0.95"/>
    <ellipse cx="400" cy="392" rx="176" ry="47" fill="${colors[1]}" opacity="0.35"/>
    ${grains(seed, 46, 400, 388, 158, 38, colors)}
    <path d="M204 392h392c-16 132-96 208-196 208s-180-76-196-208Z" fill="url(#body)" />
    <path d="M204 392h392c-4 34-14 64-28 90H232c-14-26-24-56-28-90Z" fill="#ffffff" opacity="0.16"/>`;
}

function jar(seed, colors) {
  return `
    <rect x="286" y="300" width="228" height="330" rx="34" fill="url(#body)"/>
    <rect x="286" y="300" width="228" height="330" rx="34" fill="#ffffff" opacity="0.12"/>
    <rect x="272" y="252" width="256" height="66" rx="22" fill="${colors[0]}"/>
    <rect x="300" y="392" width="200" height="150" rx="18" fill="#fffdf8" opacity="0.94"/>
    ${grains(seed, 26, 400, 466, 78, 52, colors)}
    <rect x="286" y="300" width="228" height="330" rx="34" fill="none" stroke="#ffffff" stroke-opacity="0.5" stroke-width="4"/>`;
}

function pouch(seed, colors) {
  return `
    <path d="M256 300h288l24 300a36 36 0 0 1-36 40H268a36 36 0 0 1-36-40Z" fill="url(#body)"/>
    <path d="M256 300h288l6 76H250Z" fill="${colors[0]}" opacity="0.85"/>
    <rect x="292" y="404" width="216" height="150" rx="20" fill="#fffdf8" opacity="0.94"/>
    ${grains(seed, 20, 400, 478, 84, 46, colors)}
    <rect x="330" y="272" width="140" height="20" rx="10" fill="${colors[1]}" opacity="0.9"/>`;
}

const shapes = { bowl, jar, pouch };

function gradientDefs(colors) {
  return `
  <linearGradient id="body" x1="0" y1="0" x2="0.6" y2="1">
    <stop offset="0" stop-color="${colors[1]}"/>
    <stop offset="1" stop-color="${colors[0]}"/>
  </linearGradient>
  <linearGradient id="bg" x1="0" y1="0" x2="1" y2="1">
    <stop offset="0" stop-color="#fdf8ee"/>
    <stop offset="1" stop-color="#f1e6d2"/>
  </linearGradient>
  <radialGradient id="glow" cx="50%" cy="38%" r="58%">
    <stop offset="0" stop-color="#ffffff" stop-opacity="0.9"/>
    <stop offset="1" stop-color="#ffffff" stop-opacity="0"/>
  </radialGradient>`;
}

function escapeXml(value) {
  return value.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
}

function productSvg(seed, title, palette, shape, subtitle = 'حبوبات و خواربار تازه') {
  const colors = palettes[palette];
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 800 800" width="800" height="800" role="img" aria-label="${escapeXml(title)}">
  <title>${escapeXml(title)}</title>
  <defs>${gradientDefs(colors)}</defs>
  <rect width="800" height="800" fill="url(#bg)"/>
  <circle cx="400" cy="330" r="270" fill="url(#glow)"/>
  ${shapes[shape](seed, colors)}
  <text x="400" y="716" text-anchor="middle" font-family="${font}" font-size="42" font-weight="700" fill="${ink}" direction="rtl">${escapeXml(title)}</text>
  <text x="400" y="762" text-anchor="middle" font-family="${font}" font-size="24" fill="${muted}" direction="rtl">${escapeXml(subtitle)}</text>
</svg>
`;
}

function categorySvg(seed, title, palette) {
  const colors = palettes[palette];
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 400 400" width="400" height="400" role="img" aria-label="${escapeXml(title)}">
  <title>${escapeXml(title)}</title>
  <defs>${gradientDefs(colors)}</defs>
  <rect width="400" height="400" rx="72" fill="url(#bg)"/>
  <circle cx="200" cy="176" r="140" fill="url(#glow)"/>
  <g transform="translate(200 128) scale(0.58) translate(-400 -392)">${shapes.bowl(seed, colors)}</g>
  <text x="200" y="352" text-anchor="middle" font-family="${font}" font-size="34" font-weight="700" fill="${ink}" direction="rtl">${escapeXml(title)}</text>
</svg>
`;
}

function storyCoverSvg(seed, title, palette) {
  const colors = palettes[palette];
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 720 1280" width="720" height="1280" role="img" aria-label="${escapeXml(title)}">
  <title>${escapeXml(title)}</title>
  <defs>${gradientDefs(colors)}</defs>
  <rect width="720" height="1280" fill="url(#bg)"/>
  <circle cx="360" cy="470" r="330" fill="url(#glow)"/>
  <g transform="translate(-40 90)">${shapes.bowl(seed, colors)}</g>
  <rect x="60" y="960" width="600" height="220" rx="36" fill="#fffdf8" opacity="0.92"/>
  <text x="360" y="1040" text-anchor="middle" font-family="${font}" font-size="46" font-weight="700" fill="${ink}" direction="rtl">${escapeXml(title)}</text>
  <text x="360" y="1100" text-anchor="middle" font-family="${font}" font-size="28" fill="${muted}" direction="rtl">داستان آشپزی گام‌به‌گام</text>
  <text x="360" y="1150" text-anchor="middle" font-family="${font}" font-size="24" fill="${brand}" direction="rtl">مواد اولیه را یک‌جا بخرید</text>
</svg>
`;
}

function storyFrameSvg(seed, step, title, caption, palette) {
  const colors = palettes[palette];
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 720 1280" width="720" height="1280" role="img" aria-label="${escapeXml(`${title} - ${caption}`)}">
  <title>${escapeXml(title)}</title>
  <defs>${gradientDefs(colors)}</defs>
  <rect width="720" height="1280" fill="url(#bg)"/>
  <circle cx="360" cy="520" r="340" fill="url(#glow)"/>
  <g transform="translate(-40 140)">${shapes.bowl(seed, colors)}</g>
  <circle cx="96" cy="96" r="46" fill="${brand}"/>
  <text x="96" y="114" text-anchor="middle" font-family="${font}" font-size="44" font-weight="700" fill="#fff">${step}</text>
  <rect x="48" y="900" width="624" height="300" rx="40" fill="#fffdf8" opacity="0.94"/>
  <text x="360" y="990" text-anchor="middle" font-family="${font}" font-size="50" font-weight="700" fill="${ink}" direction="rtl">${escapeXml(title)}</text>
  <text x="360" y="1060" text-anchor="middle" font-family="${font}" font-size="30" fill="${muted}" direction="rtl">${escapeXml(caption)}</text>
  <text x="360" y="1130" text-anchor="middle" font-family="${font}" font-size="26" fill="${brand}" direction="rtl">برای دیدن مرحلهٔ بعد ضربه بزنید</text>
</svg>
`;
}

const categories = [
  ['khavar-o-bar', 'خوار و بار', 'rice'],
  ['hobubat', 'حبوبات', 'legume'],
  ['berenj-va-ghalat', 'برنج و غلات', 'rice'],
  ['roghan-rob-konserv', 'روغن، رب و کنسرو', 'oil'],
  ['ghand-shekar-chai', 'قند، شکر و چای', 'tea'],
  ['sabzi-khoshk-reshte', 'سبزی خشک و رشته آشی', 'package'],
  ['khoshkbar', 'خشکبار', 'nut'],
  ['ajil-va-maghzha', 'آجیل و مغزها', 'nut'],
  ['keshmesh-va-mive-khoshk', 'کشمش و میوه خشک', 'dried'],
  ['khorma-va-toot', 'خرما و توت', 'dried'],
  ['advieh-jat', 'ادویه‌جات', 'spice'],
  ['zaferan', 'زعفران و رنگ‌دهنده', 'saffron'],
  ['advieh-haye-pokht', 'ادویه‌های پخت', 'spice'],
  ['namak-va-felfel', 'نمک، فلفل و سماق', 'salt'],
  ['package-pokht', 'پکیج‌های مواد اولیه پخت', 'package'],
  ['package-khoresh', 'پکیج خورش', 'package'],
  ['package-ash', 'پکیج آش و سوپ', 'package'],
  ['package-polo', 'پکیج پلو', 'package']
];

const products = [
  ['lentil', 'عدس درشت ممتاز', 'legume', 'bowl'],
  ['chickpea', 'نخود زرد درشت', 'legume', 'bowl'],
  ['pinto-bean', 'لوبیا چیتی', 'legume', 'bowl'],
  ['red-bean', 'لوبیا قرمز راش', 'legume', 'bowl'],
  ['split-pea', 'لپه نخود', 'legume', 'bowl'],
  ['mung-bean', 'ماش سبز', 'legume', 'bowl'],
  ['hashemi-rice', 'برنج ایرانی هاشمی', 'rice', 'bowl'],
  ['pakistani-rice', 'برنج پاکستانی دانه‌بلند', 'rice', 'bowl'],
  ['bulgur', 'بلغور گندم', 'rice', 'bowl'],
  ['oat-flakes', 'جو پرک', 'rice', 'bowl'],
  ['tomato-paste', 'رب گوجه‌فرنگی ۸۰۰ گرمی', 'package', 'jar'],
  ['sunflower-oil', 'روغن مایع آفتابگردان ۱.۸ لیتری', 'oil', 'jar'],
  ['canned-beans', 'کنسرو لوبیا چیتی', 'package', 'jar'],
  ['sugar', 'شکر سفید', 'salt', 'bowl'],
  ['sugar-cubes', 'قند شکسته', 'salt', 'bowl'],
  ['black-tea', 'چای سیاه قلم', 'tea', 'pouch'],
  ['ghormeh-herbs', 'سبزی خشک قورمه‌سبزی', 'package', 'pouch'],
  ['ash-herbs', 'سبزی خشک آش', 'package', 'pouch'],
  ['ash-noodle', 'رشته آشی', 'rice', 'pouch'],
  ['kashk', 'کشک مایع', 'dairy', 'jar'],
  ['mixed-nuts', 'آجیل مخلوط شب یلدا', 'nut', 'bowl'],
  ['almond', 'بادام درخشان', 'nut', 'bowl'],
  ['pistachio', 'پسته احمدآقایی', 'nut', 'bowl'],
  ['walnut', 'گردوی تازه', 'nut', 'bowl'],
  ['peanut', 'بادام‌زمینی شور', 'nut', 'bowl'],
  ['raisin', 'کشمش پلویی', 'dried', 'bowl'],
  ['dried-fig', 'انجیر خشک', 'dried', 'bowl'],
  ['dried-plum', 'آلو بخارا', 'dried', 'bowl'],
  ['dried-apricot', 'برگه زردآلو', 'dried', 'bowl'],
  ['barberry', 'زرشک پفکی', 'dried', 'bowl'],
  ['mazafati-date', 'خرمای مضافتی بم', 'dried', 'bowl'],
  ['dried-mulberry', 'توت خشک', 'dried', 'bowl'],
  ['saffron', 'زعفران سرگل', 'saffron', 'jar'],
  ['turmeric', 'زردچوبه', 'spice', 'jar'],
  ['cinnamon', 'دارچین', 'spice', 'jar'],
  ['cumin', 'زیره سبز', 'spice', 'jar'],
  ['angelica', 'گلپر', 'spice', 'jar'],
  ['black-pepper', 'فلفل سیاه', 'spice', 'jar'],
  ['sumac', 'سماق', 'spice', 'jar'],
  ['sea-salt', 'نمک دریا', 'salt', 'jar'],
  ['bundle-ghormeh', 'پکیج قورمه‌سبزی', 'package', 'pouch'],
  ['bundle-ash', 'پکیج آش رشته', 'package', 'pouch'],
  ['bundle-gheymeh', 'پکیج قیمه', 'package', 'pouch'],
  ['bundle-zereshk-polo', 'پکیج زرشک پلو با مرغ', 'package', 'pouch']
];

const stories = [
  {
    slug: 'ghormeh-sabzi',
    title: 'قورمه‌سبزی جاافتاده',
    palette: 'package',
    frames: [
      ['سبزی را بشویید', 'سبزی خشک قورمه‌سبزی را ۱۰ دقیقه در آب ولرم خیس کنید.'],
      ['حبوبات را آماده کنید', 'لوبیا قرمز و لپه را از شب قبل خیس کنید تا نفخ آن گرفته شود.'],
      ['پیاز و گوشت', 'پیاز را طلایی کنید و گوشت را با زردچوبه تفت دهید.'],
      ['رب و لیمو', 'رب را جدا تفت دهید و با لیمو عمانی به قابلمه برگردانید.'],
      ['دم کشیدن', 'دو ساعت با حرارت کم بپزید تا روغن روی خورش بیفتد.']
    ]
  },
  {
    slug: 'ash-reshte',
    title: 'آش رشته غلیظ',
    palette: 'legume',
    frames: [
      ['حبوبات آش', 'نخود، لوبیا و لپه را جدا بپزید تا لعاب آش یکدست شود.'],
      ['سبزی آش', 'سبزی خشک آش را در آب جوش بریزید و کف آن را بگیرید.'],
      ['رشته آشی', 'رشته را در آب جدا بجوشانید تا آش شور و چسبنده نشود.'],
      ['کشک و پیاز داغ', 'کشک را با پیاز داغ و نعناع داغ روی آش بریزید.']
    ]
  },
  {
    slug: 'gheymeh-majlesi',
    title: 'قیمه مجلسی',
    palette: 'spice',
    frames: [
      ['لپه طلایی', 'لپه را در روغن کم‌حرارت تفت دهید تا بوی خامی بگیرد.'],
      ['گوشت و پیاز', 'گوشت خورشی را با پیاز و زردچوبه تفت دهید.'],
      ['رب و ادویه', 'رب و فلفل سیاه را اضافه کنید و چند دقیقه تفت دهید.'],
      ['سیب‌زمینی سرخ‌شده', 'سیب‌زمینی خلالی را جدا سرخ کنید و روی قیمه بگذارید.']
    ]
  },
  {
    slug: 'zereshk-polo',
    title: 'زرشک پلو با مرغ',
    palette: 'saffron',
    frames: [
      ['برنج را خیس کنید', 'برنج هاشمی را دو ساعت خیس کنید تا دانه‌ها بلند بمانند.'],
      ['زعفران دم‌کرده', 'زعفران سرگل را در آب گرم دم کنید و روی برنج بدهید.'],
      ['زرشک پفکی', 'زرشک را با کره و کمی شکر چند ثانیه تفت دهید.'],
      ['دم کشیدن', 'با حرارت کم و پارچهٔ تمیز برنج را دم کنید.']
    ]
  }
];

let count = 0;
const write = (name, content) => {
  writeFileSync(join(outputDir, name), content, 'utf8');
  count += 1;
};

categories.forEach(([key, title, palette], index) => {
  write(`category-${key}.svg`, categorySvg(index + 11, title, palette));
});

products.forEach(([key, title, palette, shape], index) => {
  write(`product-${key}.svg`, productSvg(index + 101, title, palette, shape));
});

stories.forEach((story, index) => {
  write(`story-${story.slug}-cover.svg`, storyCoverSvg(index + 501, story.title, story.palette));
  story.frames.forEach(([title, caption], frameIndex) => {
    write(
      `story-${story.slug}-${frameIndex + 1}.svg`,
      storyFrameSvg(index * 37 + frameIndex + 701, frameIndex + 1, title, caption, story.palette)
    );
  });
});

console.log(`Generated ${count} seed images in ${outputDir}`);
