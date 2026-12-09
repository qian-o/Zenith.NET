import { edition, getStrings, pageUrl, siteRoot, sourceLanguage, t } from './i18n.js';
import { closeContents, closeNavigation, isBackdropClick, isEditing, loadNavigation } from './shell.js';

const resultsPerPage = 30;
const excerptLength = 160;
const maxCurrentMemberHits = 12;
const guideGroupKeys = {
    'getting-started': 'guides.gettingStarted.title',
    core: 'guides.core.title',
    extensions: 'extensions.title',
    views: 'views.title'
};

function pageIdentity(href) {
    const url = new URL(href, location.href);
    url.pathname = url.pathname.replace(/\/$/, '/index.html');
    if (!url.searchParams.has('lang')) url.searchParams.set('lang', edition.code);
    url.searchParams.sort();
    url.hash = '';
    return url.href;
}

function pageTitles(items) {
    const titles = new Map([
        ['index.html', 'home.title'],
        ['samples/index.html', 'samples.title'],
        ['api/index.html', 'reference.title']
    ]);
    const visit = item => {
        const href = item.topicHref || item.href;
        if (href && item.resourceKey?.endsWith('.title')) titles.set(href, item.resourceKey);
        for (const child of item.items || []) visit(child);
    };
    items.forEach(visit);
    return titles;
}

async function loadPageCatalog() {
    const response = await fetch(new URL('index.json', siteRoot), { cache: 'no-cache' });
    if (!response.ok) throw new Error('Page index unavailable');
    const index = await response.json();
    return Object.keys(index).sort().map(key => index[key]);
}

export function initializeSearch() {
    const dialog = document.getElementById('search-dialog');
    const trigger = document.getElementById('search-open');
    if (!dialog || !trigger) return;

    const input = document.getElementById('site-search-input');
    const status = document.getElementById('search-status');
    const shortcuts = document.getElementById('search-shortcuts');
    const results = document.getElementById('site-search-results');
    const more = document.getElementById('search-more');
    const pendingQueries = [];
    const normalize = text => String(text || '').normalize('NFKD').replace(/\p{M}/gu, '').toLowerCase();

    const currentMembers = [...document.querySelectorAll('.api-reference > .api-group')].flatMap(section => {
        const groupName = section.querySelector('.api-group-heading h2')?.textContent.trim() || t('ui.navigation.api');
        return [...section.querySelectorAll('.api-member-heading h3[id], .api-enum-value h3[id]')].map(heading => {
            const name = heading.textContent.trim();
            const signature = heading.closest('.api-member')?.querySelector(':scope > pre > code')?.textContent?.replace(/\s+/g, ' ').trim() || '';
            return {
                id: heading.id,
                name,
                groupName,
                signature,
                searchText: normalize(`${groupName} ${name} ${signature}`)
            };
        });
    });

    const matchCurrentMembers = query => {
        if (!currentMembers.length) return [];
        const terms = normalize(query).split(/\s+/).filter(Boolean);
        if (!terms.length) return [];
        return currentMembers
            .filter(member => terms.every(term => member.searchText.includes(term)))
            .slice(0, maxCurrentMemberHits)
            .map(member => ({
                isCurrentMember: true,
                memberId: member.id,
                title: member.name,
                categoryLabel: member.groupName,
                summary: member.signature
            }));
    };

    let worker;
    let ready = false;
    let localEntries = [];
    let loadingCatalog = false;
    let hits = [];
    let shown = 0;
    let activeIndex = -1;

    const visibleItems = () => [...dialog.querySelectorAll('[data-search-item]')].filter(item => item.getClientRects().length);

    function setActive(index, scroll = true) {
        const items = visibleItems();
        if (!items.length) {
            activeIndex = -1;
            return;
        }
        activeIndex = ((index % items.length) + items.length) % items.length;
        items.forEach((item, idx) => item.classList.toggle('is-active', idx === activeIndex));
        if (scroll) items[activeIndex]?.scrollIntoView({ block: 'nearest' });
    }

    function runQuery() {
        const query = input.value.trim();
        results.replaceChildren();
        more.hidden = true;
        shortcuts.hidden = query !== '';
        if (!query) {
            status.hidden = true;
            status.textContent = '';
            setActive(0, false);
            return;
        }
        status.hidden = false;
        status.textContent = ready ? t('ui.search.pending') : t('ui.search.loading');
        if (!ready) return;
        if (edition.code !== sourceLanguage) {
            const normalizedQuery = normalize(query);
            const terms = normalizedQuery.split(/\s+/).filter(Boolean);
            const matches = localEntries
                .filter(item => terms.every(term => item.body.includes(term)))
                .map(item => {
                    let score = terms.filter(term => item.title.includes(term)).length;
                    if (item.title === normalizedQuery) score += 4;
                    else if (item.title.startsWith(normalizedQuery)) score += 2;
                    return { page: item.page, title: item.title, score };
                })
                .sort((a, b) => b.score - a.score || a.title.localeCompare(b.title, 'en', { sensitivity: 'base', numeric: true }))
                .map(item => item.page);
            showResults(query, matches);
            return;
        }
        const terms = query.split(/[\s\-.()]+/).filter(Boolean).map(term => '+' + term.replace(/[+\-:^~*\\]/g, '\\$&')).join(' ');
        if (!terms) return showResults(query, []);
        pendingQueries.push(query);
        worker.postMessage({ q: terms });
    }

    function showResults(query, matches) {
        hits = [...matchCurrentMembers(query), ...matches];
        shown = 0;
        results.replaceChildren();
        if (hits.length) {
            status.hidden = true;
            status.textContent = '';
        } else {
            status.hidden = false;
            status.textContent = t('ui.search.empty', { query });
        }
        appendResults();
        setActive(0, false);
    }

    function appendResults() {
        const fragment = document.createDocumentFragment();
        for (const hit of hits.slice(shown, shown + resultsPerPage)) {
            const item = document.createElement('li');
            const link = document.createElement('a');
            const heading = document.createElement('span');
            const title = document.createElement('strong');
            const category = document.createElement('small');
            link.setAttribute('data-search-item', '');
            heading.className = 'search-result-heading';

            if (hit.isCurrentMember) {
                link.href = '#' + encodeURIComponent(hit.memberId);
                link.dataset.memberTarget = hit.memberId;
                title.textContent = hit.title;
                category.textContent = hit.categoryLabel;
                heading.append(title, category);
                link.append(heading);
                if (hit.summary) {
                    const excerpt = document.createElement('p');
                    excerpt.textContent = hit.summary.length > excerptLength ? hit.summary.slice(0, excerptLength) + '…' : hit.summary;
                    link.append(excerpt);
                }
            } else {
                const path = hit.href;
                const apiResult = path.startsWith('api/');
                link.href = pageUrl(hit.href);
                title.textContent = hit.title.replace(/\s*\|\s*Zenith\.NET\s*$/, '');
                const segments = path.split('/');
                const categoryKey = path === 'index.html'
                    ? 'ui.navigation.home'
                    : segments[0] === 'samples'
                        ? 'samples.title'
                        : segments[0] === 'guides'
                            ? guideGroupKeys[segments[1]] || 'ui.navigation.guides'
                            : 'ui.navigation.guides';
                category.textContent = apiResult ? t('ui.navigation.api') : t(categoryKey);
                heading.append(title, category);
                link.append(heading);
                if (apiResult || hit.summary) {
                    const excerpt = document.createElement('p');
                    let text = apiResult
                        ? path === 'api/index.html' ? t('ui.api.browse') : decodeURIComponent(new URL(hit.href, siteRoot).pathname.split('/').pop()).replace(/\.html$/, '')
                        : hit.summary.replace(/\s+/g, ' ').trim();
                    if (text.startsWith(title.textContent)) text = text.slice(title.textContent.length).trim();
                    if (text) {
                        excerpt.textContent = text.length > excerptLength ? text.slice(0, excerptLength) + '…' : text;
                        link.append(excerpt);
                    }
                }
            }

            item.append(link);
            fragment.append(item);
        }
        shown = Math.min(shown + resultsPerPage, hits.length);
        results.append(fragment);
        more.hidden = shown === hits.length;
    }

    function showUnavailable() {
        results.replaceChildren();
        more.hidden = true;
        status.hidden = false;
        status.textContent = t('ui.search.unavailable');
        shortcuts.hidden = false;
        setActive(0, false);
    }

    function openSearch() {
        closeNavigation();
        closeContents();
        if (!dialog.open) dialog.showModal();
        input.focus();
        input.select();
        if (ready) return runQuery();
        if (!input.value.trim()) setActive(0, false);
        if (edition.code !== sourceLanguage) {
            if (loadingCatalog) return;
            loadingCatalog = true;
            Promise.all([loadPageCatalog(), loadNavigation()]).then(([index, navigation]) => {
                const titles = pageTitles(navigation);
                const strings = getStrings();
                localEntries = index.map(original => {
                    const key = titles.get(original.href);
                    if (!key) {
                        return {
                            page: original,
                            title: normalize(original.title.replace(/\s*\|\s*Zenith\.NET\s*$/, '')),
                            body: normalize(`${original.href} ${original.title} ${original.keywords || ''} ${original.summary || ''}`)
                        };
                    }
                    const prefix = key.slice(0, -'.title'.length);
                    const values = Object.entries(strings).filter(([k]) => k.startsWith(prefix + '.')).map(([, v]) => v);
                    const description = strings[prefix + '.description'] || strings[prefix + '.meta.description'];
                    const page = { ...original, title: t(key), summary: description && !description.includes('{') ? description : '' };
                    const body = `${values.join(' ')} ${original.href} ${original.keywords || ''} ${original.summary || ''}`;
                    return { page, title: normalize(page.title), body: normalize(body) };
                });
                ready = true;
                runQuery();
            }).catch(showUnavailable).finally(() => { loadingCatalog = false; });
            return;
        }
        if (worker) return;
        worker = new Worker(new URL('public/search-worker.min.js', siteRoot), { type: 'module' });
        worker.addEventListener('message', event => {
            if (event.data.e === 'index-ready') {
                ready = true;
                runQuery();
            } else if (event.data.e === 'query-ready') {
                const query = pendingQueries.shift();
                if (query === input.value.trim()) showResults(query, event.data.d);
            }
        });
        worker.addEventListener('error', () => {
            worker.terminate();
            worker = undefined;
            ready = false;
            pendingQueries.length = 0;
            showUnavailable();
        });
        worker.postMessage({ init: {} });
    }

    let restoreTriggerFocus = true;
    const closeSearch = (restoreFocus = true) => {
        if (!dialog.open) return;
        restoreTriggerFocus = restoreFocus;
        dialog.close();
    };

    const focusMemberById = id => {
        window.dispatchEvent(new CustomEvent('zenith:reveal-member', { detail: { id } }));
        const target = document.getElementById(id);
        if (target) {
            requestAnimationFrame(() => {
                target.tabIndex = -1;
                target.focus({ preventScroll: true });
                target.scrollIntoView({ block: 'start', behavior: 'auto' });
            });
        }
    };

    trigger.addEventListener('click', openSearch);
    input.addEventListener('input', runQuery);
    document.getElementById('search-close')?.addEventListener('click', closeSearch);
    dialog.addEventListener('close', () => {
        if (restoreTriggerFocus) trigger.focus({ preventScroll: true });
        restoreTriggerFocus = true;
    });
    dialog.addEventListener('cancel', event => {
        event.preventDefault();
        closeSearch();
    });
    dialog.addEventListener('pointermove', event => {
        const item = event.target.closest('[data-search-item]');
        if (!item) return;
        const idx = visibleItems().indexOf(item);
        if (idx >= 0 && idx !== activeIndex) setActive(idx, false);
    });
    dialog.addEventListener('keydown', event => {
        if (event.isComposing) return;
        if (event.key === 'Escape') {
            event.preventDefault();
            event.stopPropagation();
            closeSearch();
            return;
        }
        if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
            const items = visibleItems();
            if (!items.length) return;
            event.preventDefault();
            const delta = event.key === 'ArrowDown' ? 1 : -1;
            setActive(activeIndex < 0 ? 0 : activeIndex + delta, true);
        }
    }, { capture: true });
    dialog.addEventListener('click', event => {
        const link = event.target.closest('a[data-search-item]');
        if (link) {
            if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
            if (link.dataset.memberTarget) {
                event.preventDefault();
                const id = link.dataset.memberTarget;
                closeSearch(false);
                location.hash = '#' + encodeURIComponent(id);
                focusMemberById(id);
                return;
            }
            if (pageIdentity(link.href) !== pageIdentity(location.href)) return;
            event.preventDefault();
            const url = new URL(link.href);
            closeSearch(false);
            if (url.hash) {
                location.hash = url.hash;
                try { focusMemberById(decodeURIComponent(url.hash.slice(1))); } catch { /* Ignore malformed hash. */ }
            }
            return;
        }
        if (isBackdropClick(event, dialog)) closeSearch();
    });
    document.getElementById('site-search-form')?.addEventListener('submit', event => {
        event.preventDefault();
        const items = visibleItems();
        (items[activeIndex] || items[0])?.click();
    });
    more.addEventListener('click', () => {
        const next = shown;
        appendResults();
        setActive(next, true);
    });
    document.addEventListener('keydown', event => {
        if (event.isComposing || event.repeat) return;
        const command = (event.metaKey || event.ctrlKey) && event.key.toLowerCase() === 'k';
        const slash = event.key === '/' && !event.metaKey && !event.ctrlKey && !event.altKey && document.body.dataset.section !== 'api';
        if (command || (slash && !isEditing(event.target))) {
            event.preventDefault();
            if (dialog.open && command) closeSearch();
            else openSearch();
        }
    });
    window.addEventListener('pagehide', () => closeSearch(false));
}
