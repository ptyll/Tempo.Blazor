import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';
import { layoutCanvasDocument } from '../pagination.mjs';
import { createHeaderFooterSignature } from '../header-footer-layout.mjs';
import { PAINT_ONLY_THEME_KEYS, layoutThemeProjection } from '../layout-theme.mjs';
import { buildDisplayList } from '../../render/display-list.mjs';

// Decision DE-LAYOUT-CACHE-THEME-KEYED: the layout cache signatures hash `model.theme` MINUS the frozen PAINT_ONLY_THEME_KEYS (a deny-list, so an
// unclassified key is a cache miss, never a stale layout). The deny-list is only safe while no layout code reads one of its keys; two guards pin that:
// a runtime Proxy over model.theme (every key the layout, the display list and the header/footer layout actually read) and a source scan of everything
// the layout entry points import.

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const DENIED = new Set(PAINT_ONLY_THEME_KEYS);

test('the deny-list is frozen and holds the page chrome keys', () => {
    assert.ok(Object.isFrozen(PAINT_ONLY_THEME_KEYS));
    for (const key of ['pageBackgroundPaint', 'bodyAreaPaint', 'marginGuidePaint', 'columnSeparatorPaint', 'pageShadow']) {
        assert.ok(DENIED.has(key), key);
    }
    for (const metric of ['bodyFontSize', 'bodyFontFamily', 'bodyTextColor', 'textColor', 'paragraphSpacingAfter', 'lineHeight']) {
        assert.ok(!DENIED.has(metric), `${metric} must stay hashed`);
    }
});

test('the projection drops the paint-only keys and keeps every other key, known or not', () => {
    const projection = layoutThemeProjection({ bodyFontSize: 12, pageShadow: 'x', pageBackgroundPaint: '#fff', futureMetricKey: 3 });
    assert.deepEqual(projection, { bodyFontSize: 12, futureMetricKey: 3 });
    assert.equal(layoutThemeProjection(null), null);
    assert.equal(layoutThemeProjection(undefined), null);
});

test('an unclassified theme key is a cache miss, never a stale layout (fail-safe)', () => {
    const cache = new Map();
    const model = fixtureModel();
    layoutCanvasDocument(model, { fontMetrics: metrics(), layoutCache: cache });
    const changed = { ...model, theme: { ...model.theme, someFutureLineHeightScale: 1.4 } };
    const second = layoutCanvasDocument(changed, { fontMetrics: metrics(), layoutCache: cache });
    assert.equal(second.cacheStats.hits, 0, 'an unknown key invalidates every cached block');
});

test('the header/footer page key follows the same policy', () => {
    const base = fixtureModel();
    const signatureOf = theme => createHeaderFooterSignature({ ...base, theme }, 3)({ index: 0, sectionId: 's1', width: 600, height: 500 });
    const reference = signatureOf(base.theme);
    assert.equal(signatureOf({ ...base.theme, pageShadow: 'none', pageBackgroundPaint: '#eee' }), reference, 'paint-only keys do not change the key');
    assert.notEqual(signatureOf({ ...base.theme, bodyFontSize: 20 }), reference, 'a metric key does');
    assert.notEqual(signatureOf({ ...base.theme, someFutureKey: 1 }), reference, 'an unclassified key does');
});

test('runtime guard: no theme key the layout, the display list or the header/footer layout reads is paint-only', () => {
    const reads = new Set();
    const model = fixtureModel();
    model.theme = new Proxy(model.theme, {
        get(target, key, receiver) {
            if (typeof key === 'string') {
                reads.add(key);
            }
            return Reflect.get(target, key, receiver);
        },
        has(target, key) {
            if (typeof key === 'string') {
                reads.add(key);
            }
            return Reflect.has(target, key);
        },
    });

    const cache = new Map();
    const layout = layoutCanvasDocument(model, { fontMetrics: metrics(), layoutCache: cache });
    layoutCanvasDocument(model, { fontMetrics: metrics(), layoutCache: cache });
    const display = buildDisplayList(model, {}, { fontMetrics: metrics() });
    assert.ok(layout.pages.length >= 2, 'the fixture paginates');
    assert.ok(display.commands.some(command => command.type === 'signingField'), 'the header/footer signing field was laid out');
    assert.ok(display.commands.some(command => command.type === 'formControl'), 'the content control was laid out');
    assert.ok(display.commands.some(command => command.noteId), 'the notes were laid out');
    assert.ok(layout.blocks.some(block => block.type === 'table'), 'the table was laid out');

    assert.ok(reads.has('bodyFontSize') && reads.has('bodyFontFamily'), `the guard sees the real reads (${[...reads].join(', ')})`);
    for (const key of reads) {
        assert.ok(!DENIED.has(key), `theme.${key} is read while laying out but is listed as paint-only`);
    }
});

// ---- source scan -------------------------------------------------------------------------------------------------------------------------------------

const ENTRY_POINTS = ['layout/pagination.mjs', 'layout/header-footer-layout.mjs', 'headless-layout-entry.mjs'];

function importsOf(file) {
    const text = fs.readFileSync(file, 'utf8');
    const found = [];
    for (const match of text.matchAll(/(?:import|export)\s[^'"`;]*?from\s*['"]([^'"]+)['"]|import\s*['"]([^'"]+)['"]|import\(\s*['"]([^'"]+)['"]\s*\)/g)) {
        const specifier = match[1] || match[2] || match[3];
        if (specifier && specifier.startsWith('.')) {
            found.push(path.resolve(path.dirname(file), specifier));
        }
    }
    return found.filter(candidate => fs.existsSync(candidate));
}

function closure(entries) {
    const seen = new Set();
    const queue = entries.map(entry => path.resolve(root, entry)).filter(entry => fs.existsSync(entry));
    while (queue.length > 0) {
        const file = queue.pop();
        if (seen.has(file) || file.includes(`${path.sep}__tests__${path.sep}`)) {
            continue;
        }
        seen.add(file);
        queue.push(...importsOf(file));
    }
    return seen;
}

/** Every theme key a module reads: `theme.k`, `theme?.k`, `theme['k']`, `readThemeValue(theme, 'k')` and `const { k, j: x } = ...theme`. */
export function themeReads(text) {
    const keys = new Set();
    for (const match of text.matchAll(/\b\w*[tT]heme\??\.([A-Za-z_]\w*)/g)) {
        keys.add(match[1]);
    }
    for (const match of text.matchAll(/\b\w*[tT]heme\??\.?\[\s*['"`]([A-Za-z_]\w*)['"`]\s*\]/g)) {
        keys.add(match[1]);
    }
    for (const match of text.matchAll(/readThemeValue\(\s*[\w.?]+\s*,\s*['"`](\w+)['"`]/g)) {
        keys.add(match[1]);
    }
    for (const match of text.matchAll(/\{([^{}]*)\}\s*=\s*[\w.?]*[tT]heme\b/g)) {
        for (const part of match[1].split(',')) {
            const name = part.split(':')[0].split('=')[0].trim();
            if (/^[A-Za-z_]\w*$/.test(name)) {
                keys.add(name);
            }
        }
    }
    return keys;
}

test('the scanner recognises dot, optional, bracket, helper and destructuring reads', () => {
    const keys = themeReads(`
        a(theme.one); b(model?.theme?.two); c(theme['three']); d(readThemeValue(theme, 'four', '#fff'));
        const { five, six: alias, seven = 1 } = model.theme;
    `);
    assert.deepEqual([...keys].sort(), ['five', 'four', 'one', 'seven', 'six', 'three', 'two']);
});

test('source scan: no module the layout imports reads a paint-only theme key outside render/', () => {
    const files = closure(ENTRY_POINTS);
    assert.ok(files.size > 20, `the scan walks the import graph (${files.size} files)`);
    const readsByKey = new Map();
    for (const file of files) {
        const relative = path.relative(root, file).split(path.sep).join('/');
        for (const key of themeReads(fs.readFileSync(file, 'utf8'))) {
            readsByKey.set(key, [...(readsByKey.get(key) || []), relative]);
        }
    }

    assert.ok(readsByKey.has('bodyFontSize') && readsByKey.has('bodyFontFamily'), 'the scan is not vacuous: it finds the known metric reads');
    for (const [key, modules] of readsByKey) {
        if (!DENIED.has(key)) {
            continue;
        }

        // A render module reads the HOST'S render theme (engine option), which never reaches the layout cache; only a layout / model / control module is wrong.
        const offenders = modules.filter(module => !module.startsWith('render/'));
        assert.deepEqual(offenders, [], `theme.${key} is paint-only but read outside render/ by ${offenders.join(', ')}`);
    }
});

// ---- fixture -----------------------------------------------------------------------------------------------------------------------------------------

function paragraph(id, runs, order) {
    return { id, sectionId: 's1', type: 'paragraph', order, paragraphProperties: { spacingAfter: 6 }, content: { type: 'paragraph', runs } };
}

function text(id, value) {
    return { id, type: 'text', text: value, marks: [] };
}

function fixtureModel() {
    const cell = (id, value) => ({ id, blocks: [paragraph(`${id}-p`, [text(`${id}-r`, value)], 1)] });
    const table = {
        id: 'tbl',
        sectionId: 's1',
        type: 'table',
        order: 25,
        content: { type: 'table', table: { layout: { cellPadding: 5 }, rows: [{ id: 'r1', cells: [cell('c1', 'Name'), cell('c2', 'Value')] }, { id: 'r2', cells: [cell('c3', 'One'), cell('c4', 'Two')] }] } },
    };
    const control = {
        id: 'cc-run',
        type: 'contentControl',
        marks: [],
        contentControl: { control: { controlId: 'cc', kind: 'plainText', scope: 'inline', placeholderText: 'Customer', isRequired: true, lockContent: false, value: { text: '' }, items: [] }, runs: [] },
    };
    const blocks = [
        paragraph('p1', [text('p1-r', 'Recital '), { id: 'fn-ref', type: 'noteReference', marks: [], noteReference: { noteId: 'note-fn', kind: 'footnote', marker: '1' } }, text('p1-r2', ' continues.'), control], 10),
        ...Array.from({ length: 30 }, (_, index) => paragraph(`q${index}`, [text(`q${index}-r`, `Body paragraph ${index} keeps the pagination of the guard fixture active over several pages.`)], 30 + index)),
        table,
    ];
    blocks.sort((a, b) => a.order - b.order);
    const page = { width: 600, height: 500, marginTop: 64, marginRight: 48, marginBottom: 64, marginLeft: 48, headerDistanceFromTop: 24, footerDistanceFromBottom: 24 };
    return {
        documentId: 'theme-guard',
        pageSettings: page,
        theme: { bodyFontFamily: 'Arial', bodyFontSize: 12, paragraphSpacingAfter: 8, pageBackgroundPaint: '#ffffff', pageShadow: 'none' },
        sections: [{ id: 's1', order: 0, pageSettings: page, properties: {}, blocks }],
        body: { blocks },
        notes: [{ id: 'note-fn', type: 0, sectionId: 's1', marker: '1', referenceIds: ['fn-ref'], blocks: [paragraph('note-fn-body', [text('note-fn-r', 'Footnote body.')], 10)] }],
        headersFooters: [
            { id: 'footer-sign', type: 1, scope: 0, sectionId: 's1', blocks: [paragraph('footer-block', [{ id: 'foot-initial', type: 'signingField', text: '', marks: [], signingField: { uuid: 'field-footer', fieldType: 'initials', submitterUuid: 'signer', boxWidth: 96, boxHeight: 40 } }], 10)] },
            { id: 'header-main', type: 0, scope: 0, sectionId: 's1', blocks: [paragraph('header-block', [text('header-r', 'Header text')], 10)] },
        ],
    };
}

function metrics() {
    return {
        measureRun(request) {
            const fontSize = Number(request.fontSize) || 16;
            const value = String(request.text || '');
            return {
                width: Math.max(1, Array.from(value).reduce((sum, ch) => sum + (/\s/.test(ch) ? fontSize * 0.32 : fontSize * 0.52), 0)),
                ascent: fontSize * 0.8,
                descent: fontSize * 0.2,
                lineHeight: Math.ceil(fontSize * 1.25),
            };
        },
    };
}

