import assert from 'node:assert/strict';
import { existsSync, readdirSync, readFileSync, statSync } from 'node:fs';
import path from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';

// The canvas editor must not reach the legacy DOM WYSIWYG surface (document-editor/runtime/ and document-editor/render/: the render host, the atomic renderer, the editable
// surface ...). Those modules are dead weight kept only until they are deleted (tracked in the plan); a module of the canvas engine or a razor / .cs file that imports
// one would silently pull the whole legacy chain into the shipped bundle again (buildWordListChecker used to do exactly that through core-engine/core-editor.mjs).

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
