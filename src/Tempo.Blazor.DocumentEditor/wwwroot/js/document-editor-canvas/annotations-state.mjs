// Extracts the comment + revision lists from the engine model for the C# comment rail / revision panel (B3).
// The engine model is the live source of truth; reading it directly lets those panels stop depending on the
// debounced C# document mirror. Comments and revisions already round-trip as the canonical C#
// DocumentComment / DocumentRevision shapes (CanvasDocumentModel.Comments/Revisions), so the returned objects
// deserialize straight into those types. Pure + dependency-free for unit testing.
export function extractAnnotations(model) {
    const m = model && typeof model === 'object' ? model : {};
    return {
        comments: pickList(m.comments, m.Comments),
        revisions: pickList(m.revisions, m.Revisions),
    };
}

// Counts words for the status bar (B6: read live from the engine instead of the C# document mirror, which is no longer kept current per edit).
// This is the TWIN of TmDocumentEditor.CountWords (decision DE-STATUS-COUNTS-ONE-SOURCE); both are asserted against the shared fixture
// tests/TestData/document-editor/word-count-cases.json. The definition:
//   - a word is a run of letters, digits and combining marks inside ONE run text (so "don't" and "e-mail" are two words);
//   - the walk is STRUCTURAL, like EnumerateTextBlocks / EnumerateInlineText in C#: the body blocks, the cells of their tables (recursively) and the blocks of
//     the headers / footers; of a block only its text, field and token runs count - the payload of a drawing, an image or a text box never does;
//   - a field run counts its display text (displayText, fallbackText, then the default of its type; a date has the fixed placeholder 2000-01-01), a token run its
//     displayName.
// Pure + dependency-free for unit testing.
export function countModelWords(model) {
    const root = model && typeof model === 'object' ? model : null;
    if (!root) {
        return 0;
    }

    let count = 0;
    const countBlocks = blocks => {
        for (const block of arrayOf(blocks)) {
            count += countBlock(block);
        }
    };

    const body = root.body ?? root.Body;
    countBlocks(body?.blocks ?? body?.Blocks);
    for (const headerFooter of arrayOf(root.headersFooters ?? root.HeadersFooters)) {
        countBlocks(headerFooter?.blocks ?? headerFooter?.Blocks);
    }

    return count;
}

function arrayOf(value) {
    return Array.isArray(value) ? value : [];
}

function countBlock(block) {
    if (!block || typeof block !== 'object') {
        return 0;
    }

    const content = block.content ?? block.Content ?? block;
    let count = 0;
    for (const run of arrayOf(content.runs ?? content.Runs)) {
        count += countRun(run);
    }

    // A table: rows at content.table.rows (the canvas model) or rows (a bare table block); a cell holds blocks directly or under content.
    const rows = content.table?.rows ?? content.table?.Rows ?? content.rows ?? content.Rows ?? block.rows ?? block.Rows;
    for (const row of arrayOf(rows)) {
        for (const cell of arrayOf(row?.cells ?? row?.Cells)) {
            for (const nested of arrayOf(cell?.blocks ?? cell?.Blocks ?? cell?.content?.blocks ?? cell?.Content?.Blocks)) {
                count += countBlock(nested);
            }
        }
    }

    return count;
}

function countRun(run) {
    const type = String(run?.type ?? run?.Type ?? 'text').toLowerCase();
    if (type === 'field') {
        return countWordsInText(fieldDisplayText(run.field ?? run.Field));
    }

    if (type === 'token') {
        return countWordsInText(tokenDisplayText(run.token ?? run.Token));
    }

    if (type === 'text') {
        return countWordsInText(run?.text ?? run?.Text);
    }

    // drawing / image / text box / math / content control ...: not text of the paragraph.
    return 0;
}

// Letters, digits and combining marks (a decomposed e + U+0301 is one letter). The C# twin enumerates runes and tests the same Unicode categories.
function countWordsInText(text) {
    return typeof text === 'string' ? (text.match(/[\p{L}\p{Nd}\p{M}]+/gu) || []).length : 0;
}

function tokenDisplayText(token) {
    const name = token?.displayName ?? token?.DisplayName;
    return typeof name === 'string' && name.trim().length > 0 ? name : '';
}

// TmDocumentEditor.ResolveFieldDisplayText: DisplayText, then FallbackText, then the default of the field type.
function fieldDisplayText(field) {
    for (const candidate of [field?.displayText, field?.DisplayText, field?.fallbackText, field?.FallbackText]) {
        if (typeof candidate === 'string' && candidate.trim().length > 0) {
            return candidate;
        }
    }

    switch (String(field?.fieldType ?? field?.FieldType ?? '').toLowerCase().replace(/[^a-z]/g, '')) {
        case 'pagenumber':
        case 'pagecount':
            return '1';
        case 'pagexofy':
            return '1 / 1';
        case 'date':
        case 'lastsaved':
            // A fixed placeholder (3 words) on both sides: the real date depends on the culture and the clock.
            return '2000-01-01';
        case 'documenttitle':
            return 'Document title';
        case 'author':
            return 'Author';
        default:
            return '';
    }
}

function pickList(lower, upper) {
    if (Array.isArray(lower)) {
        return lower;
    }
    if (Array.isArray(upper)) {
        return upper;
    }
    return [];
}
