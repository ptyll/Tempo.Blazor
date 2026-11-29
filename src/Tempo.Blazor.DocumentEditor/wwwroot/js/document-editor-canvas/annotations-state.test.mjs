import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import { extractAnnotations, countModelWords } from './annotations-state.mjs';

test('returns the model comment + revision lists', () => {
    const model = {
        comments: [{ id: 'c1', text: 'hi', status: 'Open' }],
        revisions: [{ id: 'r1', type: 'Insertion', action: 'Pending' }],
    };
    const a = extractAnnotations(model);
    assert.deepEqual(a.comments, model.comments);
    assert.deepEqual(a.revisions, model.revisions);
});

test('missing / empty model yields empty arrays (never null)', () => {
    for (const input of [null, undefined, {}, 'x', 42]) {
        const a = extractAnnotations(input);
        assert.ok(Array.isArray(a.comments) && a.comments.length === 0);
        assert.ok(Array.isArray(a.revisions) && a.revisions.length === 0);
    }
});

test('tolerates PascalCase keys (canonical C# serialisation casing)', () => {
    const a = extractAnnotations({ Comments: [{ id: 'c1' }], Revisions: [{ id: 'r1' }] });
    assert.equal(a.comments.length, 1);
    assert.equal(a.revisions.length, 1);
});

test('lowercase wins over PascalCase when both present', () => {
    const a = extractAnnotations({ comments: [{ id: 'lower' }], Comments: [{ id: 'upper' }] });
    assert.equal(a.comments[0].id, 'lower');
});

test('countModelWords counts run text across body blocks (incl. nested cells)', () => {
    const model = {
        body: {
            blocks: [
                { content: { runs: [{ type: 'text', text: 'Hello world' }, { type: 'text', text: ' again' }] } },
                {
                    type: 'table',
                    rows: [{ cells: [{ content: { blocks: [{ content: { runs: [{ text: 'cell text here' }] } }] } }] }],
                },
            ],
        },
    };
    // "Hello world again" (3) + "cell text here" (3) = 6
    assert.equal(countModelWords(model), 6);
});

test('countModelWords returns 0 for empty / missing body', () => {
    assert.equal(countModelWords(null), 0);
    assert.equal(countModelWords({}), 0);
    assert.equal(countModelWords({ body: { blocks: [{ content: { runs: [{ text: '   ' }] } }] } }), 0);
});

test('countModelWords uses the C# definition (runs of letters and digits per run) - the one word count of the status bar', () => {
    // Twin of TmDocumentEditor.CountWords(string): "don't" is 2, "e-mail" is 2, "3.14" is 2, punctuation-only runs add nothing.
    const model = { body: { blocks: [{ content: { runs: [{ text: "don't e-mail 3.14 - ... " }, { text: 'Čeština žluťoučký' }] } }] } };
    assert.equal(countModelWords(model), 2 + 2 + 2 + 2);
});

test('countModelWords counts the headers and footers too (the C# counter does)', () => {
    const model = {
        body: { blocks: [{ content: { runs: [{ text: 'one two' }] } }] },
        headersFooters: [{ blocks: [{ content: { runs: [{ text: 'page footer text' }] } }] }],
    };
    assert.equal(countModelWords(model), 5);
});

test('countModelWords counts the display text of field and token runs like the C# counter (fallback text, then the type default)', () => {
    const model = {
        body: { blocks: [{ content: { runs: [
            { type: 'field', field: { fieldType: 'PageXOfY', fallbackText: '2 / 7' } },
            { type: 'field', field: { fieldType: 'PageXOfY' } },
            { type: 'field', field: { fieldType: 'Author' } },
            { type: 'token', token: { displayName: 'Customer name' } },
            { type: 'text', text: 'plain words' },
        ] } }] },
    };
    // 2 / 7 -> 2 ; default 1 / 1 -> 2 ; Author -> 1 ; Customer name -> 2 ; plain words -> 2
    assert.equal(countModelWords(model), 9);
});

// ONE definition of the status bar word count, asserted twice: here (countModelWords over the canvas model) and in the xUnit test
// TmDocumentEditorWordCountParityTests (TmDocumentEditor.CountWords over a DocumentEditorDocument). Both build their model from the neutral spec of the shared fixture.
const fixturePath = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../../../../tests/TestData/document-editor/word-count-cases.json');
const fixture = JSON.parse(readFileSync(fixturePath, 'utf8'));

function runFromSpec(inline, index) {
    switch (inline.t) {
        case 'text': return { id: `r${index}`, type: 'text', text: inline.text };
        case 'field': return { id: `r${index}`, type: 'field', field: { fieldType: inline.fieldType, fallbackText: inline.fallbackText, displayText: inline.displayText } };
        case 'token': return { id: `r${index}`, type: 'token', token: { key: 'token', displayName: inline.displayName } };
        // A drawing / text box payload: its text (and the paragraphs of its text box) is never part of the count.
        case 'drawing': return { id: `r${index}`, type: 'drawing', drawing: { kind: 'textBox', text: inline.text, altText: inline.text, textBox: { blocks: [paragraphFromSpec([{ t: 'text', text: inline.text }])] } } };
        default: throw new Error(`unknown inline kind ${inline.t}`);
    }
}

function paragraphFromSpec(inlines) {
    return { id: 'p', type: 'paragraph', content: { type: 'paragraph', runs: inlines.map(runFromSpec) } };
}

function modelFromSpec(spec) {
    return {
        body: {
            blocks: spec.body.map(item => Array.isArray(item)
                ? paragraphFromSpec(item)
                : { id: 't', type: 'table', content: { type: 'table', table: { rows: item.table.map(row => ({ cells: row.map(cell => ({ blocks: cell.map(paragraphFromSpec) })) })) } } }),
        },
        headersFooters: (spec.headers || []).map(header => ({ blocks: header.map(paragraphFromSpec) })),
    };
}

for (const spec of fixture.cases) {
    test(`word count fixture: ${spec.name}`, () => {
        assert.equal(countModelWords(modelFromSpec(spec)), spec.expected);
    });
}
