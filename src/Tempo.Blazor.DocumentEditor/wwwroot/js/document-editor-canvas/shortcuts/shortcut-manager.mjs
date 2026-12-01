const SHORTCUTS = [
    { key: 'b', ctrl: true, command: 'bold' },
    { key: 'i', ctrl: true, command: 'italic' },
    { key: 'u', ctrl: true, command: 'underline' },
    { key: 'z', ctrl: true, command: 'undo' },
    { key: 'y', ctrl: true, command: 'redo' },
    { key: 'k', ctrl: true, command: 'link', argument: 'https://example.com' },
    // Reset zoom: back to the configured automatic fit (the browser's own Ctrl+0 would reset the page zoom of the whole host).
    { key: '0', code: 'Digit0', ctrl: true, command: 'resetZoom' },
    { key: 'p', ctrl: true, shift: true, palette: true },
];

export function createCanvasShortcutManager(options = {}) {
    const root = options.root || null;
    const input = options.input || null;
    const execCommand = typeof options.execCommand === 'function' ? options.execCommand : null;
    const openCommandPalette = typeof options.openCommandPalette === 'function' ? options.openCommandPalette : null;
    const focusRibbon = typeof options.focusRibbon === 'function' ? options.focusRibbon : null;
    const openVersionsPanel = typeof options.openVersionsPanel === 'function' ? options.openVersionsPanel : null;
    // F3 / Shift+F3 with the focus in the document (phase 18): returns true when a search is active and the host stepped the result.
    const stepFindResult = typeof options.stepFindResult === 'function' ? options.stepFindResult : null;
    let revision = 0;

    function mount() {
        root?.addEventListener?.('keydown', handleKeyDown);
        input?.addEventListener?.('keydown', handleKeyDown);
        root?.setAttribute?.('data-canvas-shortcut-manager', 'enabled');
        return api;
    }

    function destroy() {
        root?.removeEventListener?.('keydown', handleKeyDown);
        input?.removeEventListener?.('keydown', handleKeyDown);
        root?.removeAttribute?.('data-canvas-shortcut-manager');
    }

    function handleKeyDown(event) {
        // Phase 41 (DE-REFLOW-NOTES-BLOCK): the context-menu key and Shift+F10 open the note whose reference marker the caret has just passed in the reading reflow. The engine answers
        // "handled" only then; otherwise Shift+F10 is the ribbon key below and the context-menu key reaches the browser.
        if (isNoteKey(event) && execCommand?.('openNoteAtCaret', { source: 'keyboard', suppressContextMenu: true })?.handled === true) {
            event.preventDefault?.();
            event.stopPropagation?.();
            revision += 1;
            root?.setAttribute?.('data-canvas-shortcut-last', 'open-note');
            root?.setAttribute?.('data-canvas-shortcut-revision', String(revision));
            return;
        }

        if (isRibbonActivation(event)) {
            event.preventDefault?.();
            event.stopPropagation?.();
            revision += 1;
            root?.setAttribute?.('data-canvas-shortcut-last', 'ribbon');
            root?.setAttribute?.('data-canvas-shortcut-revision', String(revision));
            focusRibbon?.();
            return;
        }

        if (isVersionsPanelShortcut(event)) {
            event.preventDefault?.();
            event.stopPropagation?.();
            revision += 1;
            root?.setAttribute?.('data-canvas-shortcut-last', 'versions-panel');
            root?.setAttribute?.('data-canvas-shortcut-revision', String(revision));
            openVersionsPanel?.();
            return;
        }

        const findDirection = findStepDirection(event);
        if (findDirection !== 0 && stepFindResult?.(findDirection) === true) {
            // The browser answers F3 with its own find bar: the key is cancelled once the host took the step.
            event.preventDefault?.();
            event.stopPropagation?.();
            revision += 1;
            root?.setAttribute?.('data-canvas-shortcut-last', 'find-step');
            root?.setAttribute?.('data-canvas-shortcut-revision', String(revision));
            return;
        }

        const shortcut = matchShortcut(event);
        if (!shortcut) {
            return;
        }

        event.preventDefault?.();
        event.stopPropagation?.();
        revision += 1;
        if (shortcut.palette) {
            root?.setAttribute?.('data-canvas-shortcut-last', 'command-palette');
            root?.setAttribute?.('data-canvas-shortcut-revision', String(revision));
            openCommandPalette?.();
            return;
        }

        const result = execCommand?.(shortcut.command, shortcut.argument ?? null);
        root?.setAttribute?.('data-canvas-shortcut-last', shortcut.command);
        root?.setAttribute?.('data-canvas-shortcut-handled', String(result?.handled === true || result?.changed === true));
        root?.setAttribute?.('data-canvas-shortcut-revision', String(revision));
    }

    function snapshot() {
        return {
            enabled: true,
            revision,
            shortcutCount: SHORTCUTS.length,
        };
    }

    const api = {
        mount,
        destroy,
        snapshot,
    };

    return api;
}

// 1 for F3, -1 for Shift+F3, 0 for everything else (a modified F3 belongs to the browser or the OS).
function findStepDirection(event) {
    if (String(event?.key || '') !== 'F3' || event?.ctrlKey === true || event?.altKey === true || event?.metaKey === true) {
        return 0;
    }

    return event?.shiftKey === true ? -1 : 1;
}

// The context-menu key, or Shift+F10 (the keyboard way to the context menu everywhere else): no other modifier.
function isNoteKey(event) {
    if (event?.ctrlKey === true || event?.altKey === true || event?.metaKey === true) {
        return false;
    }

    const key = String(event?.key || '');
    return (key === 'ContextMenu' && event?.shiftKey !== true) || (key === 'F10' && event?.shiftKey === true);
}

function isRibbonActivation(event) {
    const key = String(event?.key || '').toLowerCase();
    const onlyAlt = key === 'alt'
        && event?.altKey === true
        && event?.ctrlKey !== true
        && event?.metaKey !== true
        && event?.shiftKey !== true;

    return key === 'f10' || onlyAlt;
}

function isVersionsPanelShortcut(event) {
    const key = String(event?.key || '').toLowerCase();
    const ctrl = event?.ctrlKey === true || event?.metaKey === true;
    return key === 'v'
        && ctrl
        && event?.altKey === true
        && event?.shiftKey !== true;
}

function matchShortcut(event) {
    const key = String(event?.key || '').toLowerCase();
    const ctrl = event?.ctrlKey === true || event?.metaKey === true;
    const shift = event?.shiftKey === true;
    const alt = event?.altKey === true;
    if (alt) {
        return null;
    }

    return SHORTCUTS.find(shortcut =>
        (shortcut.key === key || (shortcut.code !== undefined && event?.code === shortcut.code))
        && shortcut.ctrl === ctrl
        && (shortcut.shift === true) === shift) || null;
}
