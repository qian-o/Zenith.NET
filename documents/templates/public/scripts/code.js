import { siteRoot } from './i18n.js';

const configured = new WeakSet();
const pendingReferences = new WeakMap();
const escapeRegex = value => value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
const maskLiterals = text => text.replace(/@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'|\/\/[^\n]*|\/\*[\s\S]*?\*\//g, match => ' '.repeat(match.length));

let docfxSourcePromise;
async function resolveChunkModule(chunkName, pattern) {
    try {
        return await import(new URL(`public/${chunkName}`, siteRoot).href);
    } catch {
        docfxSourcePromise ??= fetch(new URL('public/docfx.min.js', siteRoot)).then(response => {
            if (!response.ok) throw new Error('Bundle manifest unavailable');
            return response.text();
        });
        const source = await docfxSourcePromise;
        const match = pattern.exec(source);
        if (!match) throw new Error(`Missing bundle matching ${pattern}`);
        return import(new URL(`public/${match[0].replace(/^\.\//, '')}`, siteRoot).href);
    }
}

function expressionModes(keywords) {
    const reserved = new Set(Object.values(keywords).flatMap(words =>
        (Array.isArray(words) ? words : words.split(/\s+/)).map(word => word.split('|')[0])));
    return [
        {
            scope: 'title.function',
            match: /(?<![\w@])@?[A-Za-z_]\w*(?=\s*(?:<[^;{}()=]+>)?\s*\()/,
            relevance: 0,
            'on:begin': (match, response) => {
                if (reserved.has(match[0])) response.ignoreMatch();
            }
        },
        { scope: 'property', match: /(?<=\.)@?[A-Za-z_]\w*/, relevance: 0 },
        { scope: 'attr', match: /\b[A-Za-z_]\w*(?=\s*:(?!:))/, relevance: 0 },
        { scope: 'type', match: /\b[A-Z][A-Za-z0-9_]*\b/, relevance: 0 },
        { scope: 'operator', match: /=>|\?\?=?|\?\.|[=!<>+*/%&|^~?:-]+/, relevance: 0 }
    ];
}

function slangLanguage(hljs) {
    const keywords = {
        keyword: 'struct class interface extension enum namespace using import public private internal static const uniform groupshared in out inout ref let var typedef typealias generic where __init __subscript if else for while do break continue return discard switch case default true false nullptr this sizeof reinterpret_cast no_diff differentiable property get set',
        type: 'void bool int uint half float double int8_t uint8_t int16_t uint16_t int32_t uint32_t int64_t uint64_t'
    };
    return {
        name: 'Slang',
        disableAutodetect: true,
        keywords,
        contains: [
            hljs.C_LINE_COMMENT_MODE,
            hljs.C_BLOCK_COMMENT_MODE,
            hljs.QUOTE_STRING_MODE,
            hljs.APOS_STRING_MODE,
            { scope: 'meta', begin: /^\s*#/, end: /$/, contains: [hljs.QUOTE_STRING_MODE] },
            hljs.C_NUMBER_MODE,
            { scope: 'meta', match: /(?<=\[)(?:shader|numthreads|unroll|loop|branch|flatten|earlydepthstencil|outputtopology|mesh|domain|partitioning|patchconstantfunc|outputcontrolpoints)\b/ },
            { scope: 'type', match: /\b(?:bool|int|uint|half|float|double)[1-4](?:x[1-4])?\b/ },
            { scope: 'meta', match: /\b(?:SV_\w+|(?:POSITION|NORMAL|TEXCOORD|COLOR|TANGENT|BINORMAL)\d*)\b/ },
            ...expressionModes(keywords)
        ]
    };
}

function collectCodeReferences(el) {
    const references = new Map();
    const walker = document.createTreeWalker(el, NodeFilter.SHOW_TEXT);
    let offset = 0;
    while (walker.nextNode()) {
        const node = walker.currentNode;
        const anchor = node.parentElement.closest('a[href]');
        if (anchor && el.contains(anchor)) {
            if (!references.has(anchor)) references.set(anchor, { start: offset, end: offset, link: anchor });
            references.get(anchor).end = offset + node.length;
        }
        offset += node.length;
    }
    return [...references.values()];
}

function linkCodeRange(code, start, end, reference) {
    if (start >= end) return;
    const walker = document.createTreeWalker(code, NodeFilter.SHOW_TEXT);
    let offset = 0;
    let first;
    let last;
    while (walker.nextNode()) {
        const node = walker.currentNode;
        const next = offset + node.length;
        if (!first && start < next) first = { node, offset: start - offset };
        if (first && node.parentElement.closest('a')) return;
        if (first && end <= next) {
            last = { node, offset: end - offset };
            break;
        }
        offset = next;
    }
    if (!first || !last) return;
    const range = document.createRange();
    range.setStart(first.node, first.offset);
    range.setEnd(last.node, last.offset);
    const link = document.createElement('a');
    for (const attribute of ['href', 'target', 'rel', 'aria-label']) {
        if (reference.hasAttribute(attribute)) link.setAttribute(attribute, reference.getAttribute(attribute));
    }
    link.className = 'code-reference';
    link.append(range.extractContents());
    range.insertNode(link);
    range.detach();
}

function preserveCodeReferences({ el }) {
    if (el.dataset.highlighted || !el.matches('article pre > code')) return;
    const references = collectCodeReferences(el);
    if (!references.length) return;
    pendingReferences.set(el, references);
    el.textContent = el.textContent;
}

function restoreCodeReferences({ el }) {
    const references = pendingReferences.get(el);
    if (!references) return;
    pendingReferences.delete(el);
    for (const reference of references.reverse()) linkCodeRange(el, reference.start, reference.end, reference.link);
}

function parameterTypeRanges(text, open, parameters) {
    if (open < 0 || !parameters.length) return [];
    const masked = maskLiterals(text);
    const close = masked[open] === '[' ? ']' : ')';
    const stack = [];
    const ranges = [];
    let start = open + 1;
    let defaultStart = -1;
    let index = 0;
    for (let pos = start; pos < masked.length; pos++) {
        const char = masked[pos];
        if (!stack.length && (char === ',' || char === close)) {
            const parameter = parameters[index++];
            if (!parameter) break;
            const declaration = text.slice(start, defaultStart < 0 ? pos : defaultStart);
            const name = new RegExp(`(?<![\\w])@?${escapeRegex(parameter)}\\s*$`).exec(declaration);
            if (name) ranges.push({ start, end: start + name.index, index: index - 1 });
            if (char === close) break;
            start = pos + 1;
            defaultStart = -1;
        } else if (!stack.length && char === '=' && defaultStart < 0) {
            defaultStart = pos;
        } else if ('([{'.includes(char) || (char === '<' && defaultStart < 0)) {
            stack.push({ '(': ')', '[': ']', '{': '}', '<': '>' }[char]);
        } else if (stack.length && char === stack[stack.length - 1]) {
            stack.pop();
        }
    }
    return ranges;
}

function linkRange(el, start, end, references) {
    const links = collectCodeReferences(references).filter(reference => {
        const href = reference.link.getAttribute('href');
        return href && new URL(href, document.baseURI).origin === location.origin;
    });
    if (!links.length) return;
    const tokenize = (text, offset = 0) => [...text.matchAll(/@?[\p{ID_Start}_][\p{ID_Continue}]*|[^\s]/gu)]
        .filter(match => match[0] !== '?')
        .map(match => ({ value: match[0].replace(/^@/, ''), start: offset + match.index, end: offset + match.index + match[0].length }));
    const expected = tokenize(references.textContent);
    const actual = tokenize(el.textContent.slice(start, end), start);
    if (!expected.length) return;
    let offset = -1;
    for (let index = actual.length - expected.length; index >= 0; index--) {
        if (expected.every((token, part) => token.value === actual[index + part].value)) {
            offset = index;
            break;
        }
    }
    if (offset < 0) return;

    let tupleDepth = 0;
    for (let index = 0; index < expected.length; index++) {
        const token = expected[index];
        if (token.value === '(') tupleDepth++;
        const previous = expected[index - 1]?.value;
        const next = expected[index + 1]?.value;
        token.label = tupleDepth > 0 && /^[\p{ID_Start}_]/u.test(token.value)
            && [',', ')'].includes(next) && previous && !['(', ',', '<', '.'].includes(previous);
        if (token.value === ')') tupleDepth--;
    }
    for (const reference of links.reverse()) {
        const positions = expected.map((token, index) => ({ token, index }))
            .filter(({ token }) => !token.label && token.start >= reference.start && token.end <= reference.end);
        if (!positions.length) continue;
        linkCodeRange(el, actual[offset + positions[0].index].start, actual[offset + positions.at(-1).index].end, reference.link);
    }
}

function linkSignatureType({ el, text }) {
    if (!el.matches('[data-api-symbol]')) return;
    const references = el.parentElement.nextElementSibling;
    if (!references?.matches('.api-signature-references')) return;

    const symbol = el.dataset.apiSymbol.split('(')[0].split('[')[0];
    const masked = maskLiterals(text);
    const declaration = new RegExp(`(?:^|\\s)${escapeRegex(symbol)}(?=\\s*(?:[({\\[;=:]|$))`).exec(masked);
    const end = el.dataset.apiKind === 'operator'
        ? text.indexOf('(', declaration ? declaration.index + declaration[0].length : 0)
        : declaration ? declaration.index + declaration[0].length - symbol.length : -1;
    const valueReferences = references.querySelector('[data-signature-value]');
    if (end >= 0 && valueReferences) linkRange(el, 0, end, valueReferences);

    if (!declaration) return;
    const afterSymbol = declaration.index + declaration[0].length;
    const baseReferences = [...references.querySelectorAll('[data-signature-base]')];
    if (baseReferences.length) {
        const constraint = /\bwhere\b/.exec(masked.slice(afterSymbol));
        const limit = constraint ? afterSymbol + constraint.index : text.length;
        const colon = masked.indexOf(':', afterSymbol);
        if (colon >= 0 && colon < limit) {
            for (const reference of baseReferences) linkRange(el, colon + 1, limit, reference);
        }
    }
    const opening = /[([]/.exec(text.slice(afterSymbol));
    const parameters = [...references.querySelectorAll('[data-signature-parameter]')];
    const ranges = parameterTypeRanges(text, opening ? afterSymbol + opening.index : -1,
        parameters.map(parameter => parameter.dataset.signatureParameter));
    for (const range of ranges) linkRange(el, range.start, range.end, parameters[range.index]);
}

function configureHljs(hljs) {
    const csharp = hljs.getLanguage('csharp');
    if (csharp && !configured.has(csharp)) {
        configured.add(csharp);
        const expressions = expressionModes(csharp.keywords);
        const visited = new Set();
        const extend = mode => {
            if (!mode || typeof mode !== 'object' || visited.has(mode)) return;
            visited.add(mode);
            for (const child of [...(mode.contains || []), ...(mode.variants || [])]) extend(child);
            if (mode.keywords === csharp.keywords) mode.contains = [...(mode.contains || []), ...expressions];
        };
        extend(csharp);
    }
    hljs.registerLanguage('slang', slangLanguage);
    hljs.registerAliases(['console'], { languageName: 'shell' });
    hljs.addPlugin({
        'before:highlightElement': preserveCodeReferences,
        'after:highlightElement': event => {
            restoreCodeReferences(event);
            linkSignatureType(event);
        }
    });
}

function createCopyButton(label, code) {
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'code-action';
    button.setAttribute('aria-label', label);
    button.innerHTML =
        '<svg class="geist-icon icon-copy" width="14" height="14" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="5.5" y="5.5" width="8" height="8" rx="1.5"/><path d="M3.5 10.5h-1a1 1 0 0 1-1-1v-7a1 1 0 0 1 1-1h7a1 1 0 0 1 1 1v1"/></svg>'
        + '<svg class="geist-icon icon-check" width="14" height="14" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M3.25 8.5 6.5 11.75 12.75 4.75"/></svg>';
    button.addEventListener('click', () => {
        navigator.clipboard?.writeText(code.textContent || '').catch(() => { });
    });
    return button;
}

export function attachCodeCopyButtons(label) {
    for (const code of document.querySelectorAll('article pre > code:not(.lang-mermaid)')) {
        if (!code.textContent?.trim()) continue;
        const pre = code.parentElement;
        if (!pre || pre.querySelector(':scope > .code-action')) continue;
        pre.append(createCopyButton(label, code));
    }
}

let hljsPromise;
export async function highlightCodeBlocks() {
    const blocks = [...document.querySelectorAll('article pre > code:not(.lang-mermaid)')];
    if (!blocks.length) return;
    hljsPromise ??= resolveChunkModule('es-7I5R37JZ.min.js', /\.\/es-[A-Za-z0-9_-]+\.min\.js/).then(({ default: hljs }) => {
        configureHljs(hljs);
        return hljs;
    });
    const hljs = await hljsPromise;
    for (const block of blocks) {
        if (!block.dataset.highlighted) hljs.highlightElement(block);
    }
}

let mermaidPromise;
export async function renderMermaid(getThemeConfig) {
    const fresh = [...document.querySelectorAll('article pre > code.lang-mermaid')];
    const rendered = [...document.querySelectorAll('article pre.mermaid[data-mermaid]')];
    if (!fresh.length && !rendered.length) return;

    mermaidPromise ??= resolveChunkModule('mermaid.core-6N53LQ3H.min.js', /\.\/mermaid\.core-[A-Za-z0-9_-]+\.min\.js/).then(mod => mod.default);
    const mermaid = await mermaidPromise;
    mermaid.initialize({ startOnLoad: false, ...getThemeConfig() });

    const nodes = [];
    for (const code of fresh) {
        const pre = code.parentElement;
        if (!pre) continue;
        const source = code.innerHTML;
        pre.classList.add('mermaid');
        pre.dataset.mermaid = source;
        pre.innerHTML = source;
        nodes.push(pre);
    }
    for (const pre of rendered) {
        pre.removeAttribute('data-processed');
        pre.innerHTML = pre.dataset.mermaid;
        nodes.push(pre);
    }
    if (nodes.length) await mermaid.run({ nodes });
}
