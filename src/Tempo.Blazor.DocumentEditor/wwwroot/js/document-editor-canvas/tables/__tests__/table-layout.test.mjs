import assert from 'node:assert/strict';
import test from 'node:test';
import { buildDisplayList } from '../../render/display-list.mjs';
import { layoutCanvasDocument } from '../../layout/pagination.mjs';

test('canvas table layout renders cells, text and caret stops inside cell content', () => {
    const model = createTableModel();
    const layout = layoutCanvasDocument(model, { fontMetrics: createDeterministicMetrics() });
    const table = layout.blocks.find(block => block.type === 'table');
    const nested = layout.blocks.filter(block => block.cell?.tableId === 'table-14');
    const display = buildDisplayList(model, { pageSettings: model.pageSettings }, { fontMetrics: createDeterministicMetrics() });

    assert.ok(table);
    assert.equal(table.table.rowCount, 2);
    assert.equal(table.table.columnCount, 2);
    assert.equal(table.table.cells.length, 4);
    assert.equal(nested.length, 4);
    assert.ok(nested.every(block => block.rect.x >= table.rect.x));
    assert.ok(nested.every(block => block.rect.x + block.rect.width <= table.rect.x + table.rect.width));
    assert.ok(nested.every(block => block.caretStops.length > 0));
    assert.ok(display.commands.filter(command => command.type === 'tableCell').length >= 4);
    assert.ok(display.commands.some(command => command.type === 'textRun' && command.blockId === 'table-14-r1c1-p'));
});

// Phase 18: a centre / right aligned table cell paints its text where its caret stops are (the alignment shift was applied twice to the segments, which put the
// text of a centred cell to the right and the text of a right aligned cell off the cell).
test('the text of a centre and a right aligned cell sits at its caret stops and inside the cell content rectangle', () => {
    const model = createTableModel();
    const row = model.body.blocks[0].content.table.rows[1];
    row.cells[0].blocks[0].paragraphProperties.alignment = 'center';
    row.cells[1].blocks[0].paragraphProperties.alignment = 'right';
    const layout = layoutCanvasDocument(model, { fontMetrics: createDeterministicMetrics() });
    const table = layout.blocks.find(block => block.type === 'table');

    for (const cellId of ['table-14-r2c1', 'table-14-r2c2']) {
        const nested = layout.blocks.find(block => block.blockId === `${cellId}-p`);
        const cellLayout = table.table.cells.find(item => item.cellId === cellId);
        const first = nested.segments[0];
        const last = nested.segments[nested.segments.length - 1];
        const startStop = nested.caretStops.find(stop => stop.offset === 0);
        const endStop = nested.caretStops.reduce((best, stop) => (stop.offset >= best.offset ? stop : best), nested.caretStops[0]);

        assert.ok(Math.abs(first.rect.x - startStop.rect.x) <= 1, `${cellId}: text x ${first.rect.x} vs caret x ${startStop.rect.x}`);
        assert.ok(Math.abs(last.rect.x + last.rect.width - endStop.rect.x) <= 1, `${cellId}: text end ${last.rect.x + last.rect.width} vs end caret ${endStop.rect.x}`);
        assert.ok(first.rect.x >= cellLayout.contentRect.x - 0.5, `${cellId}: the text starts inside the content rectangle`);
        assert.ok(last.rect.x + last.rect.width <= cellLayout.contentRect.x + cellLayout.contentRect.width + 0.5, `${cellId}: the text ends inside the content rectangle`);
    }

    // the right aligned cell ends at the right edge of its content rectangle
    const rightCell = table.table.cells.find(item => item.cellId === 'table-14-r2c2');
    const rightNested = layout.blocks.find(block => block.blockId === 'table-14-r2c2-p');
    const rightEnd = rightNested.segments.at(-1).rect.x + rightNested.segments.at(-1).rect.width;
    assert.ok(Math.abs(rightEnd - (rightCell.contentRect.x + rightCell.contentRect.width)) <= 1, 'right aligned: the text ends at the right edge of the cell content');
});

function createTableModel() {
    return {
        documentId: 'phase-14-table-layout-test',
        pageSettings: { width: 720, height: 960, marginTop: 72, marginRight: 72, marginBottom: 72, marginLeft: 72 },
        theme: { bodyFontFamily: 'Aptos, Arial, sans-serif', bodyFontSize: 11 },
        body: {
            blocks: [{
                id: 'table-14',
                type: 'table',
                order: 1,
                content: {
                    type: 'table',
                    table: {
                        layout: { cellPadding: 6, backgroundColor: 'rgba(248, 250, 252, 0.9)' },
                        rows: [
                            { id: 'row-1', cells: [cell('table-14-r1c1', 'Header A', true), cell('table-14-r1c2', 'Header B', true)] },
                            { id: 'row-2', cells: [cell('table-14-r2c1', 'Wrapped value for left cell'), cell('table-14-r2c2', 'Right value')] },
                        ],
                    },
                },
            }],
        },
    };
}

function cell(id, text, isHeader = false) {
    return {
        id,
        columnSpan: 1,
        rowSpan: 1,
        isHeader,
        merge: { isOrigin: true },
        backgroundColor: isHeader ? 'rgba(226, 232, 240, 0.84)' : null,
        verticalAlignment: 'top',
        padding: 6,
        blocks: [{
            id: `${id}-p`,
            type: 'paragraph',
            order: 1,
            paragraphProperties: { alignment: isHeader ? 1 : 0, lineSpacing: 1.1 },
            content: { type: 'paragraph', runs: [{ id: `${id}-run`, type: 'text', text, marks: [] }] },
        }],
    };
}

function createDeterministicMetrics() {
    return {
        measureRun(request) {
            const fontSize = Number(request.fontSize) || 16;
            const text = String(request.text || '');
            return {
                width: Math.max(1, text.length * fontSize * 0.52),
                ascent: fontSize * 0.8,
                descent: fontSize * 0.2,
                lineHeight: Math.ceil(fontSize * 1.25),
            };
        },
    };
}
