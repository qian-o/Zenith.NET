import { cacheVersion, pageUrl, siteRoot, t } from './i18n.js';

let drawerController = null;
const prefersReducedMotion = () => window.matchMedia('(prefers-reduced-motion: reduce)').matches;
const supportsHover = () => window.matchMedia('(hover: hover)').matches;
const compareNames = (a, b) => a.name.localeCompare(b.name, 'en', { sensitivity: 'base', numeric: true });
const navCacheKey = `zenith-toc:${cacheVersion}`;
const apiCacheKey = `zenith-api-toc:${cacheVersion}`;
const expandedKey = 'zenith-api-expanded';
const railPrevKey = 'zenith-rail-prev';

const svgTemplates = {
    search: '<svg class="geist-icon" width="13" height="13" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="7.25" cy="7.25" r="4.75"/><path d="m10.75 10.75 3 3"/></svg>',
    close: '<svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" aria-hidden="true"><path d="m4 4 8 8M12 4l-8 8"/></svg>',
    'chevron-right': '<svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m6 3.5 4.5 4.5L6 12.5"/></svg>',
    'chevron-down': '<svg class="geist-icon" width="12" height="12" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m3.5 6 4.5 4.5L12.5 6"/></svg>',
    'arrow-up-right': '<svg class="geist-icon" width="13" height="13" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4.5 11.5 11.5 4.5M5.75 4.5h5.75v5.75"/></svg>',
    'arrow-right': '<svg class="geist-icon" width="13" height="13" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M3.25 8h9.5M8.75 4l4 4-4 4"/></svg>'
};

export function svgIcon(name) {
    const template = document.createElement('template');
    template.innerHTML = svgTemplates[name] || '';
    return template.content.firstElementChild;
}

function readCachedJson(key) {
    try {
        const raw = sessionStorage.getItem(key);
        return raw ? JSON.parse(raw) : null;
    } catch {
        return null;
    }
}

function writeCachedJson(key, value) {
    try { sessionStorage.setItem(key, JSON.stringify(value)); } catch { /* Storage optional. */ }
}

export function isEditing(target) {
    return Boolean(target?.closest?.('input, textarea, select, [contenteditable]:not([contenteditable="false"])'));
}

export function closeNavigation(except = null) {
    if (except !== 'language-menu') document.getElementById('language-menu')?.removeAttribute('open');
    if (except !== 'outline') {
        for (const dropdown of document.querySelectorAll('.outline-dropdown.open')) {
            dropdown.classList.remove('open');
            dropdown.querySelector('.outline-trigger')?.setAttribute('aria-expanded', 'false');
            const menu = dropdown.querySelector('.outline-menu');
            if (menu) menu.inert = true;
        }
    }
}

export function closeContents() {
    drawerController?.close(false);
}

export function isBackdropClick(event, dialog) {
    if (event.target !== dialog) return false;
    const bounds = dialog.getBoundingClientRect();
    return event.clientX < bounds.left || event.clientX > bounds.right
        || event.clientY < bounds.top || event.clientY > bounds.bottom;
}

export function flashTarget(element) {
    if (!element) return;
    element.classList.remove('is-targeted');
    void element.offsetWidth;
    element.classList.add('is-targeted');
    clearTimeout(element._targetTimer);
    element._targetTimer = setTimeout(() => element.classList.remove('is-targeted'), 1200);
}

export function attachPillGlider(container, pillSelector = '.filter-pill') {
    if (!container) return null;
    const glider = document.createElement('span');
    glider.className = 'filter-pill-glider';
    glider.setAttribute('aria-hidden', 'true');
    container.prepend(glider);
    container.classList.add('has-pill-glider');

    const sync = (instant = false) => {
        const active = container.querySelector(`${pillSelector}.active`);
        if (!active) return;
        if (instant) container.classList.add('is-instant');
        container.style.setProperty('--pill-x', `${active.offsetLeft}px`);
        container.style.setProperty('--pill-y', `${active.offsetTop}px`);
        container.style.setProperty('--pill-w', `${active.offsetWidth}px`);
        container.style.setProperty('--pill-h', `${active.offsetHeight}px`);
        if (instant) {
            void container.offsetWidth;
            container.classList.remove('is-instant');
        }
    };

    sync(true);
    if ('ResizeObserver' in window) {
        const observer = new ResizeObserver(() => sync(true));
        observer.observe(container);
    }
    return { sync };
}

export function writeDotted(element, name) {
    name.split('.').forEach((part, index) => {
        if (index) element.append('.', document.createElement('wbr'));
        element.append(part);
    });
}

function appendBreakableName(element, text) {
    text.split(/(?<=[a-z])(?=[A-Z])|(?<=[0-9A-Z])(?=[A-Z][a-z])|(?<=\.)/).forEach((part, index) => {
        if (index) element.append(document.createElement('wbr'));
        element.append(part);
    });
}

function appendHighlightedName(element, text, rawQuery) {
    const query = rawQuery.trim();
    const index = query ? text.toLowerCase().indexOf(query.toLowerCase()) : -1;
    if (index < 0) {
        appendBreakableName(element, text);
        return;
    }
    if (index > 0) appendBreakableName(element, text.slice(0, index));
    const mark = document.createElement('mark');
    mark.className = 'nav-match';
    appendBreakableName(mark, text.slice(index, index + query.length));
    element.append(mark);
    if (index + query.length < text.length) appendBreakableName(element, text.slice(index + query.length));
}

function findRailLink(railList, target) {
    const link = target?.closest?.('a');
    return link && link.parentElement?.parentElement === railList ? link : null;
}

function attachRailTracker(railList, { groupKey = '' } = {}) {
    let currentActive = null;

    const setHover = (link, instant = false) => {
        if (!link) {
            railList.classList.remove('is-rail-hovering');
            return;
        }
        const height = link.offsetHeight;
        if (!height) return;
        const top = link.offsetTop;
        const entering = instant || !railList.classList.contains('is-rail-hovering');
        if (entering) railList.classList.add('is-rail-instant');
        railList.style.setProperty('--rail-hover-y', `${top}px`);
        railList.style.setProperty('--rail-hover-h', `${height}px`);
        if (entering) {
            void railList.offsetWidth;
            railList.classList.remove('is-rail-instant');
            railList.classList.add('is-rail-hovering');
        }
    };

    const setActive = (link, { allowCrossPageGlide = false, instant = false } = {}) => {
        currentActive = link || null;
        if (!link) {
            railList.classList.remove('has-active-rail');
            return;
        }
        const targetH = link.offsetHeight;
        if (!targetH) return;
        const targetY = link.offsetTop;

        if (allowCrossPageGlide && groupKey) {
            const prev = readCachedJson(railPrevKey);
            if (prev && prev.groupKey === groupKey) {
                try { sessionStorage.removeItem(railPrevKey); } catch { /* Storage optional. */ }
                if (Date.now() - prev.ts < 2000 && !prefersReducedMotion() && Math.abs(prev.y - targetY) > 1) {
                    railList.classList.add('is-rail-instant', 'has-active-rail');
                    railList.style.setProperty('--rail-active-y', `${prev.y}px`);
                    railList.style.setProperty('--rail-active-h', `${prev.h}px`);
                    void railList.offsetWidth;
                    railList.classList.remove('is-rail-instant');
                    requestAnimationFrame(() => {
                        railList.style.setProperty('--rail-active-y', `${targetY}px`);
                        railList.style.setProperty('--rail-active-h', `${targetH}px`);
                    });
                    return;
                }
            }
        }

        if (instant || !railList.classList.contains('has-active-rail')) {
            railList.classList.add('is-rail-instant', 'has-active-rail');
            railList.style.setProperty('--rail-active-y', `${targetY}px`);
            railList.style.setProperty('--rail-active-h', `${targetH}px`);
            void railList.offsetWidth;
            railList.classList.remove('is-rail-instant');
        } else {
            railList.style.setProperty('--rail-active-y', `${targetY}px`);
            railList.style.setProperty('--rail-active-h', `${targetH}px`);
        }
    };

    railList.addEventListener('pointerover', event => {
        if (!supportsHover()) return;
        const link = findRailLink(railList, event.target);
        if (link) setHover(link);
    });
    railList.addEventListener('pointerleave', () => railList.classList.remove('is-rail-hovering'));
    railList.addEventListener('focusin', event => {
        const link = findRailLink(railList, event.target);
        if (link) setHover(link);
    });
    railList.addEventListener('focusout', event => {
        if (!railList.contains(event.relatedTarget)) railList.classList.remove('is-rail-hovering');
    });
    railList.addEventListener('click', event => {
        if (!groupKey || !currentActive || !currentActive.offsetHeight) return;
        const link = findRailLink(railList, event.target);
        if (link) {
            writeCachedJson(railPrevKey, {
                groupKey,
                y: currentActive.offsetTop,
                h: currentActive.offsetHeight,
                ts: Date.now()
            });
        }
    });

    if ('ResizeObserver' in window) {
        const observer = new ResizeObserver(() => {
            if (currentActive?.offsetHeight) setActive(currentActive, { instant: true });
        });
        observer.observe(railList);
    }

    return {
        setHover,
        clearHover: () => setHover(null),
        setActive,
        sync: () => {
            if (currentActive) setActive(currentActive, { instant: true });
        }
    };
}

function normalizeApiNamespaces(rawItems, tocUrl) {
    const readNode = node => ({
        name: String(node.name || '').trim(),
        href: pageUrl(new URL(node.topicHref || node.href, tocUrl).href)
    });
    const rank = name => name === 'Zenith.NET' ? 0 : 1;
    return (rawItems || [])
        .filter(item => item.name === 'Zenith.NET' || item.name?.startsWith('Zenith.NET.'))
        .map(item => ({
            ...readNode(item),
            types: (item.items || []).map(readNode).sort(compareNames)
        }))
        .sort((a, b) => rank(a.name) - rank(b.name) || compareNames(a, b));
}

function getCachedNavigation() {
    const cached = readCachedJson(navCacheKey);
    return Array.isArray(cached) ? cached : null;
}

export function getCachedApiNavigation() {
    const cached = readCachedJson(apiCacheKey);
    if (!Array.isArray(cached)) return null;
    const tocUrl = new URL('api/toc.json', siteRoot);
    return normalizeApiNamespaces(cached, tocUrl);
}

let navigationPromise;
export function loadNavigation() {
    const cached = getCachedNavigation();
    if (cached) return Promise.resolve(cached);
    return navigationPromise ??= fetch(new URL('toc.json', siteRoot))
        .then(response => {
            if (!response.ok) throw new Error('Navigation unavailable');
            return response.json();
        })
        .then(model => {
            const items = model.items || [];
            writeCachedJson(navCacheKey, items);
            return items;
        })
        .catch(error => {
            navigationPromise = undefined;
            throw error;
        });
}

let apiNavigationPromise;
export function loadApiNavigation() {
    const cached = getCachedApiNavigation();
    if (cached) return Promise.resolve(cached);
    const tocUrl = new URL('api/toc.json', siteRoot);
    return apiNavigationPromise ??= fetch(tocUrl)
        .then(response => {
            if (!response.ok) throw new Error('API navigation unavailable');
            return response.json();
        })
        .then(model => {
            const items = model.items || [];
            writeCachedJson(apiCacheKey, items);
            return normalizeApiNamespaces(items, tocUrl);
        })
        .catch(error => {
            apiNavigationPromise = undefined;
            throw error;
        });
}

function lockMermaidHeights() {
    for (const pre of document.querySelectorAll('article pre.mermaid')) {
        if (!pre.querySelector('svg')) continue;
        pre.style.minHeight = `${pre.offsetHeight}px`;
        const release = () => {
            pre.style.minHeight = '';
            observer.disconnect();
            clearTimeout(timer);
        };
        const observer = new MutationObserver(() => {
            if (pre.querySelector('svg')) requestAnimationFrame(release);
        });
        observer.observe(pre, { childList: true });
        const timer = setTimeout(release, 360);
    }
}

function initializeThemeToggle(onThemeChange) {
    const button = document.getElementById('theme-toggle');
    const applyTheme = theme => {
        document.documentElement.setAttribute('data-theme', theme);
        document.documentElement.style.colorScheme = theme;
        button?.setAttribute('aria-pressed', String(theme === 'dark'));
    };

    const current = document.documentElement.getAttribute('data-theme') === 'dark' ? 'dark' : 'light';
    button?.setAttribute('aria-pressed', String(current === 'dark'));

    button?.addEventListener('click', () => {
        const next = document.documentElement.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
        try { localStorage.setItem('theme', next); } catch { /* Storage optional. */ }
        lockMermaidHeights();
        const runSwitch = () => {
            applyTheme(next);
            onThemeChange?.(next);
        };
        if (typeof document.startViewTransition === 'function' && !prefersReducedMotion()) {
            document.startViewTransition(runSwitch);
        } else {
            runSwitch();
        }
    });

    window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', event => {
        let stored = null;
        try { stored = localStorage.getItem('theme'); } catch { /* Storage optional. */ }
        if (!stored || stored === 'auto') {
            lockMermaidHeights();
            const next = event.matches ? 'dark' : 'light';
            applyTheme(next);
            onThemeChange?.(next);
        }
    });
}

function initializeChannelHover() {
    const nav = document.getElementById('primary-navigation');
    if (!nav || !supportsHover()) return;

    const pill = document.createElement('span');
    pill.className = 'channel-hover-pill';
    pill.setAttribute('aria-hidden', 'true');
    nav.prepend(pill);

    const moveTo = link => {
        const entering = !nav.classList.contains('is-hovering');
        if (entering) nav.classList.add('is-instant');
        nav.style.setProperty('--hover-x', `${link.offsetLeft}px`);
        nav.style.setProperty('--hover-w', `${link.offsetWidth}px`);
        if (entering) {
            void nav.offsetWidth;
            nav.classList.remove('is-instant');
            nav.classList.add('is-hovering');
        }
    };

    nav.addEventListener('pointerover', event => {
        const link = event.target.closest('.channel-link');
        if (link) moveTo(link);
    });
    nav.addEventListener('focusin', event => {
        const link = event.target.closest('.channel-link');
        if (link) moveTo(link);
    });
    nav.addEventListener('pointerleave', () => nav.classList.remove('is-hovering'));
    nav.addEventListener('focusout', event => {
        if (!nav.contains(event.relatedTarget)) nav.classList.remove('is-hovering');
    });
}

function initializeReadingProgress() {
    const bar = document.getElementById('reading-progress');
    if (!bar || document.body.dataset.layout !== 'split') return;

    let rafId = 0;
    const update = () => {
        rafId = 0;
        const scrollable = document.documentElement.scrollHeight - window.innerHeight;
        if (scrollable <= 320) {
            bar.classList.remove('is-active');
            bar.style.transform = 'scaleX(0)';
            return;
        }
        const progress = Math.min(1, Math.max(0, window.scrollY / scrollable));
        bar.style.transform = `scaleX(${progress.toFixed(4)})`;
        bar.classList.toggle('is-active', progress > 0.004);
    };

    const schedule = () => {
        if (!rafId) rafId = requestAnimationFrame(update);
    };

    window.addEventListener('scroll', schedule, { passive: true });
    window.addEventListener('resize', schedule, { passive: true });
    update();
}

function initializeTabsAndTables() {
    for (const table of document.querySelectorAll('article table')) {
        table.tabIndex = 0;
        if (!table.parentElement?.classList.contains('table-responsive')) {
            const wrapper = document.createElement('div');
            wrapper.className = 'table-responsive';
            table.parentElement.insertBefore(wrapper, table);
            wrapper.append(table);
        }
    }

    const groups = [...document.querySelectorAll('article .tabGroup')];
    if (!groups.length) return;

    const controllers = [];
    for (const group of groups) {
        const tablist = group.querySelector(':scope > ul[role="tablist"]');
        if (!tablist) continue;
        const tabs = [...tablist.querySelectorAll('a[role="tab"]')];
        const panels = [...group.querySelectorAll(':scope > section[role="tabpanel"]')];
        if (!tabs.length) continue;

        const syncGlider = (instant = false) => {
            const active = tabs.find(tab => tab.getAttribute('aria-selected') === 'true') || tabs[0];
            if (!active) return;
            if (instant) tablist.classList.add('is-instant');
            tablist.style.setProperty('--tab-glider-x', `${active.offsetLeft}px`);
            tablist.style.setProperty('--tab-glider-w', `${active.offsetWidth}px`);
            if (instant) {
                void tablist.offsetWidth;
                tablist.classList.remove('is-instant');
            }
        };

        const selectTab = (targetTab, { focus = false, syncSiblings = true, instant = false } = {}) => {
            const targetId = targetTab.getAttribute('aria-controls');
            const targetKey = targetTab.dataset.tab;
            for (const tab of tabs) {
                const active = tab === targetTab;
                tab.setAttribute('aria-selected', String(active));
                tab.classList.toggle('active', active);
                tab.tabIndex = active ? 0 : -1;
            }
            for (const panel of panels) {
                panel.hidden = panel.id !== targetId;
            }
            syncGlider(instant);
            if (focus) targetTab.focus({ preventScroll: true });

            if (syncSiblings && targetKey) {
                for (const other of controllers) {
                    if (other.group === group) continue;
                    const match = other.tabs.find(tab => tab.dataset.tab === targetKey);
                    if (match) other.selectTab(match, { focus: false, syncSiblings: false, instant: false });
                }
            }
        };

        tablist.classList.add('has-tab-glider');
        const initial = tabs.find(tab => tab.getAttribute('aria-selected') === 'true') || tabs[0];
        selectTab(initial, { syncSiblings: false, instant: true });

        tablist.addEventListener('click', event => {
            const tab = event.target.closest('a[role="tab"]');
            if (!tab) return;
            event.preventDefault();
            selectTab(tab);
        });

        tablist.addEventListener('keydown', event => {
            const tab = event.target.closest('a[role="tab"]');
            if (!tab) return;
            const idx = tabs.indexOf(tab);
            if (event.key === 'ArrowRight') {
                event.preventDefault();
                selectTab(tabs[(idx + 1) % tabs.length], { focus: true });
            } else if (event.key === 'ArrowLeft') {
                event.preventDefault();
                selectTab(tabs[(idx - 1 + tabs.length) % tabs.length], { focus: true });
            } else if (event.key === 'Home') {
                event.preventDefault();
                selectTab(tabs[0], { focus: true });
            } else if (event.key === 'End') {
                event.preventDefault();
                selectTab(tabs[tabs.length - 1], { focus: true });
            }
        });

        if ('ResizeObserver' in window) {
            const observer = new ResizeObserver(() => syncGlider(true));
            observer.observe(tablist);
        }

        controllers.push({ group, tabs, selectTab });
    }
}

function initializeSpotlights() {
    if (!supportsHover()) return;
    const selector = '.geist-pillar, .sample-card, .related-card, .api-start-grid > a, .api-namespace-card, .api-type-entry';
    document.addEventListener('pointermove', event => {
        const cell = event.target?.closest?.(selector);
        if (!cell) return;
        const rect = cell.getBoundingClientRect();
        cell.style.setProperty('--spot-x', `${Math.round(event.clientX - rect.left)}px`);
        cell.style.setProperty('--spot-y', `${Math.round(event.clientY - rect.top)}px`);
    }, { passive: true });
}

function initializeDrawer() {
    const toggle = document.getElementById('mobile-nav-open');
    const closeBtn = document.getElementById('sidebar-close');
    const backdrop = document.getElementById('sidebar-backdrop');
    const sidebar = document.getElementById('site-sidebar');
    if (!toggle || !sidebar) return;

    const desktopQuery = window.matchMedia('(min-width: 860px)');
    let openRaf = 0;
    let hideTimer = 0;

    const isOpen = () => document.documentElement.hasAttribute('data-drawer-open');

    const open = () => {
        if (desktopQuery.matches) return;
        closeNavigation();
        clearTimeout(hideTimer);
        cancelAnimationFrame(openRaf);
        if (backdrop) backdrop.hidden = false;
        toggle.setAttribute('aria-expanded', 'true');
        openRaf = requestAnimationFrame(() => {
            document.documentElement.setAttribute('data-drawer-open', 'true');
        });
    };

    const close = (restoreFocus = false) => {
        cancelAnimationFrame(openRaf);
        clearTimeout(hideTimer);
        const wasOpen = isOpen();
        document.documentElement.removeAttribute('data-drawer-open');
        toggle.setAttribute('aria-expanded', 'false');
        if (backdrop) {
            if (wasOpen && !desktopQuery.matches) {
                hideTimer = setTimeout(() => {
                    if (!isOpen()) backdrop.hidden = true;
                }, 240);
            } else {
                backdrop.hidden = true;
            }
        }
        if (restoreFocus && wasOpen && toggle.getClientRects().length) {
            toggle.focus({ preventScroll: true });
        }
    };

    drawerController = { open, close };

    toggle.addEventListener('click', () => {
        if (isOpen()) close(false);
        else open();
    });
    closeBtn?.addEventListener('click', () => close(true));
    backdrop?.addEventListener('click', () => close(true));
    sidebar.addEventListener('click', event => {
        if (!desktopQuery.matches && event.target.closest('a[href]')) close(false);
    });
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape' && isOpen()) {
            event.preventDefault();
            close(true);
        }
    });
    desktopQuery.addEventListener('change', () => {
        if (desktopQuery.matches) close(false);
    });
}

function initializeSamplesFilter() {
    const grid = document.getElementById('samples-grid');
    const filters = document.querySelector('.samples-filters');
    if (!grid || !filters) return;

    const pills = [...filters.querySelectorAll('.filter-pill[data-sample-filter]')];
    const cards = [...grid.querySelectorAll('.sample-card')];
    if (!pills.length || !cards.length) return;

    const glider = attachPillGlider(filters);

    const applyFilter = category => {
        for (const pill of pills) {
            const active = pill.dataset.sampleFilter === category;
            pill.classList.toggle('active', active);
            pill.setAttribute('aria-pressed', String(active));
        }
        glider?.sync();
        let visibleIndex = 0;
        for (const card of cards) {
            const visible = category === 'all' || card.dataset.sampleCat === category;
            card.hidden = !visible;
            if (visible) {
                card.style.setProperty('--stagger', String(Math.min(visibleIndex++, 7)));
                card.classList.remove('is-entering');
                void card.offsetWidth;
                card.classList.add('is-entering');
            }
        }
    };

    filters.addEventListener('click', event => {
        const pill = event.target.closest('.filter-pill[data-sample-filter]');
        if (!pill) return;
        applyFilter(pill.dataset.sampleFilter || 'all');
    });
}

function enhanceArticleElements() {
    const labels = {
        bash: 'Shell', console: 'Console', cs: 'C#', csharp: 'C#', json: 'JSON',
        powershell: 'PowerShell', sh: 'Shell', shell: 'Shell', slang: 'Slang', text: 'Text',
        xml: 'XML', yaml: 'YAML', yml: 'YAML'
    };
    for (const code of document.querySelectorAll('article pre > code')) {
        const language = [...code.classList].find(name => /^(?:lang|language)-/.test(name))
            ?.replace(/^(?:lang|language)-/, '') || 'text';
        if (language === 'mermaid') continue;
        const baseLabel = labels[language] || language;
        const pre = code.parentElement;
        const prev = pre.previousElementSibling;
        let fileLabel = '';
        if (prev?.tagName === 'P' && prev.children.length === 1 && prev.firstElementChild?.tagName === 'CODE') {
            const candidate = prev.firstElementChild.textContent.trim();
            if (prev.textContent.trim() === candidate && /^[A-Za-z0-9_./-]+\.[A-Za-z0-9]+$/.test(candidate)) {
                fileLabel = candidate;
                prev.remove();
            }
        }
        pre.dataset.language = fileLabel ? `${fileLabel} · ${baseLabel}` : baseLabel;
        if (!code.hasAttribute('data-api-symbol')) code.tabIndex = 0;
    }

    document.addEventListener('click', event => {
        const button = event.target.closest('.code-action, [data-copy-text]');
        if (!button) return;
        if (button.hasAttribute('data-copy-text')) {
            navigator.clipboard?.writeText(button.dataset.copyText).catch(() => {});
        }
        clearTimeout(button._copyTimer);
        button.classList.add('is-copied');
        button._copyTimer = setTimeout(() => {
            button.classList.remove('is-copied');
        }, 1400);
    });
}

function buildOutlinePopover(article) {
    const headings = [...article.querySelectorAll('h2[id]')].filter(h2 => !h2.closest('.related-guides'));
    if (headings.length < 2) return null;

    const dropdown = document.createElement('div');
    dropdown.className = 'outline-dropdown';

    const trigger = document.createElement('button');
    trigger.type = 'button';
    trigger.className = 'outline-trigger';
    trigger.setAttribute('aria-expanded', 'false');
    trigger.setAttribute('aria-haspopup', 'menu');
    const triggerLabel = document.createElement('span');
    triggerLabel.textContent = t('ui.outline.title');
    trigger.append(triggerLabel, svgIcon('chevron-down'));

    const menu = document.createElement('div');
    menu.className = 'outline-menu';
    menu.setAttribute('role', 'menu');
    menu.inert = true;

    const railList = document.createElement('ul');
    railList.className = 'outline-rail';
    railList.setAttribute('role', 'none');
    const rail = attachRailTracker(railList);

    const links = [];
    const linksById = new Map();
    const setActive = (id, instant = false) => {
        for (const [key, link] of linksById) link.classList.toggle('active', key === id);
        rail.setActive(linksById.get(id) || null, { instant });
    };

    const setOpen = open => {
        dropdown.classList.toggle('open', open);
        trigger.setAttribute('aria-expanded', String(open));
        menu.inert = !open;
        if (open) rail.sync();
        else rail.clearHover();
    };

    for (const h2 of headings) {
        const li = document.createElement('li');
        li.setAttribute('role', 'none');
        const link = document.createElement('a');
        link.href = '#' + encodeURIComponent(h2.id);
        link.setAttribute('role', 'menuitem');
        link.textContent = h2.textContent.trim();
        link.addEventListener('click', event => {
            event.preventDefault();
            setOpen(false);
            setActive(h2.id);
            history.replaceState(history.state, '', link.href);
            h2.scrollIntoView({ block: 'start', behavior: prefersReducedMotion() ? 'auto' : 'smooth' });
            flashTarget(h2);
        });
        links.push(link);
        linksById.set(h2.id, link);
        li.append(link);
        railList.append(li);
    }

    menu.append(railList);
    setActive(headings[0].id, true);

    trigger.addEventListener('click', event => {
        event.stopPropagation();
        const nextOpen = !dropdown.classList.contains('open');
        if (nextOpen) closeNavigation('outline');
        setOpen(nextOpen);
    });
    trigger.addEventListener('keydown', event => {
        if (event.key === 'ArrowDown') {
            event.preventDefault();
            closeNavigation('outline');
            setOpen(true);
            links[0]?.focus();
        }
    });
    menu.addEventListener('keydown', event => {
        const current = links.indexOf(document.activeElement);
        if (event.key === 'ArrowDown') {
            event.preventDefault();
            links[(current + 1) % links.length]?.focus();
        } else if (event.key === 'ArrowUp') {
            event.preventDefault();
            links[(current <= 0 ? links.length - 1 : current - 1)]?.focus();
        } else if (event.key === 'Home') {
            event.preventDefault();
            links[0]?.focus();
        } else if (event.key === 'End') {
            event.preventDefault();
            links[links.length - 1]?.focus();
        }
    });

    document.addEventListener('click', event => {
        if (dropdown.classList.contains('open') && !dropdown.contains(event.target)) setOpen(false);
    });
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape' && dropdown.classList.contains('open')) {
            event.preventDefault();
            setOpen(false);
            trigger.focus({ preventScroll: true });
        }
    });
    document.addEventListener('zenith:close-popovers', event => {
        if (event.detail?.except !== 'outline' && dropdown.classList.contains('open')) setOpen(false);
    });

    if ('IntersectionObserver' in window) {
        const observer = new IntersectionObserver(entries => {
            const visible = entries.filter(entry => entry.isIntersecting);
            if (visible.length) {
                visible.sort((a, b) => a.boundingClientRect.top - b.boundingClientRect.top);
                setActive(visible[0].target.id);
            }
        }, { rootMargin: '-72px 0px -65% 0px', threshold: 0 });
        for (const h2 of headings) observer.observe(h2);
    }

    dropdown.append(trigger, menu);
    return dropdown;
}

function hydrateNavigation(items, initialApi) {
    const section = document.body.dataset.section || 'home';
    const isApiPage = section === 'api';

    const normalizePath = pathname => pathname.replace(/\/$/, '/index.html');
    const currentPathname = normalizePath(location.pathname);
    const isCurrent = href => normalizePath(new URL(href, location.href).pathname) === currentPathname;
    const label = item => item.resourceKey ? t(item.resourceKey) : item.name;
    const toEntry = item => {
        const rawHref = (item.topicHref || item.href || '').replace(/\.md$/, '.html');
        const href = pageUrl(rawHref);
        const descKey = item.resourceKey?.endsWith('.title') ? item.resourceKey.replace(/\.title$/, '.summary') : '';
        return {
            title: label(item),
            href,
            path: normalizePath(new URL(href, location.href).pathname),
            descKey
        };
    };

    const docGroups = items
        .filter(item => item.items?.length)
        .map(item => ({
            title: label(item),
            articles: item.items.map(toEntry)
        }));

    const sidebar = document.getElementById('site-sidebar');
    const tree = document.getElementById('navigator-tree');
    const scroller = document.getElementById('navigator-scroll');
    const status = document.getElementById('navigator-status');
    const filterBar = document.getElementById('sidebar-filter-bar');
    const filter = document.getElementById('navigator-filter');
    const kbd = document.getElementById('navigator-kbd');
    const clear = document.getElementById('navigator-clear');
    const scrollKey = `zenith-nav-scroll:${section}`;

    if (tree && scroller && document.body.dataset.layout === 'split') {
        const updateScrollEdges = () => {
            if (!sidebar) return;
            sidebar.classList.toggle('has-scroll-bottom', scroller.scrollHeight - scroller.clientHeight - scroller.scrollTop > 6);
        };

        const centerCurrentLink = () => {
            const currentLink = tree.querySelector('[aria-current="page"]');
            if (!currentLink) return;
            const linkRect = currentLink.getBoundingClientRect();
            const scrollerRect = scroller.getBoundingClientRect();
            const top = linkRect.top - scrollerRect.top + scroller.scrollTop;
            const bottom = top + linkRect.height;
            if (top < scroller.scrollTop + 44 || bottom > scroller.scrollTop + scroller.clientHeight - 24) {
                scroller.scrollTop = Math.max(0, top - (scroller.clientHeight - linkRect.height) / 2);
            }
            updateScrollEdges();
        };

        if (isApiPage) {
            if (filterBar) filterBar.hidden = false;
            const expandedNamespaces = new Set();
            const apiNamespaces = initialApi;
            const apiLoadFailed = !initialApi;
            const apiReferenceHref = pageUrl('api/index.html');
            const apiReferenceTitle = t('reference.title');

            const persistExpanded = () => writeCachedJson(expandedKey, [...expandedNamespaces]);

            if (apiNamespaces?.length) {
                const savedExpanded = readCachedJson(expandedKey);
                const validNames = new Set(apiNamespaces.map(ns => ns.name));
                const matched = apiNamespaces.find(ns => isCurrent(ns.href) || ns.types.some(type => isCurrent(type.href)));
                const fallback = matched || apiNamespaces.find(ns => ns.name === 'Zenith.NET') || apiNamespaces[0];
                if (Array.isArray(savedExpanded)) {
                    for (const name of savedExpanded) {
                        if (validNames.has(name)) expandedNamespaces.add(name);
                    }
                    if (matched) expandedNamespaces.add(matched.name);
                } else if (fallback) {
                    expandedNamespaces.add(fallback.name);
                }
            }

            let filterState = null;

            const buildApiNamespaceGroup = (ns, railSyncs) => {
                const group = document.createElement('li');
                group.className = 'nav-ns-group';
                group.dataset.nsName = ns.name;
                const expanded = expandedNamespaces.has(ns.name);
                if (expanded) group.classList.add('expanded');

                const header = document.createElement('div');
                header.className = 'nav-ns-header';
                const nsLink = document.createElement('a');
                nsLink.className = 'nav-ns-link';
                nsLink.href = ns.href;
                writeDotted(nsLink, ns.name);
                const isActiveNs = isCurrent(ns.href);
                if (isActiveNs) {
                    header.classList.add('active');
                    nsLink.setAttribute('aria-current', 'page');
                }

                const collapse = document.createElement('div');
                collapse.className = 'nav-ns-collapse';
                collapse.inert = !expanded;

                const toggleExpanded = event => {
                    if (event?.altKey && apiNamespaces?.length) {
                        const openAll = !expandedNamespaces.has(ns.name);
                        expandedNamespaces.clear();
                        if (openAll) {
                            for (const item of apiNamespaces) expandedNamespaces.add(item.name);
                        }
                        for (const itemGroup of tree.querySelectorAll('.nav-ns-group')) {
                            itemGroup.classList.toggle('expanded', openAll);
                            itemGroup.querySelector(':scope > .nav-ns-header > .nav-chevron')?.setAttribute('aria-expanded', String(openAll));
                            const itemCollapse = itemGroup.querySelector(':scope > .nav-ns-collapse');
                            if (itemCollapse) itemCollapse.inert = !openAll;
                        }
                        persistExpanded();
                        updateScrollEdges();
                        setTimeout(updateScrollEdges, 240);
                        return;
                    }

                    const open = !expandedNamespaces.has(ns.name);
                    if (open) expandedNamespaces.add(ns.name);
                    else expandedNamespaces.delete(ns.name);
                    group.classList.toggle('expanded', open);
                    toggle.setAttribute('aria-expanded', String(open));
                    collapse.inert = !open;
                    persistExpanded();
                    if (!open && group.offsetTop < scroller.scrollTop) {
                        scroller.scrollTop = Math.max(0, group.offsetTop - 8);
                    }
                    updateScrollEdges();
                    setTimeout(updateScrollEdges, 240);
                };

                if (isActiveNs) {
                    nsLink.addEventListener('click', event => {
                        event.preventDefault();
                        toggleExpanded(event);
                    });
                } else {
                    nsLink.addEventListener('click', () => {
                        if (!expandedNamespaces.has(ns.name)) {
                            expandedNamespaces.add(ns.name);
                            persistExpanded();
                        }
                    });
                }

                const count = document.createElement('span');
                count.className = 'nav-ns-count';
                count.textContent = String(ns.types.length);
                count.addEventListener('click', toggleExpanded);

                const toggle = document.createElement('button');
                toggle.type = 'button';
                toggle.className = 'nav-chevron';
                toggle.setAttribute('aria-expanded', String(expanded));
                toggle.setAttribute('aria-label', ns.name);
                toggle.append(svgIcon('chevron-right'));
                toggle.addEventListener('click', toggleExpanded);

                header.append(toggle, nsLink, count);
                group.append(header);

                const typesList = document.createElement('ul');
                typesList.className = 'nav-ns-types';
                const tracker = attachRailTracker(typesList, { groupKey: `api:${ns.name}` });
                let activeLink = null;
                for (const type of ns.types) {
                    const item = document.createElement('li');
                    const link = document.createElement('a');
                    link.href = type.href;
                    appendBreakableName(link, type.name);
                    if (isCurrent(type.href)) {
                        item.classList.add('active');
                        link.setAttribute('aria-current', 'page');
                        activeLink = link;
                    }
                    item.append(link);
                    typesList.append(item);
                }
                if (activeLink) railSyncs.push(() => tracker.setActive(activeLink, { allowCrossPageGlide: true }));
                collapse.append(typesList);
                group.append(collapse);
                return group;
            };

            const scoreMatch = (name, lowerQuery) => {
                const lower = name.toLowerCase();
                if (lower === lowerQuery) return 0;
                if (lower.startsWith(lowerQuery)) return 1;
                const segments = name.split(/(?<=[a-z])(?=[A-Z])|(?<=[0-9A-Z])(?=[A-Z][a-z])|\./);
                if (segments.some(segment => segment.toLowerCase().startsWith(lowerQuery))) return 2;
                if (lower.includes(lowerQuery)) return 3;
                return 4;
            };

            const renderApiNavigator = (resetScroll = false) => {
                const rawQuery = filter?.value.trim() || '';
                const query = rawQuery.toLowerCase();
                if (clear) clear.hidden = !filter?.value;
                if (kbd) kbd.hidden = Boolean(filter?.value);

                if (query) {
                    const matches = [];
                    for (const ns of apiNamespaces || []) {
                        if (ns.name.toLowerCase().includes(query)) {
                            matches.push({ name: ns.name, href: ns.href, context: apiReferenceTitle, score: scoreMatch(ns.name, query) });
                        }
                        for (const type of ns.types) {
                            if (`${type.name} ${ns.name}`.toLowerCase().includes(query)) {
                                matches.push({ name: type.name, href: type.href, context: ns.name, score: scoreMatch(type.name, query) });
                            }
                        }
                    }
                    matches.sort((a, b) => a.score - b.score || compareNames(a, b));

                    const filterGroup = document.createElement('li');
                    filterGroup.className = 'nav-filter-group';
                    const filterRail = document.createElement('ul');
                    filterRail.className = 'nav-filter-rail';
                    const filterTracker = attachRailTracker(filterRail);

                    const resultItems = [];
                    const resultLinks = [];
                    let activeResultLink = null;

                    for (const match of matches) {
                        const li = document.createElement('li');
                        li.className = 'nav-result-item';
                        const link = document.createElement('a');
                        link.href = match.href;
                        const title = document.createElement('span');
                        title.className = 'nav-item-title';
                        appendHighlightedName(title, match.name, rawQuery);
                        link.append(title);
                        if (match.context) {
                            const meta = document.createElement('small');
                            writeDotted(meta, match.context);
                            link.append(meta);
                        }
                        if (isCurrent(match.href)) {
                            li.classList.add('active');
                            link.setAttribute('aria-current', 'page');
                            activeResultLink = link;
                        }
                        li.append(link);
                        filterRail.append(li);
                        resultItems.push(li);
                        resultLinks.push(link);
                    }

                    let selectedIndex = -1;
                    const selectResult = (index, { scroll = true, instant = false } = {}) => {
                        if (!resultLinks.length) {
                            selectedIndex = -1;
                            filterTracker.clearHover();
                            return;
                        }
                        selectedIndex = ((index % resultLinks.length) + resultLinks.length) % resultLinks.length;
                        for (let i = 0; i < resultItems.length; i++) {
                            resultItems[i].classList.toggle('is-selected', i === selectedIndex);
                        }
                        const target = resultLinks[selectedIndex];
                        filterTracker.setHover(target, instant);
                        if (scroll) target.scrollIntoView({ block: 'nearest' });
                    };

                    filterRail.addEventListener('pointerover', event => {
                        const link = findRailLink(filterRail, event.target);
                        if (!link) return;
                        const idx = resultLinks.indexOf(link);
                        if (idx >= 0) selectResult(idx, { scroll: false });
                    });

                    filterState = {
                        get count() { return resultLinks.length; },
                        step: delta => selectResult(selectedIndex < 0 ? 0 : selectedIndex + delta),
                        activate: () => {
                            const target = resultLinks[selectedIndex >= 0 ? selectedIndex : 0];
                            if (target) target.click();
                        }
                    };

                    if (matches.length) {
                        filterGroup.append(filterRail);
                        tree.replaceChildren(filterGroup);
                        if (activeResultLink) filterTracker.setActive(activeResultLink, { instant: true });
                        selectResult(0, { scroll: false, instant: true });
                    } else {
                        tree.replaceChildren();
                    }
                    if (status) {
                        status.hidden = matches.length > 0;
                        status.textContent = t('ui.api.noTypes');
                    }
                    if (resetScroll) scroller.scrollTop = 0;
                    updateScrollEdges();
                    return;
                }

                filterState = null;
                if (status) status.hidden = true;
                const fragment = document.createDocumentFragment();
                const railSyncs = [];

                const rootLi = document.createElement('li');
                rootLi.className = 'nav-api-overview';
                const rootRail = document.createElement('ul');
                rootRail.className = 'nav-api-root';
                const rootTracker = attachRailTracker(rootRail);
                const rootItem = document.createElement('li');
                const rootLink = document.createElement('a');
                rootLink.href = apiReferenceHref;
                rootLink.textContent = apiReferenceTitle;
                if (isCurrent(apiReferenceHref)) {
                    rootItem.classList.add('active');
                    rootLink.setAttribute('aria-current', 'page');
                    railSyncs.push(() => rootTracker.setActive(rootLink, { instant: true }));
                }
                rootItem.append(rootLink);
                rootRail.append(rootItem);
                rootLi.append(rootRail);
                fragment.append(rootLi);

                if (apiLoadFailed) {
                    const li = document.createElement('li');
                    li.className = 'nav-inline-note';
                    li.textContent = t('ui.api.loadError');
                    fragment.append(li);
                } else {
                    for (const ns of apiNamespaces || []) fragment.append(buildApiNamespaceGroup(ns, railSyncs));
                }

                tree.replaceChildren(fragment);
                for (const sync of railSyncs) sync();
                if (resetScroll) scroller.scrollTop = 0;
                updateScrollEdges();
            };

            filter?.addEventListener('input', () => renderApiNavigator(true));
            clear?.addEventListener('click', () => {
                if (!filter) return;
                filter.value = '';
                renderApiNavigator(true);
                centerCurrentLink();
                filter.focus();
            });
            filter?.addEventListener('keydown', event => {
                if (event.isComposing) return;
                if (event.key === 'Escape') {
                    event.preventDefault();
                    if (filter.value) {
                        filter.value = '';
                        renderApiNavigator(true);
                        centerCurrentLink();
                    } else {
                        filter.blur();
                    }
                } else if (event.key === 'ArrowDown') {
                    event.preventDefault();
                    if (filterState?.count) filterState.step(1);
                    else tree.querySelector('a[href]')?.focus();
                } else if (event.key === 'ArrowUp') {
                    if (filterState?.count) {
                        event.preventDefault();
                        filterState.step(-1);
                    }
                } else if (event.key === 'Enter' && filterState?.count) {
                    event.preventDefault();
                    filterState.activate();
                }
            });

            if (filter) {
                document.addEventListener('keydown', event => {
                    if (event.isComposing || event.key !== '/' || event.ctrlKey || event.metaKey || event.altKey || event.repeat) return;
                    if (isEditing(event.target) || document.querySelector('dialog[open]')) return;
                    event.preventDefault();
                    if (!window.matchMedia('(min-width: 860px)').matches) drawerController?.open();
                    requestAnimationFrame(() => {
                        filter.focus();
                        filter.select();
                    });
                });
            }

            renderApiNavigator(false);
            requestAnimationFrame(() => tree.classList.add('is-ready'));
            window.addEventListener('pageshow', () => setTimeout(() => renderApiNavigator(false), 0));
        } else {
            if (filterBar) filterBar.hidden = true;
            if (status) status.hidden = true;
            const fragment = document.createDocumentFragment();
            const railSyncs = [];
            docGroups.forEach((group, groupIndex) => {
                const groupLi = document.createElement('li');
                groupLi.className = 'nav-group';
                const categoryLabel = document.createElement('span');
                categoryLabel.className = 'nav-category-label';
                categoryLabel.textContent = group.title;
                groupLi.append(categoryLabel);

                const list = document.createElement('ul');
                list.className = 'nav-group-items';
                const tracker = attachRailTracker(list, { groupKey: `guides:${groupIndex}` });
                let activeLink = null;
                for (const entry of group.articles) {
                    const itemLi = document.createElement('li');
                    const link = document.createElement('a');
                    link.href = entry.href;
                    link.textContent = entry.title;
                    if (isCurrent(entry.href)) {
                        itemLi.classList.add('active');
                        link.setAttribute('aria-current', 'page');
                        activeLink = link;
                    }
                    itemLi.append(link);
                    list.append(itemLi);
                }
                if (activeLink) railSyncs.push(() => tracker.setActive(activeLink, { allowCrossPageGlide: true }));
                groupLi.append(list);
                fragment.append(groupLi);
            });
            tree.replaceChildren(fragment);
            for (const sync of railSyncs) sync();
        }

        tree.addEventListener('keydown', event => {
            if (event.isComposing || event.ctrlKey || event.metaKey || event.altKey) return;
            const visibleLinks = () => [...tree.querySelectorAll('a[href]')].filter(link => !link.closest('[inert]') && link.getClientRects().length > 0);
            if (event.key === 'ArrowDown' || event.key === 'ArrowUp' || event.key === 'Home' || event.key === 'End') {
                const links = visibleLinks();
                if (!links.length) return;
                event.preventDefault();
                const currentIndex = links.indexOf(document.activeElement);
                let nextIndex = 0;
                if (event.key === 'ArrowDown') nextIndex = (currentIndex + 1) % links.length;
                else if (event.key === 'ArrowUp') nextIndex = currentIndex <= 0 ? links.length - 1 : currentIndex - 1;
                else if (event.key === 'End') nextIndex = links.length - 1;
                const target = links[nextIndex];
                target.focus();
                target.scrollIntoView({ block: 'nearest' });
            } else if (isApiPage && event.key === 'ArrowRight') {
                const header = event.target.closest?.('.nav-ns-header');
                const group = header?.closest('.nav-ns-group');
                if (!group) return;
                event.preventDefault();
                if (!group.classList.contains('expanded')) {
                    group.querySelector(':scope > .nav-ns-header > .nav-chevron')?.click();
                } else {
                    const firstType = group.querySelector('.nav-ns-types > li > a');
                    firstType?.focus();
                    firstType?.scrollIntoView({ block: 'nearest' });
                }
            } else if (isApiPage && event.key === 'ArrowLeft') {
                const inTypes = event.target.closest?.('.nav-ns-types');
                const group = event.target.closest?.('.nav-ns-group');
                if (!group) return;
                if (inTypes) {
                    event.preventDefault();
                    const parentLink = group.querySelector(':scope > .nav-ns-header > .nav-ns-link');
                    parentLink?.focus();
                    parentLink?.scrollIntoView({ block: 'nearest' });
                } else if (event.target.closest?.('.nav-ns-header') && group.classList.contains('expanded')) {
                    event.preventDefault();
                    group.querySelector(':scope > .nav-ns-header > .nav-chevron')?.click();
                }
            }
        });

        let savedScroll = null;
        try {
            const raw = sessionStorage.getItem(scrollKey);
            if (raw !== null) savedScroll = Number.parseFloat(raw);
        } catch { /* Storage optional. */ }

        if (Number.isFinite(savedScroll) && savedScroll >= 0) {
            scroller.scrollTop = savedScroll;
        }
        centerCurrentLink();
        updateScrollEdges();
        const persistScroll = () => {
            try { sessionStorage.setItem(scrollKey, String(Math.round(scroller.scrollTop))); } catch { /* Storage optional. */ }
        };
        scroller.addEventListener('scroll', () => {
            persistScroll();
            updateScrollEdges();
        }, { passive: true });
        window.addEventListener('resize', updateScrollEdges, { passive: true });
        window.addEventListener('pagehide', persistScroll);
    }

    const article = document.querySelector('article#main-content');
    if (section !== 'guides' || !article || article.querySelector('.home-page, .api-reference, .samples-page')) return;

    const currentGroup = docGroups.find(group => group.articles.some(entry => entry.path === currentPathname));
    const heading = article.querySelector('h1');
    if (heading) {
        const topBar = document.createElement('div');
        topBar.className = 'guide-top-bar';

        const breadcrumb = document.createElement('nav');
        breadcrumb.className = 'guide-breadcrumb';
        breadcrumb.setAttribute('aria-label', t('ui.navigation.label'));

        const guidesLink = document.createElement('a');
        guidesLink.href = pageUrl('guides/getting-started/overview.html');
        guidesLink.textContent = t('ui.navigation.guides');
        breadcrumb.append(guidesLink);

        if (currentGroup) {
            const sep = document.createElement('span');
            sep.className = 'guide-breadcrumb-sep';
            sep.setAttribute('aria-hidden', 'true');
            sep.textContent = '/';
            breadcrumb.append(sep);

            const groupText = document.createElement('span');
            groupText.className = 'guide-breadcrumb-current';
            groupText.textContent = currentGroup.title;
            breadcrumb.append(groupText);
        }

        topBar.append(breadcrumb);

        const outline = buildOutlinePopover(article);
        if (outline) {
            const mobileSlot = document.getElementById('mobile-outline-slot');
            const desktopQuery = window.matchMedia('(min-width: 860px)');
            const placeOutline = () => {
                if (desktopQuery.matches || !mobileSlot) topBar.append(outline);
                else mobileSlot.append(outline);
            };
            placeOutline();
            desktopQuery.addEventListener('change', placeOutline);
        }

        heading.before(topBar);
    }

    if (!currentGroup) return;
    const siblings = currentGroup.articles.filter(entry => entry.path !== currentPathname);
    if (!siblings.length) return;

    const related = document.createElement('section');
    related.className = 'related-guides';
    related.setAttribute('aria-label', t('ui.related.guides'));

    const relatedLabel = document.createElement('div');
    relatedLabel.className = 'related-guides-label';
    relatedLabel.textContent = t('ui.related.guides');
    related.append(relatedLabel);

    const wrap = document.createElement('div');
    wrap.className = 'geist-hairline-wrap';
    const grid = document.createElement('div');
    grid.className = 'related-grid';

    for (const sibling of siblings) {
        const card = document.createElement('a');
        card.className = 'related-card';
        card.href = sibling.href;

        const head = document.createElement('div');
        head.className = 'related-card-head';
        const title = document.createElement('strong');
        title.textContent = sibling.title;
        const arrow = document.createElement('span');
        arrow.className = 'cell-arrow';
        arrow.setAttribute('aria-hidden', 'true');
        arrow.append(svgIcon('arrow-up-right'));
        head.append(title, arrow);
        card.append(head);

        if (sibling.descKey) {
            const desc = document.createElement('p');
            desc.textContent = t(sibling.descKey);
            card.append(desc);
        }
        grid.append(card);
    }

    wrap.append(grid);
    related.append(wrap);
    article.append(related);
}

async function initializeNavigation() {
    const section = document.body.dataset.section || 'home';
    const isApiPage = section === 'api';

    const primaryNav = document.getElementById('primary-navigation');
    if (primaryNav) {
        for (const link of primaryNav.querySelectorAll('.channel-link[data-channel]')) {
            const active = link.dataset.channel === section;
            link.classList.toggle('active', active);
            if (active) link.setAttribute('aria-current', 'true');
            else link.removeAttribute('aria-current');
        }
    }

    if (document.body.dataset.layout !== 'split') return;

    const cachedItems = getCachedNavigation();
    const cachedApi = isApiPage ? getCachedApiNavigation() : null;
    if (cachedItems && (!isApiPage || cachedApi)) {
        hydrateNavigation(cachedItems, cachedApi);
        return;
    }

    const [items, initialApi] = await Promise.all([
        loadNavigation(),
        isApiPage ? loadApiNavigation().catch(() => null) : Promise.resolve(null)
    ]);
    hydrateNavigation(items, initialApi);
}

export function syncPlatformShortcut() {
    const searchKbd = document.getElementById('search-kbd');
    if (searchKbd && !/Mac|iPhone|iPad|iPod/i.test(navigator.platform || '')) {
        searchKbd.textContent = 'Ctrl K';
    }
}

export function initializeShell({ onThemeChange } = {}) {
    syncPlatformShortcut();
    initializeThemeToggle(onThemeChange);
    initializeChannelHover();
    initializeReadingProgress();
    initializeDrawer();
    initializeSamplesFilter();
    initializeTabsAndTables();
    initializeSpotlights();
    enhanceArticleElements();
    initializeNavigation().catch(console.error);
}
