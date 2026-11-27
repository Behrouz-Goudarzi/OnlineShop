import type { Product, PublicSiteSettings, StoryDetail } from '../api/types';
import { absoluteUrl, mediaUrl, SITE, schemaMoney } from './site';

type Json = Record<string, unknown>;

export interface Crumb {
  name: string;
  path: string;
}

/** Organization + WebSite, rendered once in index.html and again after hydration with live settings. */
export function siteGraph(settings: PublicSiteSettings | null = null): Json {
  const socialProfiles = [settings?.instagramUrl, settings?.telegramUrl, ...SITE.socialProfiles]
    .filter((value): value is string => Boolean(value && value.trim()));
  return {
    '@context': 'https://schema.org',
    '@graph': [
      {
        '@type': 'Organization',
        '@id': `${absoluteUrl('/')}#organization`,
        name: settings?.siteName || SITE.name,
        legalName: settings?.siteName || SITE.legalName,
        url: absoluteUrl('/'),
        logo: { '@type': 'ImageObject', url: mediaUrl(settings?.logoUrl) || absoluteUrl(SITE.logo), width: 512, height: 512 },
        image: mediaUrl(settings?.openGraphImageUrl) || absoluteUrl(SITE.ogImage),
        ...(socialProfiles.length > 0 ? { sameAs: socialProfiles } : {}),
        ...(settings?.address ? { address: { '@type': 'PostalAddress', streetAddress: settings.address, addressCountry: 'IR' } } : {}),
        ...(settings?.supportPhone || settings?.supportEmail
          ? {
              contactPoint: {
                '@type': 'ContactPoint',
                contactType: 'customer service',
                ...(settings?.supportPhone ? { telephone: settings.supportPhone } : {}),
                ...(settings?.supportEmail ? { email: settings.supportEmail } : {}),
                availableLanguage: ['fa']
              }
            }
          : {})
      },
      {
        '@type': 'WebSite',
        '@id': `${absoluteUrl('/')}#website`,
        url: absoluteUrl('/'),
        name: settings?.siteName || SITE.name,
        inLanguage: SITE.language,
        publisher: { '@id': `${absoluteUrl('/')}#organization` },
        potentialAction: {
          '@type': 'SearchAction',
          target: { '@type': 'EntryPoint', urlTemplate: `${absoluteUrl('/search')}?q={search_term_string}` },
          'query-input': 'required name=search_term_string'
        }
      }
    ]
  };
}

export function breadcrumbSchema(items: Crumb[]): Json {
  return {
    '@context': 'https://schema.org',
    '@type': 'BreadcrumbList',
    itemListElement: items.map((item, index) => ({
      '@type': 'ListItem',
      position: index + 1,
      name: item.name,
      item: absoluteUrl(item.path)
    }))
  };
}

/** Product + Offer. Only facts the API returns are published; ratings stay out until real reviews exist. */
export function productSchema(product: Product, options: { path: string; categoryName?: string | null }): Json {
  const money = schemaMoney(product.price, product.currency);
  const policy = product.quantityPolicy;

  return {
    '@context': 'https://schema.org',
    '@type': 'Product',
    '@id': `${absoluteUrl(options.path)}#product`,
    name: product.name,
    description: product.description,
    sku: product.id,
    productID: product.id,
    image: mediaUrl(product.imageUrl) ? [mediaUrl(product.imageUrl)!] : [absoluteUrl(SITE.ogImage)],
    ...(options.categoryName ? { category: options.categoryName } : {}),
    brand: { '@type': 'Brand', name: SITE.name },
    ...(policy
      ? {
          additionalProperty: [
            {
              '@type': 'PropertyValue',
              name: 'حداقل سفارش',
              value: policy.byWeight ? `${policy.minimumQuantity} گرم` : `${policy.minimumQuantity} ${product.unit}`,
              unitText: policy.byWeight ? 'گرم' : product.unit
            },
            {
              '@type': 'PropertyValue',
              name: 'گام افزایش',
              value: policy.byWeight ? `${policy.step} گرم` : `${policy.step} ${product.unit}`,
              unitText: policy.byWeight ? 'گرم' : product.unit
            }
          ]
        }
      : {}),
    offers: {
      '@type': 'Offer',
      '@id': `${absoluteUrl(options.path)}#offer`,
      url: absoluteUrl(options.path),
      price: money.price,
      priceCurrency: money.priceCurrency,
      priceValidUntil: new Date(Date.now() + 30 * 24 * 60 * 60 * 1000).toISOString().slice(0, 10),
      availability: product.available ? 'https://schema.org/InStock' : 'https://schema.org/OutOfStock',
      itemCondition: 'https://schema.org/NewCondition',
      seller: { '@id': `${absoluteUrl('/')}#organization` }
    }
  };
}

export function itemListSchema(products: Product[], options: { name: string; path: string }): Json {
  return {
    '@context': 'https://schema.org',
    '@type': 'ItemList',
    name: options.name,
    url: absoluteUrl(options.path),
    numberOfItems: products.length,
    itemListElement: products.map((product, index) => ({
      '@type': 'ListItem',
      position: index + 1,
      url: absoluteUrl(`/products/${encodeURIComponent(product.id)}`),
      name: product.name
    }))
  };
}

export function collectionPageSchema(options: { name: string; description: string; path: string }): Json {
  return {
    '@context': 'https://schema.org',
    '@type': 'CollectionPage',
    name: options.name,
    description: options.description,
    url: absoluteUrl(options.path),
    inLanguage: SITE.language,
    isPartOf: { '@id': `${absoluteUrl('/')}#website` }
  };
}

export function faqSchema(pairs: { question: string; answer: string }[]): Json {
  return {
    '@context': 'https://schema.org',
    '@type': 'FAQPage',
    mainEntity: pairs.map((pair) => ({
      '@type': 'Question',
      name: pair.question,
      acceptedAnswer: { '@type': 'Answer', text: pair.answer }
    }))
  };
}

export function articleSchema(page: { title: string; summary?: string | null; path: string; image?: string | null }): Json {
  return {
    '@context': 'https://schema.org',
    '@type': 'Article',
    headline: page.title,
    description: page.summary ?? undefined,
    mainEntityOfPage: absoluteUrl(page.path),
    image: mediaUrl(page.image) ? [mediaUrl(page.image)!] : [absoluteUrl(SITE.ogImage)],
    inLanguage: SITE.language,
    author: { '@id': `${absoluteUrl('/')}#organization` },
    publisher: { '@id': `${absoluteUrl('/')}#organization` }
  };
}

/**
 * A cooking story is a real Recipe: frames become HowToStep entries and the recommended
 * package becomes the ingredient list. That is the shape answer engines quote.
 */
export function recipeSchema(story: StoryDetail, products: Product[]): Json {
  const steps = story.slides
    .filter((slide) => slide.caption?.trim())
    .map((slide, index) => ({
      '@type': 'HowToStep',
      position: index + 1,
      name: slide.caption!.trim().slice(0, 90),
      text: slide.caption!.trim(),
      ...(slide.kind === 'Image' ? { image: mediaUrl(slide.mediaUrl) } : {})
    }));

  const videoSlide = story.slides.find((slide) => slide.kind === 'Video');

  return {
    '@context': 'https://schema.org',
    '@type': 'Recipe',
    '@id': `${absoluteUrl(`/stories/${encodeURIComponent(story.slug)}`)}#recipe`,
    name: story.title,
    description: story.summary ?? `${story.title} — دستور پخت گام‌به‌گام با مواد اولیهٔ فروشگاه.`,
    image: mediaUrl(story.coverImageUrl) ? [mediaUrl(story.coverImageUrl)!] : [absoluteUrl(SITE.ogImage)],
    ...(videoSlide
      ? {
          video: {
            '@type': 'VideoObject',
            name: story.title,
            contentUrl: mediaUrl(videoSlide.mediaUrl),
            thumbnailUrl: mediaUrl(story.coverImageUrl) ?? absoluteUrl(SITE.ogImage),
            uploadDate: new Date().toISOString()
          }
        }
      : {}),
    author: { '@id': `${absoluteUrl('/')}#organization` },
    inLanguage: SITE.language,
    ...(products.length > 0 ? { recipeIngredient: products.map((product) => product.name) } : {}),
    recipeInstructions: steps.length > 0 ? steps : [{ '@type': 'HowToStep', position: 1, text: story.title }]
  };
}
