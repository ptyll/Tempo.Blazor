import test from 'node:test';
import assert from 'node:assert/strict';
import {
    REFLOW_MAX_SCALE,
    REFLOW_MIN_SCALE,
    applyCanvasViewCommand,
    createCanvasViewState,
    isCanvasViewModeCommand,
    queryCanvasViewCommandState,
    viewPresentation,
} from '../view-modes.mjs';
import { buildFormattingState } from '../../format-state.mjs';

// Redesign 146c7e1b, phase 31 (decision DE-PHONE-READING-REFLOW): the reflow is a flag of the VIEW state next to the zoom. Entering it is a text scale of 1
// with no automatic fit; the paged zoom commands leave it; the reader's text-size commands (pinch, buttons) stay in it.

const PAGED_METRICS = { pageWidth: 794, pageHeight: 1123, viewportWidth: 390, viewportHeight: 700, paddingInline: 16, textColumnWidth: 650, marginLeft: 72, autoFitMode: 'narrow' };

test('a fresh view state is not a reflow, and the flag is normalized', () => {
    assert.equal(createCanvasViewState().reflow.active, false);
    assert.equal(createCanvasViewState({ reflow: { active: true } }).reflow.active, true);
    assert.equal(createCanvasViewState({ reflow: true }).reflow.active, true);
    assert.equal(createCanvasViewState({ reflow: 'yes' }).reflow.active, false, 'only a real true / { active: true } is a reflow');
});

test('enterReflow: reflow on, text scale 1, no automatic fit, reported as a view change; entering it twice changes nothing', () => {
    const fitted = createCanvasViewState({ zoom: { preset: 'fitWidth', scale: 0.4, autoFit: 'narrow' } });
    const entered = applyCanvasViewCommand(fitted, 'enterReflow', null, PAGED_METRICS);

    assert.equal(entered.handled, true);
    assert.equal(entered.viewChanged, true);
    assert.equal(entered.state.reflow.active, true);
    assert.equal(entered.state.zoom.scale, 1);
    assert.equal(entered.state.zoom.autoFit, 'off');
    assert.equal(entered.state.zoom.preset, 'custom');
    assert.equal(entered.operation, 'reflow');

    const again = applyCanvasViewCommand(entered.state, 'enterReflow', null, PAGED_METRICS);
    assert.equal(again.handled, true);
    assert.equal(again.viewChanged, false);
});

test('enterReflow from a paged 100 percent is still a change: only the reflow flag differs', () => {
    const paged100 = createCanvasViewState({ zoom: { preset: 'custom', scale: 1, autoFit: 'off' } });
    const entered = applyCanvasViewCommand(paged100, 'enterReflow', null, PAGED_METRICS);
    assert.equal(entered.viewChanged, true);
    assert.equal(entered.state.reflow.active, true);
});

test('the paged zoom commands LEAVE the reflow and compute their scale from the paged page', () => {
    const reflow = applyCanvasViewCommand(createCanvasViewState(), 'enterReflow', null, PAGED_METRICS).state;

    const fitWidth = applyCanvasViewCommand(reflow, 'fitWidth', null, PAGED_METRICS);
    assert.equal(fitWidth.state.reflow.active, false);
    assert.equal(fitWidth.state.zoom.preset, 'fitWidth');
    assert.ok(fitWidth.state.zoom.scale < 0.5, 'the page is fitted to the 390 px column again');
    assert.equal(fitWidth.viewChanged, true);

    const reset = applyCanvasViewCommand(reflow, 'resetZoom', null, PAGED_METRICS);
    assert.equal(reset.state.reflow.active, false);
    assert.equal(reset.state.zoom.autoFit, 'narrow', 'Fit page is the configured automatic fit');
    assert.ok(reset.state.zoom.scale < 0.5);

    const textColumn = applyCanvasViewCommand(reflow, 'fitTextColumn', null, PAGED_METRICS);
    assert.equal(textColumn.state.reflow.active, false);
    assert.ok(textColumn.state.zoom.scale > 0.5 && textColumn.state.zoom.scale < 0.65);

    for (const command of ['fitPage', 'multiplePages']) {
        assert.equal(applyCanvasViewCommand(reflow, command, null, PAGED_METRICS).state.reflow.active, false, `${command} leaves the reflow`);
    }
});

test('exitReflow: back to the paged page at a reader 100 percent (the 100 % entry of the zoom pill)', () => {
    const reflow = applyCanvasViewCommand(createCanvasViewState(), 'enterReflow', null, PAGED_METRICS).state;
    const pinched = applyCanvasViewCommand(reflow, 'pinchZoom', { scaleDelta: 1.5 }, PAGED_METRICS).state;
    const exited = applyCanvasViewCommand(pinched, 'exitReflow', null, PAGED_METRICS);

    assert.equal(exited.state.reflow.active, false);
    assert.equal(exited.state.zoom.scale, 1);
    assert.equal(exited.state.zoom.autoFit, 'off');
    assert.equal(exited.viewChanged, true);

    const notInReflow = applyCanvasViewCommand(createCanvasViewState(), 'exitReflow', null, PAGED_METRICS);
    assert.equal(notInReflow.handled, true);
    assert.equal(notInReflow.viewChanged, false, 'leaving a reflow that is not on changes nothing');
});

test('the automatic fit observer does not leave the reflow: applyAutoFit is a no-op while the fit is off', () => {
    const reflow = applyCanvasViewCommand(createCanvasViewState(), 'enterReflow', null, PAGED_METRICS).state;
    const result = applyCanvasViewCommand(reflow, 'applyAutoFit', null, PAGED_METRICS);
    assert.equal(result.state.reflow.active, true);
    assert.equal(result.viewChanged, false);
});

test('the reader text-size commands stay in the reflow and are clamped to the readable range', () => {
    const reflow = applyCanvasViewCommand(createCanvasViewState(), 'enterReflow', null, PAGED_METRICS).state;

    const larger = applyCanvasViewCommand(reflow, 'pinchZoom', { scaleDelta: 1.5 }, PAGED_METRICS);
    assert.equal(larger.state.reflow.active, true);
    assert.equal(larger.state.zoom.scale, 1.5);
    assert.equal(larger.viewChanged, true);

    const huge = applyCanvasViewCommand(reflow, 'pinchZoom', { scaleDelta: 9 }, PAGED_METRICS);
    assert.equal(huge.state.zoom.scale, REFLOW_MAX_SCALE);
    const tiny = applyCanvasViewCommand(reflow, 'pinchZoom', { scaleDelta: 0.1 }, PAGED_METRICS);
    assert.equal(tiny.state.zoom.scale, REFLOW_MIN_SCALE);

    const stepped = applyCanvasViewCommand(reflow, 'zoomIn', null, PAGED_METRICS);
    assert.equal(stepped.state.reflow.active, true);
    assert.ok(stepped.state.zoom.scale > 1);
    assert.equal(stepped.state.zoom.autoFit, 'off');
});

test('the reflow commands are view commands, the state reports the flag and the format state carries it to the host', () => {
    for (const command of ['enterReflow', 'exitReflow', 'setReflow']) {
        assert.equal(isCanvasViewModeCommand(command), true, command);
    }

    const reflow = applyCanvasViewCommand(createCanvasViewState(), 'setReflow', { active: true }, PAGED_METRICS).state;
    assert.equal(reflow.reflow.active, true);
    const query = queryCanvasViewCommandState(reflow);
    assert.equal(query.view.reflow.active, true);
    assert.equal(query.view.zoomReflow, true);
    assert.equal(query.commands.enterReflow.active, true);

    const off = applyCanvasViewCommand(reflow, 'setReflow', { active: false }, PAGED_METRICS).state;
    assert.equal(off.reflow.active, false);

    assert.equal(buildFormattingState({ commands: query.commands, view: query.view }).zoomReflow, true);
    assert.equal(buildFormattingState({ view: queryCanvasViewCommandState(createCanvasViewState()).view }).zoomReflow, false);
    assert.equal(buildFormattingState(null).zoomReflow, false);
});

test('the presentation of a reflow: no gap between the galley chunks and no page frame', () => {
    const paged = viewPresentation(createCanvasViewState());
    assert.equal(paged.rootGap, 24);

    const reflow = viewPresentation(applyCanvasViewCommand(createCanvasViewState(), 'enterReflow', null, PAGED_METRICS).state);
    assert.equal(reflow.reflow, true);
    assert.equal(reflow.rootGap, 0);
    assert.equal(reflow.pageShadow, 'none');
    assert.equal(reflow.pageBorder, 'none');
    assert.equal(reflow.rootPaddingInline, 0, 'the galley is edge to edge');
    assert.equal(paged.rootPaddingInline, undefined, 'the paged page keeps the stage padding');
});
