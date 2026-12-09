import { initializeApi } from './api.js';
import { attachCodeCopyButtons, highlightCodeBlocks, renderMermaid } from './code.js';
import { initializeI18n, t } from './i18n.js';
import { initializeSearch } from './search.js';
import { initializeShell, syncPlatformShortcut } from './shell.js';

const mermaidFontFamily = '-apple-system, BlinkMacSystemFont, "SF Pro Text", "Inter", "Segoe UI", "PingFang SC", "Hiragino Sans", "Hiragino Sans GB", "Apple SD Gothic Neo", "Microsoft YaHei UI", "Microsoft YaHei", "Yu Gothic UI", "Malgun Gothic", "Noto Sans SC", "Noto Sans JP", "Noto Sans KR", sans-serif';

function getMermaidConfig() {
    const dark = document.documentElement.getAttribute('data-theme') === 'dark';
    return {
        theme: 'base',
        flowchart: {
            wrappingWidth: 420
        },
        themeVariables: dark
            ? {
                darkMode: true,
                background: '#111111',
                primaryColor: '#0a0a0a',
                primaryTextColor: '#ededed',
                primaryBorderColor: '#262626',
                secondaryColor: '#111111',
                secondaryTextColor: '#ededed',
                secondaryBorderColor: '#262626',
                tertiaryColor: '#161616',
                tertiaryTextColor: '#ededed',
                tertiaryBorderColor: '#333333',
                lineColor: '#737373',
                textColor: '#ededed',
                edgeLabelBackground: '#111111',
                actorBkg: '#0a0a0a',
                actorBorder: '#262626',
                actorTextColor: '#ededed',
                actorLineColor: '#525252',
                signalColor: '#a3a3a3',
                signalTextColor: '#ededed',
                labelBoxBkgColor: '#0a0a0a',
                labelBoxBorderColor: '#262626',
                labelTextColor: '#ededed',
                noteBkgColor: '#1c1708',
                noteBorderColor: '#f5a623',
                noteTextColor: '#ededed',
                fontFamily: mermaidFontFamily
            }
            : {
                darkMode: false,
                background: '#fafafa',
                primaryColor: '#ffffff',
                primaryTextColor: '#171717',
                primaryBorderColor: '#e5e5e5',
                secondaryColor: '#fafafa',
                secondaryTextColor: '#171717',
                secondaryBorderColor: '#e5e5e5',
                tertiaryColor: '#f4f4f5',
                tertiaryTextColor: '#171717',
                tertiaryBorderColor: '#d4d4d8',
                lineColor: '#737373',
                textColor: '#171717',
                edgeLabelBackground: '#fafafa',
                actorBkg: '#ffffff',
                actorBorder: '#e5e5e5',
                actorTextColor: '#171717',
                actorLineColor: '#a3a3a3',
                signalColor: '#525252',
                signalTextColor: '#171717',
                labelBoxBkgColor: '#ffffff',
                labelBoxBorderColor: '#e5e5e5',
                labelTextColor: '#171717',
                noteBkgColor: '#fffbeb',
                noteBorderColor: '#d97706',
                noteTextColor: '#171717',
                fontFamily: mermaidFontFamily
            }
    };
}

async function start() {
    syncPlatformShortcut();
    await initializeI18n();
    initializeShell({ onThemeChange: () => renderMermaid(getMermaidConfig).catch(console.error) });
    attachCodeCopyButtons(t('ui.action.copy'));
    initializeSearch();
    initializeApi();
    const heroCanvas = document.getElementById('hero-polyhedron');
    if (heroCanvas) {
        import('./polyhedron.js')
            .then(module => module.initializeHeroPolyhedron(heroCanvas))
            .catch(console.error);
    }
    await Promise.all([
        highlightCodeBlocks().catch(console.error),
        renderMermaid(getMermaidConfig).catch(error => {
            console.error(error);
            for (const code of document.querySelectorAll('article pre > code.lang-mermaid')) {
                code.classList.remove('lang-mermaid');
            }
        })
    ]);
}

start().catch(console.error);
