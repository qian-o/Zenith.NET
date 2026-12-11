import { t } from './i18n.js';
import { attachPillGlider, flashTarget, getCachedApiNavigation, isEditing, loadApiNavigation, svgIcon, writeDotted } from './shell.js';

function renderNamespaceGrid(grid, namespaces) {
    const fragment = document.createDocumentFragment();
    for (const ns of namespaces) {
        const link = document.createElement('a');
        link.href = ns.href;
        link.className = 'api-namespace-card';
        const name = document.createElement('strong');
        writeDotted(name, ns.name);
        const count = document.createElement('span');
        count.className = 'api-ns-count';
        count.textContent = String(ns.types.length);
        link.append(name, count);
        fragment.append(link);
    }
    grid.replaceChildren(fragment);
}

async function initializeNamespaceGrid() {
    const grid = document.getElementById('api-namespace-grid');
    if (!grid) return;

    const cached = getCachedApiNavigation();
    if (cached) {
        renderNamespaceGrid(grid, cached);
        return;
    }

    try {
        const namespaces = await loadApiNavigation();
        renderNamespaceGrid(grid, namespaces);
    } catch {
        // Fallback <noscript> link remains in markup.
    }
}

function initializeRelationshipsAccordion() {
    const details = document.querySelector('details.api-relationships');
    if (!details) return;
    const summary = details.querySelector(':scope > summary');
    const body = details.querySelector(':scope > .api-relationships-body');
    if (!summary || !body) return;

    let animation = null;
    let isClosing = false;
    let isExpanding = false;

    const cleanup = open => {
        details.open = open;
        animation = null;
        isClosing = false;
        isExpanding = false;
        details.style.height = '';
        details.style.overflow = '';
    };

    const shrink = () => {
        isClosing = true;
        const startHeight = `${details.offsetHeight}px`;
        const endHeight = `${summary.offsetHeight}px`;
        animation?.cancel();
        animation = details.animate({ height: [startHeight, endHeight] }, {
            duration: 180,
            easing: 'cubic-bezier(0.16, 1, 0.3, 1)'
        });
        animation.onfinish = () => cleanup(false);
        animation.oncancel = () => { isClosing = false; };
    };

    const expand = () => {
        isExpanding = true;
        const startHeight = `${details.offsetHeight}px`;
        const endHeight = `${summary.offsetHeight + body.offsetHeight}px`;
        animation?.cancel();
        animation = details.animate({ height: [startHeight, endHeight] }, {
            duration: 210,
            easing: 'cubic-bezier(0.16, 1, 0.3, 1)'
        });
        animation.onfinish = () => cleanup(true);
        animation.oncancel = () => { isExpanding = false; };
    };

    summary.addEventListener('click', event => {
        if (window.matchMedia('(prefers-reduced-motion: reduce)').matches || typeof details.animate !== 'function') return;
        event.preventDefault();
        details.style.overflow = 'hidden';
        if (isClosing || !details.open) {
            details.style.height = `${details.offsetHeight}px`;
            details.open = true;
            requestAnimationFrame(expand);
        } else if (isExpanding || details.open) {
            shrink();
        }
    });
}

function resolveMemberContainer(target) {
    if (!target) return null;
    const direct = target.closest('.api-member, .api-enum-value');
    if (direct) return direct;
    if (target.matches('a[id]') && target.nextElementSibling?.matches('.api-member')) {
        return target.nextElementSibling;
    }
    return null;
}

function initializeMemberToolbar() {
    const apiRoot = document.querySelector('.api-reference');
    if (!apiRoot) return null;

    const groups = [...apiRoot.querySelectorAll(':scope > .api-group')].map((section, index) => {
        const heading = section.querySelector('.api-group-heading h2');
        const countEl = section.querySelector('.api-group-count');
        const items = [...section.querySelectorAll('.api-member, .api-enum-value')].map(el => {
            const titleEl = el.querySelector('.api-member-heading h3, h3');
            const name = titleEl?.textContent.trim() || '';
            const signature = el.querySelector(':scope > pre > code')?.textContent || '';
            const summary = el.querySelector('.api-summary')?.textContent || '';
            return {
                el,
                text: `${name} ${signature} ${summary}`.toLowerCase()
            };
        });
        return {
            key: `group-${index}`,
            section,
            countEl,
            title: heading?.textContent.trim() || '',
            items
        };
    }).filter(group => group.items.length > 0);

    if (!groups.length) return null;
    const totalMembers = groups.reduce((sum, group) => sum + group.items.length, 0);
    if (groups.length === 1 && totalMembers < 4) return null;

    const toolbar = document.createElement('div');
    toolbar.className = 'api-toolbar';

    let activeGroup = 'all';
    const pills = [];
    let pillsWrap = null;
    let glider = null;

    if (groups.length > 1) {
        pillsWrap = document.createElement('div');
        pillsWrap.className = 'api-filter-pills';
        pillsWrap.setAttribute('role', 'group');

        const makePill = (key, labelText, count, active = false) => {
            const button = document.createElement('button');
            button.type = 'button';
            button.className = active ? 'filter-pill active' : 'filter-pill';
            button.dataset.memberGroup = key;
            button.setAttribute('aria-pressed', String(active));
            button.append(document.createTextNode(labelText));
            const countSpan = document.createElement('span');
            countSpan.textContent = String(count);
            button.append(countSpan);
            pills.push(button);
            return button;
        };

        pillsWrap.append(makePill('all', t('ui.api.allMembers'), totalMembers, true));
        for (const group of groups) {
            pillsWrap.append(makePill(group.key, group.title, group.items.length, false));
        }

        pillsWrap.addEventListener('click', event => {
            const button = event.target.closest('.filter-pill[data-member-group]');
            if (!button) return;
            activeGroup = button.dataset.memberGroup || 'all';
            for (const pill of pills) {
                const isActive = pill === button;
                pill.classList.toggle('active', isActive);
                pill.setAttribute('aria-pressed', String(isActive));
            }
            glider?.sync();
            applyFilter(true);
        });

        toolbar.append(pillsWrap);
    }

    const searchWrap = document.createElement('div');
    searchWrap.className = 'api-inline-search';

    const input = document.createElement('input');
    input.id = 'api-member-filter';
    input.type = 'search';
    input.placeholder = t('ui.api.filterMembers');
    input.setAttribute('aria-label', t('ui.api.filterMembers'));
    input.autocomplete = 'off';

    const clearBtn = document.createElement('button');
    clearBtn.type = 'button';
    clearBtn.className = 'api-inline-clear';
    clearBtn.setAttribute('aria-label', t('ui.api.clearFilter'));
    clearBtn.hidden = true;
    clearBtn.append(svgIcon('close'));

    searchWrap.append(svgIcon('search'), input, clearBtn);
    toolbar.append(searchWrap);

    const empty = document.createElement('p');
    empty.className = 'api-filter-empty';
    empty.setAttribute('role', 'status');
    empty.hidden = true;
    empty.textContent = t('ui.api.noMembers');

    groups[0].section.before(toolbar);
    groups[groups.length - 1].section.after(empty);
    if (pillsWrap) glider = attachPillGlider(pillsWrap);

    function applyFilter(animate = false) {
        const terms = input.value.toLowerCase().trim().split(/\s+/).filter(Boolean);
        clearBtn.hidden = !input.value;

        let visibleTotal = 0;
        for (const group of groups) {
            const groupAllowed = activeGroup === 'all' || activeGroup === group.key;
            let visibleInGroup = 0;
            for (const item of group.items) {
                const match = groupAllowed && terms.every(term => item.text.includes(term));
                item.el.hidden = !match;
                if (match) {
                    if (animate) {
                        item.el.style.setProperty('--stagger', String(Math.min(visibleInGroup, 7)));
                        item.el.classList.remove('is-entering');
                        void item.el.offsetWidth;
                        item.el.classList.add('is-entering');
                    }
                    visibleInGroup++;
                }
            }
            group.section.hidden = visibleInGroup === 0;
            if (group.countEl) group.countEl.textContent = String(visibleInGroup);
            visibleTotal += visibleInGroup;
        }
        empty.hidden = visibleTotal > 0;
    }

    const resetFilter = () => {
        activeGroup = 'all';
        input.value = '';
        for (const pill of pills) {
            const isAll = pill.dataset.memberGroup === 'all';
            pill.classList.toggle('active', isAll);
            pill.setAttribute('aria-pressed', String(isAll));
        }
        glider?.sync();
        applyFilter(false);
    };

    input.addEventListener('input', () => applyFilter(false));
    clearBtn.addEventListener('click', () => {
        input.value = '';
        applyFilter(true);
        input.focus();
    });
    input.addEventListener('keydown', event => {
        if (event.isComposing) return;
        if (event.key === 'Escape') {
            if (input.value) {
                input.value = '';
                applyFilter(true);
            } else {
                input.blur();
            }
        }
    });

    document.addEventListener('keydown', event => {
        if (event.isComposing || !event.altKey || event.ctrlKey || event.metaKey || event.shiftKey || event.repeat) return;
        if ((event.code !== 'KeyM' && event.key.toLowerCase() !== 'm') || isEditing(event.target)) return;
        event.preventDefault();
        input.focus();
        input.select();
    });

    return resetFilter;
}

function initializeTargetHighlight(resetFilter) {
    const revealTarget = (id, { scroll = false } = {}) => {
        if (!id) return;
        const target = document.getElementById(id);
        if (!target) return;
        const container = resolveMemberContainer(target);
        if (container?.hidden && resetFilter) resetFilter();
        if (scroll) target.scrollIntoView({ block: 'start', behavior: 'auto' });
        flashTarget(container || target);
    };

    window.addEventListener('zenith:reveal-member', event => revealTarget(event.detail?.id));
    window.addEventListener('hashchange', () => {
        try { revealTarget(decodeURIComponent(location.hash.slice(1))); } catch { /* Ignore malformed hash. */ }
    });

    if (location.hash) {
        requestAnimationFrame(() => {
            try { revealTarget(decodeURIComponent(location.hash.slice(1)), { scroll: true }); } catch { /* Ignore malformed hash. */ }
        });
    }
}

export function initializeApi() {
    initializeNamespaceGrid();
    initializeRelationshipsAccordion();
    const resetFilter = initializeMemberToolbar();
    initializeTargetHighlight(resetFilter);
}
