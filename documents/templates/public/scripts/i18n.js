const resourceStateText = document.getElementById('resource-state').textContent;
const resourceState = JSON.parse(resourceStateText);

function hashString(text) {
    let hash = 2166136261;
    for (let i = 0; i < text.length; i++) hash = Math.imul(hash ^ text.charCodeAt(i), 16777619);
    return (hash >>> 0).toString(36);
}

export const cacheVersion = `${resourceStateText.length.toString(36)}-${hashString(resourceStateText)}`;
export const siteRoot = new URL(document.querySelector('meta[name="site:root"]').content || './', location.href);
export const sourceLanguage = resourceState.sourceLanguage;
export const edition = { code: sourceLanguage };

const languages = resourceState.languages;
const preferenceKey = 'zenith-language:' + siteRoot.pathname;
const resourceAttributes = { label: 'aria-label', title: 'title', placeholder: 'placeholder', alt: 'alt' };
let strings = resourceState.strings;

export const getStrings = () => strings;
const has = (dictionary, key) => Object.prototype.hasOwnProperty.call(dictionary, key);

function parseParts(value) {
    const result = [];
    let offset = 0;
    for (const match of value.matchAll(/\{([a-zA-Z][a-zA-Z0-9]*)\}/g)) {
        if (match.index > offset) result.push({ text: value.slice(offset, match.index) });
        result.push({ slot: match[1] });
        offset = match.index + match[0].length;
    }
    if (offset < value.length) result.push({ text: value.slice(offset) });
    return result;
}

export function t(key, values = {}) {
    if (!has(strings, key)) throw new Error(`Missing text resource: ${key}`);
    return parseParts(strings[key]).map(part => {
        if (part.text !== undefined) return part.text;
        if (!has(values, part.slot)) throw new Error(`Missing resource placeholder: ${part.slot}`);
        return values[part.slot];
    }).join('');
}

function matchLanguage(code) {
    if (!code) return;
    const exact = languages.find(language => language.code.toLowerCase() === code.toLowerCase());
    if (exact) return exact.code;
    let locale;
    try { locale = new Intl.Locale(code); } catch { return; }
    return languages.find(language => language.code.split('-')[0] === locale.language)?.code;
}

function preferredLanguage() {
    const requested = new URL(location.href).searchParams.get('lang');
    if (requested !== null) return matchLanguage(requested) || sourceLanguage;
    let saved = null;
    try { saved = localStorage.getItem(preferenceKey); } catch { /* Storage optional. */ }
    return [saved, ...navigator.languages].map(matchLanguage).find(Boolean) || sourceLanguage;
}

export function pageUrl(path) {
    const url = new URL(path, siteRoot);
    const keepLang = edition.code !== sourceLanguage || new URL(location.href).searchParams.has('lang');
    if (keepLang && url.origin === siteRoot.origin && url.pathname.startsWith(siteRoot.pathname) && (url.pathname.endsWith('.html') || url.pathname.endsWith('/'))) {
        url.searchParams.set('lang', edition.code);
    }
    return url.href;
}

function bindElement(element) {
    const key = element.dataset.resource;
    if (!has(strings, key)) return;
    const template = element.dataset.resourceSlots ? document.getElementById(element.dataset.resourceSlots) : null;
    const slots = new Map();
    for (const slot of template?.content.children || []) {
        const fragment = document.createDocumentFragment();
        fragment.append(...[...slot.childNodes].map(child => child.cloneNode(true)));
        for (const nested of fragment.querySelectorAll('[data-resource]')) {
            if (fragment.contains(nested)) bindElement(nested);
        }
        slots.set(slot.dataset.slot, fragment);
    }
    const content = document.createDocumentFragment();
    for (const part of parseParts(strings[key])) {
        if (part.text !== undefined) content.append(document.createTextNode(part.text));
        else if (slots.has(part.slot)) content.append(slots.get(part.slot).cloneNode(true));
    }
    element.replaceChildren(content);
}

function applyResources(code) {
    document.documentElement.lang = code;
    if (code !== sourceLanguage) {
        for (const element of document.querySelectorAll('[data-resource]')) {
            if (element.isConnected) bindElement(element);
        }
        for (const [attribute, target] of Object.entries(resourceAttributes)) {
            for (const element of document.querySelectorAll(`[data-resource-${attribute}]`)) {
                const key = element.getAttribute(`data-resource-${attribute}`);
                if (has(strings, key)) element.setAttribute(target, t(key));
            }
        }
        const title = document.querySelector('meta[name="resource:title"]')?.content;
        if (title && has(strings, title)) document.title = `${t(title)} | Zenith.NET`;
        const description = document.querySelector('meta[name="resource:description"]')?.content;
        const descMeta = description && has(strings, description) ? document.querySelector('meta[name="description"]') : null;
        if (descMeta) descMeta.content = t(description);
    }
    for (const callout of document.querySelectorAll('article .geist-callout-warn')) {
        callout.dataset.asideLabel = t('ui.aside.warning');
    }
}

function initializeLanguageMenu() {
    const menu = document.getElementById('language-menu');
    if (!menu) return;
    const update = () => {
        for (const link of menu.querySelectorAll('a[data-language-code]')) {
            const url = new URL(location.href);
            url.searchParams.set('lang', link.dataset.languageCode);
            link.href = url.href;
            if (link.dataset.languageCode === edition.code) link.setAttribute('aria-current', 'true');
            else link.removeAttribute('aria-current');
        }
    };
    update();
    menu.addEventListener('toggle', () => {
        if (!menu.open) return;
        document.dispatchEvent(new CustomEvent('zenith:close-popovers', { detail: { except: 'language-menu' } }));
        update();
    });
    menu.addEventListener('click', event => {
        const link = event.target.closest('a[data-language-code]');
        if (!link) return;
        try { localStorage.setItem(preferenceKey, link.dataset.languageCode); } catch { /* Storage optional. */ }
    });
    document.addEventListener('click', event => { if (!menu.contains(event.target)) menu.open = false; });
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape' && menu.open) {
            menu.open = false;
            menu.querySelector('summary')?.focus();
        }
    });
    return update;
}

export async function initializeI18n() {
    const updateMenu = initializeLanguageMenu();
    edition.code = preferredLanguage();
    if (edition.code !== sourceLanguage) {
        const storageKey = `zenith-i18n:${cacheVersion}:${edition.code}`;
        let cached = null;
        try {
            const raw = sessionStorage.getItem(storageKey);
            if (raw) cached = JSON.parse(raw);
        } catch { /* Storage optional. */ }

        if (cached && !Array.isArray(cached) && typeof cached === 'object') {
            strings = cached;
        } else {
            try {
                const response = await fetch(new URL(`locales/${edition.code}.json`, siteRoot), { signal: AbortSignal.timeout(8000) });
                if (!response.ok) throw new Error('Language resources unavailable');
                const dictionary = await response.json();
                if (!dictionary || Array.isArray(dictionary) || typeof dictionary !== 'object') throw new Error('Invalid dictionary');
                strings = dictionary;
                try { sessionStorage.setItem(storageKey, JSON.stringify(dictionary)); } catch { /* Storage optional. */ }
            } catch {
                edition.code = sourceLanguage;
            }
        }
    }
    applyResources(edition.code);
    if (location.hash) {
        requestAnimationFrame(() => {
            try {
                const id = decodeURIComponent(location.hash.slice(1));
                document.getElementById(id)?.scrollIntoView({ block: 'start', behavior: 'auto' });
            } catch { /* Ignore malformed hash. */ }
        });
    }
    const current = new URL(location.href);
    if (current.searchParams.has('lang') || edition.code !== sourceLanguage) {
        current.searchParams.set('lang', edition.code);
        history.replaceState(history.state, '', current);
    }
    updateMenu?.();
    for (const link of document.querySelectorAll('a[href]:not([href^="#"])')) {
        if (link.closest('#language-menu')) continue;
        link.href = pageUrl(link.href);
        const url = new URL(link.href);
        if (/^https?:$/.test(url.protocol) && url.origin !== location.origin) {
            link.target = '_blank';
            link.rel = 'noopener noreferrer';
        }
    }
}
