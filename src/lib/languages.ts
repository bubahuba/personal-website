/**
 * Page copy is English. Labels match PartnerCheck’s language menu.
 * Locales are BCP 47; tags are what Chrome’s Translator API accepts.
 * PartnerCheck uses `cz` and `ua` in its paths; the translator wants `cs` and `uk`.
 */
export const sourceLanguage = {
	label: 'EN',
	locale: 'en-US',
	tag: 'en'
} as const;

export const languages = [
	sourceLanguage,
	{ label: 'CZ', locale: 'cs-CZ', tag: 'cs' },
	{ label: 'SK', locale: 'sk-SK', tag: 'sk' },
	{ label: 'PL', locale: 'pl-PL', tag: 'pl' },
	{ label: 'HU', locale: 'hu-HU', tag: 'hu' },
	{ label: 'FR', locale: 'fr-FR', tag: 'fr' },
	{ label: 'IT', locale: 'it-IT', tag: 'it' },
	{ label: 'ES', locale: 'es-ES', tag: 'es' },
	{ label: 'JA', locale: 'ja-JP', tag: 'ja' },
	{ label: 'ZH', locale: 'zh-CN', tag: 'zh' },
	{ label: 'HI', locale: 'hi-IN', tag: 'hi' },
	{ label: 'NL', locale: 'nl-NL', tag: 'nl' },
	{ label: 'DE', locale: 'de-DE', tag: 'de' },
	{ label: 'PT', locale: 'pt-PT', tag: 'pt' },
	{ label: 'UA', locale: 'uk-UA', tag: 'uk' },
	{ label: 'AR', locale: 'ar', tag: 'ar' },
	{ label: 'HE', locale: 'he-IL', tag: 'he' }
] as const;

export type Language = (typeof languages)[number];

const rtlTags = new Set<string>(['ar', 'he']);

export function languageDirection(language: Language): 'ltr' | 'rtl' {
	return rtlTags.has(language.tag) ? 'rtl' : 'ltr';
}

/** Sync `<html lang>` and `dir` with the active page language. */
export function applyDocumentLanguage(language: Language) {
	if (typeof document === 'undefined') return;
	document.documentElement.lang = language.locale;
	document.documentElement.dir = languageDirection(language);
}

export function languageFromLocale(value: string | null | undefined): Language {
	if (!value) return sourceLanguage;
	const needle = value.toLowerCase();
	return languages.find((language) => language.locale.toLowerCase() === needle) ?? sourceLanguage;
}

type PageUrlLike = {
	searchParams: Pick<URLSearchParams, 'get'>;
};

/** Active UI language from the page URL; prerender/SSR defaults to English (`searchParams` is client-only). */
export function activePageLanguage(pageUrl: PageUrlLike, shallowUrl?: PageUrlLike | null): Language {
	if (typeof window === 'undefined') return sourceLanguage;
	const url = shallowUrl ?? pageUrl;
	return languageFromLocale(url.searchParams.get('lang'));
}

/** PartnerCheck haiku SVG filenames under `public/haiku/` (paths use `cz` and `ua`, not `cs` / `uk`). */
const partnerCheckHaikuLocales = new Set([
	'en',
	'cz',
	'sk',
	'pl',
	'hu',
	'fr',
	'it',
	'es',
	'ja',
	'zh',
	'hi',
	'nl',
	'de',
	'pt',
	'ua',
	'ar',
	'he'
]);

const partnerCheckHaikuLocaleByTag: Record<string, string> = {
	cs: 'cz',
	uk: 'ua'
};

export function partnerCheckHaikuLocaleFromTag(languageTag: string): string {
	const locale = partnerCheckHaikuLocaleByTag[languageTag] ?? languageTag;
	return partnerCheckHaikuLocales.has(locale) ? locale : 'en';
}

export function partnerCheckHaikuUrl(languageTag: string): string {
	const locale = partnerCheckHaikuLocaleFromTag(languageTag);
	return `https://partnercheck.huba.sk/haiku/haiku-${locale}.svg`;
}

export function resolveProjectImageSrc(
	projectSlug: string,
	src: string,
	languageTag: string
): string {
	if (projectSlug === 'partnercheck' && src.includes('/haiku/haiku-')) {
		return partnerCheckHaikuUrl(languageTag);
	}
	return src;
}
