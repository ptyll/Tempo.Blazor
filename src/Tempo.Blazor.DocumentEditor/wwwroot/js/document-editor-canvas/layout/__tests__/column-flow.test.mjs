import assert from 'node:assert/strict';
import test from 'node:test';
import { layoutCanvasDocument } from '../pagination.mjs';

test('multi-column text flows through configured columns before paginating', () => {
    const layout = layoutCanvasDocument({
        documentId: 'e3-column-flow',
        pageSettings: pageSettings(),
        theme: theme(),
        sections: [
            {
                id: 'news',
                order: 0,
                pageSettings: pageSettings(),
                properties: {
                    columns: { count: 2, spacing: 28, separatorLine: true },
                },
                blocks: [
                    paragraph('story', repeated('Column layout keeps a readable newspaper measure with stable line wrapping.', 42), 1),
                ],
            },
        ],
    }, { fontMetrics: createDeterministicMetrics() });

    assert.equal(layout.pages[0].columns.length, 2);
    const block = layout.blocks.find(item => item.blockId === 'story');
    assert.ok(block);
    const columns = new Set(block.lines.map(line => Number(line.columnIndex ?? -1)));
    assert.ok(columns.has(0));
    assert.ok(columns.has(1));
    assert.ok(block.lines.some(line => line.rect.x >= layout.pages[0].columns[1].x - 0.001));
});

test('column break starts following content in the next column on the same page', () => {
    const layout = layoutCanvasDocument({
        documentId: 'e3-column-break',
        pageSettings: pageSettings(),
        theme: theme(),
        sections: [
            {
                id: 'columns',
                order: 0,
                pageSettings: pageSettings(),
                properties: {
                    columns: { count: 2, spacing: 24, separatorLine: true },
                },
                blocks: [
                    paragraph('before-break', 'The first column contains a short intro.', 1),
                    {
                        id: 'column-break',
                        type: 'pageBreak',
                        order: 2,
                        sectionId: 'columns',
                        content: { type: 'pageBreak', pageBreak: { breakType: 'column' } },
                    },
                    paragraph('after-break', 'This paragraph begins at the top of the second column.', 3),
                ],
            },
        ],
    }, { fontMetrics: createDeterministicMetrics() });

    const before = layout.blocks.find(item => item.blockId === 'before-break');
    const after = layout.blocks.find(item => item.blockId === 'after-break');
    assert.ok(before);
    assert.ok(after);
    assert.equal(before.pageIndex, 0);
    assert.equal(after.pageIndex, 0);
    assert.equal(after.lines[0].columnIndex, 1);
    assert.ok(after.rect.x >= layout.pages[0].columns[1].x - 0.001);
});

test('newspaper balance distributes short final column content evenly', () => {
    const layout = layoutCanvasDocument({
        documentId: 'e3-balanced-columns',
        pageSettings: pageSettings(),
        theme: theme(),
        sections: [
            {
                id: 'columns',
                order: 0,
                pageSettings: pageSettings(),
                properties: {
                    columns: { count: 2, spacing: 24, separatorLine: true, balance: true },
                },
                blocks: [
                    paragraph('balanced-story', repeated('Balanced columns keep the final page calm and professionally even.', 12), 1),
                ],
            },
        ],
    }, { fontMetrics: createDeterministicMetrics() });

    const block = layout.blocks.find(item => item.blockId === 'balanced-story');
    assert.ok(block);
    const counts = [0, 0];
    for (const line of block.lines) {
        counts[Number(line.columnIndex || 0) || 0] += 1;
    }

    assert.ok(counts[0] > 0, 'The first balanced column should contain lines.');
    assert.ok(counts[1] > 0, 'The second balanced column should contain lines.');
    assert.ok(Math.abs(counts[0] - counts[1]) <= 1, `Expected balanced line counts, got ${counts.join('/')}.`);
    assert.ok(block.lines.some(line => line.rect.x >= layout.pages[0].columns[1].x - 0.001));
});

// Phase 18: paragraphFlowEnd compared only page and bottom, so a paragraph that ended in a LATER COLUMN of the same page reported its end in the earlier column
// whenever that column was lower, and the next paragraph started in the wrong column (or over the text). The end of the flow is the last (page, column, bottom).
test('a paragraph that ends in the next column hands the flow to THAT column: the next paragraph follows it there', () => {
    let spanned = 0;
    for (let words = 1; words <= 30; words += 1) {
        const layout = layoutCanvasDocument({
            documentId: `p18-column-flow-${words}`,
            pageSettings: pageSettings(),
            theme: theme(),
            sections: [{
                id: 'columns',
                order: 0,
                pageSettings: pageSettings(),
                properties: { columns: { count: 2, spacing: 28 } },
                blocks: [
                    paragraph('a', repeated('word word word', words), 1),
                    paragraph('b', repeated('alpha beta gamma delta', 6), 2),
                    paragraph('c', 'Tail.', 3),
                ],
            }],
        }, { fontMetrics: createDeterministicMetrics() });
        const bLines = layout.blocks.filter(block => block.blockId === 'b').flatMap(block => block.lines);
        const places = [...new Set(bLines.map(line => `${line.pageIndex}:${line.columnIndex}`))];
        if (places.length < 2) {
            continue;
        }

        spanned += 1;
        const lastPlace = places.at(-1);
        const lastBottom = Math.max(...bLines.filter(line => `${line.pageIndex}:${line.columnIndex}` === lastPlace)
            .map(line => line.rect.y + line.rect.height));
        const tail = layout.blocks.find(block => block.blockId === 'c').lines[0];
        assert.equal(`${tail.pageIndex}:${tail.columnIndex}`, lastPlace,
            `words=${words}: the tail follows the split paragraph in ${lastPlace}, not in ${tail.pageIndex}:${tail.columnIndex}`);
        assert.ok(tail.rect.y >= lastBottom - 0.5, `words=${words}: the tail (y=${tail.rect.y}) starts below the split paragraph (bottom=${lastBottom})`);
    }

    assert.ok(spanned >= 3, `the sweep must cover paragraphs split across columns (found ${spanned})`);
});

test('a paragraph that ends in column 1 of a page and the next one that starts on the next page first column are laid out in that order', () => {
    // The flow end of a paragraph spanning (page 0, column 1) -> (page 1, column 0) is the later place; a paragraph after it never goes back to page 0.
    let crossed = 0;
    for (let words = 1; words <= 60; words += 1) {
        const layout = layoutCanvasDocument({
            documentId: `p18-page-column-flow-${words}`,
            pageSettings: pageSettings(),
            theme: theme(),
            sections: [{
                id: 'columns',
                order: 0,
                pageSettings: pageSettings(),
                properties: { columns: { count: 2, spacing: 28 } },
                blocks: [
                    paragraph('a', repeated('word word word', words), 1),
                    paragraph('b', repeated('alpha beta gamma delta', 24), 2),
                    paragraph('c', 'Tail.', 3),
                ],
            }],
        }, { fontMetrics: createDeterministicMetrics() });
        const bLines = layout.blocks.filter(block => block.blockId === 'b').flatMap(block => block.lines);
        const places = bLines.map(line => line.pageIndex * 10 + line.columnIndex);
        if (!(Math.min(...places) % 10 === 1 && Math.max(...places) >= 10)) {
            continue;
        }

        crossed += 1;
        const lastPlace = Math.max(...places);
        const tail = layout.blocks.find(block => block.blockId === 'c').lines[0];
        assert.ok(tail.pageIndex * 10 + tail.columnIndex >= lastPlace, `words=${words}: the tail (${tail.pageIndex}:${tail.columnIndex}) is never before the end of the split paragraph (${lastPlace})`);
    }

    assert.ok(crossed >= 1, `the sweep must cover a paragraph from column 1 to the next page (found ${crossed})`);
});

function pageSettings() {
    return {
        width: 420,
        height: 300,
        marginTop: 36,
        marginRight: 36,
        marginBottom: 36,
        marginLeft: 36,
    };
}

function paragraph(id, text, order) {
    return {
        id,
        sectionId: 'columns',
        type: 'paragraph',
        order,
        paragraphProperties: { alignment: 'left', lineSpacing: 1.05 },
        content: {
            type: 'paragraph',
            runs: [{ id: `${id}-run`, type: 'text', text, marks: [] }],
        },
    };
}

function repeated(text, count) {
    return Array.from({ length: count }, () => text).join(' ');
}

function theme() {
    return { bodyFontFamily: 'Aptos, Arial, sans-serif', bodyFontSize: 11, paragraphSpacingAfter: 4 };
}

function createDeterministicMetrics() {
    return {
        measureRun(request) {
            const fontSize = Number(request.fontSize) || 16;
            const text = String(request.text || '');
            return {
                width: Math.max(1, Array.from(text).reduce((sum, ch) => sum + (/\s/.test(ch) ? fontSize * 0.32 : fontSize * 0.5), 0)),
                ascent: fontSize * 0.8,
                descent: fontSize * 0.2,
                lineHeight: Math.ceil(fontSize * 1.2),
            };
        },
    };
}
