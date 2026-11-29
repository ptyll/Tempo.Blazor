import assert from 'node:assert/strict';
import { existsSync, readdirSync, readFileSync, statSync } from 'node:fs';
import path from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';

// The canvas editor is the only renderer. The legacy DOM WYSIWYG surface (document-editor/runtime/ and document-editor/render/: the render host, the atomic renderer, the
// editable surface ...) was deleted in plan 146c7e1b phase 28 (decision DE-LEGACY-WYSIWYG-JS-REMOVED). These guards keep it deleted: the two directories must not exist, no
// module may import core-engine/render-host.mjs, a module of the canvas engine or a razor / .cs file that reached one would silently pull the legacy chain into the shipped
// bundle again (buildWordListChecker used to do exactly that through core-engine/core-editor.mjs), and document-editor/ may hold no module that nothing loads.

const here = path.dirname(fileURLToPath(import.meta.url));
const jsRoot = path.resolve(here, '..', '..');
const packageRoot = path.resolve(jsRoot, '..', '..');
const FORBIDDEN = [`${path.sep}document-editor${path.sep}runtime${path.sep}`, `${path.sep}document-editor${path.sep}render${path.sep}`];

const IMPORT = /(?:import|export)\s+(?:[^'"()]*?\s+from\s+)?['"]([^'"]+)['"]|import\(\s*['"]([^'"]+)['"]\s*\)/g;

function isForbidden(file) {
    return FORBIDDEN.some(part => file.includes(part));
}

function importsOf(file) {
    const source = readFileSync(file, 'utf8');
    const found = [];
    for (const match of source.matchAll(IMPORT)) {
        const specifier = match[1] ?? match[2];
        if (specifier.startsWith('.')) {
            found.push(path.resolve(path.dirname(file), specifier));
        }
    }
    return found;
}

function closure(roots) {
    const seen = new Set();
    const via = new Map();
    const queue = [...roots];
    while (queue.length > 0) {
        const file = queue.pop();
        if (seen.has(file) || !existsSync(file)) {
            continue;
        }
        seen.add(file);
        for (const next of importsOf(file)) {
            if (!seen.has(next)) {
                via.set(next, file);
                queue.push(next);
            }
        }
    }
    return { seen, via };
}

function walk(dir, extensions, out = []) {
    for (const entry of readdirSync(dir)) {
        if (entry === 'bin' || entry === 'obj' || entry === 'node_modules') {
            continue;
        }
        const full = path.join(dir, entry);
        if (statSync(full).isDirectory()) {
            walk(full, extensions, out);
        } else if (extensions.some(extension => full.endsWith(extension))) {
            out.push(full);
        }
    }
    return out;
}

test('no module reachable from the canvas engine imports the legacy runtime or render surface', () => {
    const roots = [path.join(jsRoot, 'document-editor-canvas', 'interop.mjs'), path.join(jsRoot, 'document-editor-canvas', 'entry.mjs')];
    const { seen, via } = closure(roots);
    assert.ok(seen.size > 50, 'the import walk reached the canvas modules');
    const offenders = [...seen].filter(isForbidden).map(file => `${path.relative(jsRoot, file)} (imported by ${path.relative(jsRoot, via.get(file) ?? '')})`);
    assert.deepEqual(offenders, []);
});

test('every .mjs a razor or .cs file loads is clear of the legacy runtime and render surface', () => {
    const loaded = new Set();
    for (const file of walk(path.join(packageRoot, 'Components'), ['.razor', '.cs'])) {
        const source = readFileSync(file, 'utf8');
        assert.ok(!/document-editor\/(runtime|render)\//.test(source), `${path.relative(packageRoot, file)} must not name a legacy runtime / render module`);
        for (const match of source.matchAll(/_content\/Tempo\.Blazor\.DocumentEditor\/js\/([^"']+\.mjs)/g)) {
            loaded.add(path.join(jsRoot, match[1]));
        }
    }

    assert.ok(loaded.size >= 5, 'the razor files load several modules');
    const { seen } = closure([...loaded]);
    assert.deepEqual([...seen].filter(isForbidden).map(file => path.relative(jsRoot, file)), []);
});

test('the legacy runtime/ and render/ directories and the render host stay deleted', () => {
    for (const directory of ['runtime', 'render']) {
        assert.ok(!existsSync(path.join(jsRoot, 'document-editor', directory)), `document-editor/${directory}/ must not exist (legacy DOM WYSIWYG surface)`);
    }

    assert.ok(!existsSync(path.join(jsRoot, 'document-editor', 'core-engine', 'render-host.mjs')), 'core-engine/render-host.mjs must not exist');
});

test('no module imports core-engine/render-host.mjs', () => {
    const offenders = walk(jsRoot, ['.mjs', '.js'])
        .filter(file => path.resolve(file) !== path.resolve(fileURLToPath(import.meta.url)))
        .filter(file => importsOf(file).some(target => target.endsWith(`${path.sep}render-host.mjs`) || target.endsWith(`${path.sep}render-host`)))
        .map(file => path.relative(jsRoot, file));
    assert.deepEqual(offenders, []);
});

test('document-editor/ holds no module that nothing loads', () => {
    // The walk starts ONLY from non-test canvas files and the .mjs paths a Razor / .cs file loads: a module that only its own test imports (or only another orphan imports)
    // is still dead weight and is reported. Tests of kept modules do not keep a module alive.
    const isTest = file => file.includes(`${path.sep}__tests__${path.sep}`) || file.endsWith('.test.mjs');
    const roots = walk(path.join(jsRoot, 'document-editor-canvas'), ['.mjs', '.js']).filter(file => !isTest(file));
    for (const file of walk(path.join(packageRoot, 'Components'), ['.razor', '.cs']).concat(walk(path.join(packageRoot, 'Services'), ['.cs']))) {
        for (const match of readFileSync(file, 'utf8').matchAll(/_content\/Tempo\.Blazor\.DocumentEditor\/js\/([^"']+\.mjs)/g)) {
            roots.push(path.join(jsRoot, match[1]));
        }
    }

    const { seen } = closure(roots);
    const orphans = walk(path.join(jsRoot, 'document-editor'), ['.mjs', '.js'])
        .filter(file => !isTest(file) && !seen.has(file))
        .map(file => path.relative(jsRoot, file));
    assert.deepEqual(orphans, []);
});
