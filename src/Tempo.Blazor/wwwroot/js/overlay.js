// A panel's own promotion goes through the shared top-layer helper, not a raw showPopover():
// promote() re-raises every pinned toast container afterwards, so a toast already on screen stays
// above a popup opened later. A modal date/date-time/date-range popup (TrapFocus) reaches the top
// layer through this module, never through TopLayerInterop, so this is the only place that can.
import { promote as promoteToTopLayer, flushStaleBoxes } from './tm-top-layer.js';

// Shared floating-layer engine for TmOverlayPanel.
//
// Panels are rendered with `popover="manual"`: while closed they are display:none, and
// showPopover() puts them into the browser TOP LAYER — above every z-index stacking context and,
// crucially, outside every ancestor's overflow/transform clipping. A dropdown inside a modal body
// or a scrolling form column can no longer be clipped or scrolled away from its anchor.
//
// The top layer is also what makes fixed positioning exact here: a top-layer element's containing
// block is always the viewport, so getBoundingClientRect() coordinates map 1:1 onto top/left.
//
// FALLBACK — where the Popover API is missing, the panel is still position:fixed but an ancestor
// with transform/filter/perspective/contain/will-change becomes its containing block instead of
// the viewport (.tm-modal is exactly that — it animates in with transform: scale(...)). The
// fallback path therefore walks ancestors, subtracts that box's origin, and measures usable space
// against that box, mirroring what TmUserPicker.razor.js has always done.
//
// A module imported from the same URL is shared by every panel on the page, so all per-panel
// state lives in `tracked` and the scroll/resize/dismiss listeners are bound once for all of
// them. `tracked` is keyed by a STRING the component owns, not by the element: Blazor resolves an
// ElementReference through a document query, and by the time a closing panel is released its
// element is already detached — the query returns null, so an element-keyed map could never be
// cleaned up.
//
// resolvePlacement is pure math (rects in, position out) so the flip/shift rules are exercised by
// Node tests without a DOM — see wwwroot/js/__tests__/overlay.test.mjs.

const OPEN_CLASS = 'tm-overlay-panel--open';
const PLACEMENT_ATTR = 'data-tm-placement';
const FALLBACK_ATTR = 'data-tm-overlay-fallback';

// Elements the browser itself moves focus to on mousedown (mirrors tm-focus-trap.js's list).
// An outside pointerdown landing anywhere else leaves focus nowhere — or on a node the closing
// panel is about to destroy — so the anchor takes it back instead.
const FOCUSABLE = [
    'a[href]', 'button:not([disabled])', 'textarea:not([disabled])',
    'input:not([disabled]):not([type="hidden"])', 'select:not([disabled])',
    'audio[controls]', 'video[controls]', '[contenteditable]:not([contenteditable="false"])',
    '[tabindex]:not([tabindex="-1"])'
].join(',');

const tracked = new Map();
// Per-KEY open sequence (m2): every open() bumps the key's counter and stamps the entry with it,
// and the first-visibility report carries the stamping open's number. The map survives close()
// on purpose — the C# side (TmOverlayPanel._openSeq) never resets either, so both counters stay
// 1:1 across close/reopen cycles of the same panel and a report of an EARLIER open is
// recognizably stale. Keyed (not one module counter) so independent panels never share numbers.
const openSeqByKey = new Map();
let listenersBound = false;
let resizeObserver = null;
let frame = 0;

function nextOpenSeq(key) {
    const seq = (openSeqByKey.get(key) ?? 0) + 1;
    openSeqByKey.set(key, seq);
    return seq;
}

const supportsPopover = typeof HTMLElement !== 'undefined'
    && typeof HTMLElement.prototype.showPopover === 'function';

function clamp(value, min, max) {
    return Math.min(Math.max(value, min), Math.max(min, max));
}

const OPPOSITE = { top: 'bottom', bottom: 'top', left: 'right', right: 'left' };

// ── Viewport read ───────────────────────────────────────────────────────────
// The VISIBLE viewport drives placement, so an on-screen keyboard shrinking the visible
// height (visualViewport) flips/clamps a panel into view instead of opening it under the
// keyboard. A transient degenerate visualViewport — the 1×1 metrics emulation Chromium applies
// during a full-page screenshot capture — is ignored in favour of the layout viewport.
// `win` is injectable so the Node tests can drive this without a DOM.
export function readViewport(win = typeof window !== 'undefined' ? window : undefined) {
    if (!win) {
        return { width: 0, height: 0, left: 0, top: 0 };
    }
    const vv = win.visualViewport;
    if (vv && vv.width >= 2 && vv.height >= 2) {
        return {
            width: vv.width,
            height: vv.height,
            left: vv.offsetLeft || 0,
            top: vv.offsetTop || 0,
        };
    }
    return { width: win.innerWidth, height: win.innerHeight, left: 0, top: 0 };
}

// ── Pure placement math ─────────────────────────────────────────────────────
// anchor: {top,left,right,bottom,width,height} VISIBLE-viewport-space rect (layout rect minus
// visualViewport.offsetLeft/offsetTop — getBoundingClientRect is layout-viewport space, while
// the visible viewport the placement reasons about can be panned/zoomed away from it).
// size:   {width,height} measured panel size.
// options:{placement,align,offset,margin,flip,shift,viewWidth,viewHeight}
// Returns {x,y,side} — visible-viewport-space coordinates and the resolved (post-flip) side.
export function resolvePlacement(anchor, size, options) {
    const placement = options.placement ?? 'bottom';
    const align = options.align ?? 'start';
    const offset = options.offset ?? 4;
    const margin = options.margin ?? 8;
    const flip = options.flip !== false;
    const shift = options.shift !== false;
    const viewW = options.viewWidth;
    const viewH = options.viewHeight;

    const room = {
        top: anchor.top - margin - offset,
        bottom: viewH - anchor.bottom - margin - offset,
        left: anchor.left - margin - offset,
        right: viewW - anchor.right - margin - offset,
    };

    let side = placement;
    if (flip) {
        let needMain = (side === 'top' || side === 'bottom') ? size.height : size.width;
        // flipMinRoom: a panel that is capped to the room it gets (constrainHeight) only needs a USEFUL amount of room, not its natural
        // height - it keeps the preferred side as long as that side offers at least flipMinRoom pixels, and flips only below that.
        if (options.flipMinRoom > 0) {
            needMain = Math.min(needMain, options.flipMinRoom);
        }
        const opposite = OPPOSITE[side];
        // Flip only when the preferred side lacks room AND the opposite side is strictly better:
        // an equally cramped opposite side must not flip the panel away from where the anchor is.
        if (room[side] < needMain && room[opposite] > room[side]) {
            side = opposite;
        }
    }

    let x;
    let y;
    if (side === 'bottom' || side === 'top') {
        // constrainHeight caps the panel to the room on its side AFTER placement (place()), so the position must be computed for the
        // CAPPED height: with the natural height the main-axis safety clamp below would pull a tall panel back over its own anchor.
        const height = options.constrainHeight === true
            ? Math.min(size.height, Math.max(room[side], 0))
            : size.height;
        y = side === 'bottom' ? anchor.bottom + offset : anchor.top - offset - height;
        x = align === 'end' ? anchor.right - size.width
            : align === 'center' ? anchor.left + (anchor.width - size.width) / 2
                : anchor.left;
        if (shift) {
            x = clamp(x, margin, viewW - margin - size.width);
            // Safety clamp on the main axis too: a panel taller than the viewport must not escape
            // at the top. When the panel fits, this is a no-op (the resolved y already lies inside).
            y = clamp(y, margin, viewH - margin - height);
        }
    } else {
        x = side === 'right' ? anchor.right + offset : anchor.left - offset - size.width;
        y = align === 'end' ? anchor.bottom - size.height
            : align === 'center' ? anchor.top + (anchor.height - size.height) / 2
                : anchor.top;
        if (shift) {
            y = clamp(y, margin, viewH - margin - size.height);
            x = clamp(x, margin, viewW - margin - size.width);
        }
    }

    return { x, y, side };
}

// ── Pure visibility math ────────────────────────────────────────────────────
// True while any part of the anchor rect intersects the viewport. Exported so the Node tests
// can pin the edges; place() hides the panel when this goes false — a clamped panel hanging
// off an anchor that scrolled away reads as a detached artifact, not a positioned one.
export function anchorIntersectsViewport(anchor, viewWidth, viewHeight) {
    return anchor.bottom > 0
        && anchor.top < viewHeight
        && anchor.right > 0
        && anchor.left < viewWidth;
}

// ── Fallback containing-block walk (no Popover API) ─────────────────────────
function establishesContainingBlock(cs) {
    return (
        (cs.transform && cs.transform !== 'none') ||
        (cs.perspective && cs.perspective !== 'none') ||
        (cs.filter && cs.filter !== 'none') ||
        (cs.backdropFilter && cs.backdropFilter !== 'none') ||
        /transform|perspective|filter/.test(cs.willChange || '') ||
        /paint|layout|strict|content/.test(cs.contain || '')
    );
}

// The box a fixed descendant is positioned against: its PADDING box, hence the border correction.
// Null means the viewport.
function containingBlockOf(element) {
    let node = element.parentElement;
    while (node) {
        const cs = getComputedStyle(node);
        if (establishesContainingBlock(cs)) {
            const rect = node.getBoundingClientRect();
            return {
                top: rect.top + (parseFloat(cs.borderTopWidth) || 0),
                left: rect.left + (parseFloat(cs.borderLeftWidth) || 0),
                bottom: rect.bottom - (parseFloat(cs.borderBottomWidth) || 0),
                right: rect.right - (parseFloat(cs.borderRightWidth) || 0),
            };
        }
        node = node.parentElement;
    }
    return null;
}

// ── Placement driver ────────────────────────────────────────────────────────
function resolveAnchor(entry) {
    const { panel, anchor } = entry;
    if (anchor && anchor.isConnected) {
        return anchor;
    }
    // No (or stale) explicit anchor: the trigger-then-panel sibling layout is the convention of
    // every built-in consumer, so the previous element sibling is the natural anchor.
    const sibling = panel.previousElementSibling;
    return sibling ?? null;
}

// Measure + resolve + write in one step, so the whole pipeline is exercised by the Node tests
// through stub elements. `options` is the placement contract — {anchor, placement, align, offset,
// margin, flip, shift, matchAnchorWidth, originLeft, originTop} — the same vocabulary the
// TmOverlayPanel parameters use; there are no aliases (cluster-B 9). The returned
// {x, y, side, anchorRect, view} lets place() run its visibility and constrainHeight passes.
export function positionFloating(panel, options = {}, win) {
    const anchorEl = options.anchor && options.anchor.isConnected
        ? options.anchor
        : panel.previousElementSibling;
    if (!anchorEl) {
        return null;
    }

    const anchorRect = anchorEl.getBoundingClientRect();
    const view = readViewport(win);

    // A transient degenerate viewport — the 1×1 metrics emulation Chromium applies during a
    // full-page screenshot capture, or a mid-animation mobile keyboard collapse — must not
    // park or dismiss anything: the placement math is meaningless at that size, and the next
    // real resize pass re-runs place() anyway. It is decided BEFORE any inline style is touched,
    // so the skipped pass leaves the panel exactly as the previous real pass left it.
    if (view.width < 2 || view.height < 2) {
        return null;
    }

    // matchAnchorWidth must write BEFORE measuring (N324): the panel's own min-width can exceed
    // the anchor width (TmMultiColumnComboBox's 320px panel under a 240px trigger) and only a
    // real offsetWidth read after the write resolves the RENDERED width the align/shift/clamp
    // math must use — otherwise a min-width-clamped panel overflows the viewport edge.
    if (options.matchAnchorWidth) {
        panel.style.width = `${anchorRect.width}px`;
    } else {
        // The option may have flipped off while the panel is open (update()) — the inline width
        // written by an earlier pass would otherwise survive as a stale override of the CSS class.
        panel.style.width = '';
    }

    // Measure the LAYOUT box, not getBoundingClientRect: a transform on the panel's open
    // animation scales the rect (e.g. .tm-popover__body grows from scale(0.95)) and place()
    // runs at t≈0 — the mis-measurement would then stick for the panel's whole open life.
    // offsetWidth/offsetHeight ignore transforms. translate-only openers (tm-fade-in) never
    // touched the measurement, but they don't mind the switch either.
    //
    // N318: the height must be the NATURAL one, not the one our own previous inline cap left (a
    // shrunk cap would never regrow, and the flip decision would reason about the capped size).
    // The cap is NOT cleared to measure it: clearing max-height makes a scrolled panel as tall as its
    // content, the browser clamps its scrollTop to 0, and since the panel's own scroll event schedules
    // the next pass a tall capped menu could never be scrolled (Import JSON, the last entry of the
    // Wireframe "More" menu, stayed below the fold). A box capped by our inline max-height reports its content through
    // scrollHeight, so the natural height is that plus the border/scrollbar chrome, limited by the
    // STYLESHEET cap the entry captured at open() (cssMaxHeight) — the same ceiling the cap itself
    // is clamped to.
    let height = panel.offsetHeight;
    if (panel.style.maxHeight !== '' && panel.scrollHeight > panel.clientHeight) {
        const natural = panel.scrollHeight + (panel.offsetHeight - panel.clientHeight);
        height = Number.isNaN(options.cssMaxHeight) || options.cssMaxHeight === undefined
            ? natural
            : Math.max(height, Math.min(natural, options.cssMaxHeight));
    }
    const size = { width: panel.offsetWidth, height };

    // Anchor rects are LAYOUT-viewport coordinates (getBoundingClientRect); the visible
    // viewport can be panned away from the layout viewport (visualViewport.offsetLeft/Top,
    // always >= 0 when panned). Placement, visibility and constrainHeight all reason in
    // VISIBLE space, so translate the rect; positions are written back in layout space below
    // (+offset), where the top layer's fixed coordinates live.
    const anchor = {
        top: anchorRect.top - view.top,
        bottom: anchorRect.bottom - view.top,
        left: anchorRect.left - view.left,
        right: anchorRect.right - view.left,
        width: anchorRect.width,
        height: anchorRect.height,
    };

    const result = resolvePlacement(anchor, size, {
        placement: options.placement,
        align: options.align,
        offset: options.offset,
        margin: options.margin,
        flip: options.flip,
        shift: options.shift,
        constrainHeight: options.constrainHeight,
        flipMinRoom: options.flipMinRoom,
        viewWidth: view.width,
        viewHeight: view.height,
    });

    // Fallback path (no Popover API): coordinates are relative to the fallback containing block,
    // not the viewport, so its origin is subtracted after the visible-space position is mapped
    // back into layout space (+ the visualViewport pan offset).
    const originLeft = options.originLeft || 0;
    const originTop = options.originTop || 0;

    panel.style.left = `${Math.round(result.x + view.left - originLeft)}px`;
    panel.style.top = `${Math.round(result.y + view.top - originTop)}px`;
    panel.setAttribute(PLACEMENT_ATTR, result.side);

    return { ...result, anchorRect: anchor, view };
}

function place(entry) {
    const { panel, options } = entry;
    if (!panel.isConnected) {
        release(entry.key);
        return;
    }

    const anchorEl = resolveAnchor(entry);
    if (!anchorEl) {
        // No live anchor to measure against — keep the panel where it is; the next render pass
        // (or close()) resolves it.
        return;
    }

    // Top layer: containing block is the viewport. Fallback: nearest transformed-ish ancestor.
    const block = entry.usesPopover ? null : containingBlockOf(panel);

    const placed = positionFloating(panel, {
        anchor: anchorEl,
        placement: options.placement,
        align: options.align,
        offset: options.offset,
        margin: options.margin,
        flip: options.flip,
        shift: options.shift,
        constrainHeight: options.constrainHeight,
        flipMinRoom: options.flipMinRoom,
        matchAnchorWidth: options.matchAnchorWidth,
        cssMaxHeight: entry.cssMaxHeight,
        originLeft: block ? block.left : 0,
        originTop: block ? block.top : 0,
    });
    if (!placed) {
        return;
    }
    const { anchorRect, view } = placed;

    // Anchor scrolled fully out of the viewport: park the panel invisible rather than clamp it
    // against an edge — it reappears on the next pass once the anchor is back. ('' restores the
    // stylesheet value; hidePanel's cssText reset already covers the closed path.)
    // N329: …unless focus sits INSIDE the panel — a hidden surface would keep swallowing keys
    // (e.g. the TmFilterableDropdown filter input). That panel is dismissed instead, through the
    // same accepted-dismissal path as an outside pointerdown ('anchor-hidden' reaches
    // OnDismissed), and focus returns to the anchor via the shared restore.
    const anchorVisible = anchorIntersectsViewport(anchorRect, view.width, view.height);
    if (!anchorVisible && panel.contains(document.activeElement)) {
        entry.parked = true;
        panel.style.visibility = 'hidden';
        if (dismiss(entry, 'anchor-hidden')) {
            maybeRestoreAnchorFocus(entry, null);
        }
        return;
    }
    // First visibility after a park: the panel opened while its anchor was scrolled out of the
    // viewport and was parked invisible, so the host's post-open focus move (OnOpened → focus())
    // no-op'd against the visibility:hidden panel. Report the first real visibility so the host
    // can re-run the pending initial focus (the More menu opened mid-scroll still lands it on
    // the first enabled item). ONCE per open — a later re-focus must never yank focus the user
    // has already placed; a fresh open() resets the flag. The openSeq rides along so .NET can
    // drop a stale report that lands after a close-and-reopen (m2).
    const reportFirstVisible = anchorVisible && entry.parked === true && entry.visibleReported !== true;
    entry.parked = !anchorVisible;
    panel.style.visibility = anchorVisible ? '' : 'hidden';
    if (reportFirstVisible) {
        entry.visibleReported = true;
        // m1: only a FREE focus may be re-placed by the host — focus that went nowhere (the
        // parked panel's initial move dropped it to <body>) or that still sits on the anchor
        // (the trigger that opened the menu and never left it). A user who tabbed somewhere
        // while the panel was parked must not be yanked back; the flag is still consumed, so
        // this open never reports again.
        const active = document.activeElement;
        const focusIsFree = focusWentNowhere(entry, active)
            || (anchorEl && typeof anchorEl.contains === 'function' && anchorEl.contains(active));
        if (focusIsFree) {
            entry.dotNetRef?.invokeMethodAsync('NotifyPanelVisibleAsync', entry.openSeq ?? 0)
                ?.catch(() => { /* the circuit may be gone; the panel is visible either way */ });
        }
    }

    if (options.constrainHeight && (placed.side === 'bottom' || placed.side === 'top')) {
        // The room math runs in the SAME visible space as placement: the anchor rect is already
        // translated; the fallback containing block (layout-space rect) is translated here.
        const blockTop = block ? block.top - view.top : 0;
        const blockBottom = block ? block.bottom - view.top : view.height;
        const room = placed.side === 'bottom'
            ? Math.min(blockBottom, view.height) - anchorRect.bottom - options.offset - options.margin
            : anchorRect.top - Math.max(blockTop, 0) - options.offset - options.margin;
        // The stylesheet cap captured in open() — getComputedStyle here would resolve our own
        // previous inline maxHeight (N318: cap could only ever shrink for the panel's open life).
        const cap = Number.isNaN(entry.cssMaxHeight) ? room : Math.min(room, entry.cssMaxHeight);
        panel.style.maxHeight = `${Math.max(cap, 0)}px`;
        panel.style.overflowY = 'auto';
    } else {
        // Same staleness class as width: constrainHeight toggled off (or a left/right side, where
        // height capping does not apply) must not keep the previous pass's inline cap.
        panel.style.maxHeight = '';
        panel.style.overflowY = '';
    }
}

function placeAll() {
    frame = 0;
    for (const entry of [...tracked.values()]) {
        place(entry);
    }
}

function schedule() {
    if (frame) {
        return;
    }
    frame = requestAnimationFrame(placeAll);
}

// ── Dismissal ───────────────────────────────────────────────────────────────

// The release half of a consumed Escape must not reach host overlays: TmModal, TmDialog and
// TmKeyboardShortcutsHelp close on keyUP, so the same physical key that just shut the panel
// would otherwise shut its host a beat later. One suppressor covers a held/repeated Escape —
// it eats only the first Escape keyup it sees and disarms on window blur (a keyup lost to an
// alt-tab mid-press must not swallow the NEXT, unrelated Escape).
let escapeKeyUpSuppressor = null;

function suppressEscapeKeyUp() {
    if (escapeKeyUpSuppressor) {
        return;
    }
    const disarm = () => {
        window.removeEventListener('keyup', onKeyUp, { capture: true });
        window.removeEventListener('blur', disarm);
        clearTimeout(timeoutId);
        escapeKeyUpSuppressor = null;
    };
    const onKeyUp = e => {
        if (e.key !== 'Escape') {
            return; // a different key released mid-hold — keep waiting for ours
        }
        disarm();
        e.stopImmediatePropagation();
    };
    // A keyup the browser swallows natively (fullscreen/PiP exit consuming the physical Escape
    // without ever firing window blur) must not leave this armed forever — it would eat the
    // NEXT, unrelated Escape's keyup. 1000ms comfortably covers a real press-then-release of the
    // SAME key (the only pair this suppressor exists to eat) without surviving to the next one
    // (N163, review 2026-09-22).
    const timeoutId = setTimeout(disarm, 1000);
    escapeKeyUpSuppressor = onKeyUp;
    window.addEventListener('keyup', onKeyUp, { capture: true });
    window.addEventListener('blur', disarm, { once: true });
}

// The click half of an outside pointerdown that just dismissed a panel must not reach the
// host overlay: TmModal (and a TmDialog with CloseOnOverlayClick) close on the bubbling
// `click` of `.tm-modal-overlay`. Capture-phase pointerdown already closed the popup; the
// same gesture's click would otherwise close the modal too. Tied to THAT gesture (primary
// button, remembered pointerId): one-shot click (eats only a dimmed-overlay hit, not a
// click inside `.tm-modal-container`), pointercancel for this pointer, the next capture
// pointerdown (a new gesture), and one task after pointerup (the click of this gesture
// dispatches first). A timeout is only a backstop if those never arrive, long enough that
// a long-press still delivers its click through the pointerup path. Re-arming a later
// dismissing gesture resets that window — it must not keep the previous timer.
let overlayClickSuppressor = null;

function suppressNextOverlayClick(e) {
    if (e.button !== 0) {
        return;
    }
    overlayClickSuppressor?.();
    const pointerId = e.pointerId;
    const capture = { capture: true };
    let timeoutId;
    let afterUpId;
    let disarmed = false;
    const disarm = () => {
        if (disarmed) {
            return;
        }
        disarmed = true;
        window.removeEventListener('click', onClick, capture);
        document.removeEventListener('pointerdown', onNextPointerDown, capture);
        document.removeEventListener('pointercancel', onPointerCancel, capture);
        document.removeEventListener('pointerup', onPointerUp, capture);
        clearTimeout(timeoutId);
        clearTimeout(afterUpId);
        if (overlayClickSuppressor === disarm) {
            overlayClickSuppressor = null;
        }
    };
    const onClick = ev => {
        const target = ev.target;
        const overlay = target && typeof target.closest === 'function'
            ? target.closest('.tm-modal-overlay')
            : null;
        const insidePanel = target && typeof target.closest === 'function'
            && target.closest('.tm-modal-container');
        if (overlay && !insidePanel) {
            ev.stopImmediatePropagation();
            ev.preventDefault();
        }
        disarm();
    };
    const onNextPointerDown = ev => {
        // Added during the arming capture pointerdown; skip that same event so we only
        // disarm on a later gesture.
        if (ev === e) {
            return;
        }
        disarm();
    };
    const onPointerCancel = ev => {
        if (ev.pointerId !== pointerId) {
            return;
        }
        disarm();
    };
    const onPointerUp = ev => {
        if (ev.pointerId !== pointerId) {
            return;
        }
        afterUpId = setTimeout(disarm, 0);
    };
    // Backstop only: a lost pointer (no up/cancel/click) must not stay armed. A long-press
    // still gets its click through pointerup+task, which runs well before this fires.
    timeoutId = setTimeout(disarm, 1000);
    overlayClickSuppressor = disarm;
    window.addEventListener('click', onClick, capture);
    document.addEventListener('pointerdown', onNextPointerDown, capture);
    document.addEventListener('pointercancel', onPointerCancel, capture);
    document.addEventListener('pointerup', onPointerUp, capture);
}

// Focus "went nowhere" when it sits on nothing the user can act on: no element at all, the
// page roots the browser falls back to, a detached node the closing panel just destroyed, or
// still inside the doomed panel itself. Both dismiss paths (Escape and outside pointerdown)
// restore the anchor under exactly this condition — one shared predicate so they cannot
// drift apart (20D carry-forward).
function focusWentNowhere(entry, active) {
    return !active
        || active === document.body
        || active === document.documentElement
        || !active.isConnected
        || entry.panel.contains(active);
}

// Restores focus to an element by id. TmOverlayPanel no longer calls this on dismiss: Escape and
// an outside pointer return focus to the anchor. Dialogs that still name a restore target do.
// preventScroll defaults to true: restoring focus must
// not move the page, the trigger is where the user left it and a focus-driven scroll jump
// breaks anchored overlays (and the contract that dismiss-on-Escape leaves the page scrolled
// where it was).
export function focusById(id, { preventScroll = true } = {}) {
    const el = id ? document.getElementById(id) : null;
    if (el && typeof el.focus === 'function') {
        el.focus({ preventScroll });
    }
}

// Called only from the anchor-hidden path (place(), when focus sits inside a panel whose anchor
// scrolled fully out of the viewport). That dismissal has no pointer target — the caller passes
// null — so this always restores the anchor. Escape returns focus through dismiss('escape')
// instead; an outside pointerdown does not restore at all (the user clicked somewhere else, and
// pulling focus back would undo that click).
function maybeRestoreAnchorFocus(entry, _target) {
    const anchorEl = resolveAnchor(entry);
    if (!anchorEl || typeof anchorEl.focus !== 'function') {
        return;
    }
    setTimeout(() => {
        if (focusWentNowhere(entry, document.activeElement) && anchorEl.isConnected) {
            anchorEl.focus({ preventScroll: true });
        }
    }, 0);
}

// Exported so the lifecycle unit tests can drive the veto path directly.
export function dismiss(entry, reason) {
    if (entry.dismissed) {
        return false;
    }
    entry.dismissed = true;
    // Only an Escape arms the deferred anchor restore, so only an Escape may keep one: a dismissal
    // by another reason (outside pointerdown, the anchor scrolling away) after a VETOED Escape
    // must drop the still-armed restore — the user has now aimed at a concrete target, and the
    // "restore when focus goes nowhere" contract belongs to the keyboard path alone.
    if (reason !== 'escape') {
        entry.restoreAnchorOnClose = null;
    }
    if (reason === 'escape') {
        // Keyboard dismissal returns focus to the trigger ONLY when focus actually needs a
        // home — the same focusWentNowhere condition the outside-pointerdown restore uses.
        // An anchor that CONTAINS the focused element — TmEntityPicker/TmQueryInput wrap the
        // typed-in input and ARE the anchor (tabindex="-1", N168) — must not yank focus off
        // that input: Escape there means "close the popup", not "leave the field" (20B
        // carry-forward).
        const anchorEl = resolveAnchor(entry);
        // Snapshot now: hidePopover() detaches the focused node before close() runs, and a
        // detached node would fail the restore check.
        if (anchorEl && focusWentNowhere(entry, document.activeElement)) {
            // A focus trap keeps the page inert until the panel hides, so the anchor cannot take
            // focus yet. Every other panel restores now, as before: waiting for hidePanel drops
            // the restore when close() never reaches a still-connected panel.
            if (entry.options?.trapFocus) {
                entry.restoreAnchorOnClose = anchorEl;
            } else if (typeof anchorEl.focus === 'function') {
                anchorEl.focus({ preventScroll: true });
            }
        }
    }
    // .NET flips IsOpen, which re-renders and runs close(key) — the panel element is hidden there,
    // so a slow or swallowed callback can never leave a ghost panel tracked forever. The callback
    // answers whether the dismissal was ACCEPTED: a consumer that vetoes it (controlled IsOpen
    // stays true) resolves false and the entry must be re-armed, or every later Escape is
    // silently dropped by the dismissed===true short-circuit above (N167, review 2026-09-22).
    Promise.resolve(entry.dotNetRef.invokeMethodAsync('NotifyDismissedAsync', reason))
        .then(accepted => {
            if (!accepted) {
                entry.dismissed = false;
                // accepted=false now means ONE thing: the consumer really keeps the panel open (a
                // controlled veto). Since NotifyDismissedAsync answers `_disposed || !IsVisible`,
                // a panel closing by UNMOUNTING (a pinned IsOpen=true panel whose tree is deleted,
                // e.g. TmNotionBlockContextMenu) answers TRUE, so it is no longer classified as a
                // veto and its armed Escape-restore survives to hidePanel()/release(). For a REAL
                // veto the restore stays armed too, but it can only ever fire on a later close,
                // under the focusWentNowhere guard — and a dismissal through a different reason
                // clears it outright (see the non-escape branch above).
            }
        })
        .catch(() => {
            entry.dismissed = false;
            entry.restoreAnchorOnClose = null;
        });
    return true;
}

function onKeyDown(e) {
    if (e.key !== 'Escape') {
        return;
    }
    // Topmost = most recently opened eligible panel. Dismissed-but-still-tracked entries (the
    // .NET re-render hasn't caught up) are skipped so a quick second Escape peels the NEXT layer
    // instead of leaking through to the host under a still-visible panel.
    for (const entry of [...tracked.values()].reverse()) {
        if (entry.options.closeOnEscape && !entry.dismissed) {
            if (dismiss(entry, 'escape')) {
                // One gesture = one layer: the keydown is consumed (preventDefault marks it for
                // document-level handlers that honour the flag — tm-focus-trap's drawer escape —
                // and stops every remaining listener including element-level ones), and the
                // matching keyup is intercepted below for keyup-driven hosts (TmModal/TmDialog).
                e.preventDefault();
                e.stopImmediatePropagation();
                suppressEscapeKeyUp();
            }
            return;
        }
    }
}

function onPointerDown(e) {
    const target = e.target;
    let dismissed = false;
    for (const entry of [...tracked.values()].reverse()) {
        if (!entry.options.closeOnOutsidePointerDown) {
            continue;
        }
        if (entry.panel.contains(target)) {
            continue;
        }
        // The anchor is exempt so a trigger's own click handler toggles instead of racing
        // close-then-reopen.
        const anchorEl = resolveAnchor(entry);
        if (anchorEl && typeof anchorEl.contains === 'function' && anchorEl.contains(target)) {
            continue;
        }
        // Close every panel the pointer landed outside. Do not restore the anchor: the user
        // clicked somewhere else, and pulling focus back would undo that click.
        if (dismiss(entry, 'outside')) {
            dismissed = true;
        }
    }
    if (dismissed) {
        suppressNextOverlayClick(e);
    }
}

function bindListeners() {
    if (listenersBound) {
        return;
    }
    // Capture phase: a scroll inside .tm-modal-body does not bubble to the window.
    window.addEventListener('scroll', schedule, { passive: true, capture: true });
    window.addEventListener('resize', schedule, { passive: true });
    window.addEventListener('keydown', onKeyDown, { capture: true });
    document.addEventListener('pointerdown', onPointerDown, { capture: true });
    // The on-screen keyboard opening/closing (or pinch-zoom panning) changes the VISIBLE
    // viewport without a window resize in every browser — placement must react or a panel
    // opens under the keyboard. visualViewport fires for both.
    if (window.visualViewport) {
        window.visualViewport.addEventListener('resize', schedule, { passive: true });
        window.visualViewport.addEventListener('scroll', schedule, { passive: true });
    }
    listenersBound = true;
}

function unbindListeners() {
    if (!listenersBound || tracked.size > 0) {
        return;
    }
    window.removeEventListener('scroll', schedule, { capture: true });
    window.removeEventListener('resize', schedule);
    window.removeEventListener('keydown', onKeyDown, { capture: true });
    document.removeEventListener('pointerdown', onPointerDown, { capture: true });
    if (window.visualViewport) {
        window.visualViewport.removeEventListener('resize', schedule, { passive: true });
        window.visualViewport.removeEventListener('scroll', schedule, { passive: true });
    }
    listenersBound = false;
}

// A panel that keeps its coordinates while its CONTENT changes size (async results arriving,
// accordion expanding) is silently misplaced; watching it keeps the anchor edge glued.
function ensureResizeObserver() {
    if (resizeObserver || typeof ResizeObserver === 'undefined') {
        return;
    }
    resizeObserver = new ResizeObserver(schedule);
}

function normalizeOptions(options) {
    return {
        placement: options?.placement ?? 'bottom',
        align: options?.align ?? 'start',
        offset: options?.offset ?? 4,
        margin: options?.margin ?? 8,
        flip: options?.flip !== false,
        shift: options?.shift !== false,
        matchAnchorWidth: options?.matchAnchorWidth === true,
        constrainHeight: options?.constrainHeight === true,
        flipMinRoom: Number(options?.flipMinRoom) > 0 ? Number(options.flipMinRoom) : 0,
        closeOnEscape: options?.closeOnEscape !== false,
        closeOnOutsidePointerDown: options?.closeOnOutsidePointerDown !== false,
        trapFocus: options?.trapFocus === true,
    };
}

// Promotes an open panel to the top layer and re-raises pinned toasts above it. Exported so the
// re-raise is testable without a browser: showPanel is the only caller.
export function promoteOpenPanel(panel) {
    promoteToTopLayer(panel);
}

function showPanel(entry) {
    const { panel } = entry;
    if (entry.usesPopover) {
        // promote() guards a missing Popover API and a detached element itself, and re-raises
        // pinned toasts — a raw showPopover() here is what let a date popup cover a toast.
        promoteOpenPanel(panel);
    }
    panel.classList.add(OPEN_CLASS);
    // promote() has already looked for a stale subtree, but at that point the panel was still display:none (the stylesheet shows it only with the
    // open class), so every child of it had no box for a legitimate reason and the look found nothing. Now the panel is displayed: look again.
    if (entry.usesPopover) {
        flushStaleBoxes(panel);
    }
    // Marker for tests/diagnostics: fallback mode = position:fixed + containing-block math instead
    // of the browser top layer.
    if (entry.usesPopover) {
        panel.removeAttribute(FALLBACK_ATTR);
    } else {
        panel.setAttribute(FALLBACK_ATTR, 'true');
    }
}

function hidePanel(entry) {
    const { panel } = entry;
    // The focus trap keeps the page inert while the panel is open, so the anchor cannot take
    // focus until the panel is actually hidden. Escape asked for the restore; do it here.
    const restore = entry.restoreAnchorOnClose;
    entry.restoreAnchorOnClose = null;
    if (entry.usesPopover) {
        try {
            if (panel.matches(':popover-open')) {
                panel.hidePopover();
            }
        }
        catch {
            // Same guard as showPanel.
        }
    }
    panel.classList.remove(OPEN_CLASS);
    panel.style.cssText = '';
    panel.removeAttribute(PLACEMENT_ATTR);
    panel.removeAttribute(FALLBACK_ATTR);
    if (restore && restore.isConnected && typeof restore.focus === 'function'
        && focusWentNowhere(entry, document.activeElement)) {
        restore.focus({ preventScroll: true });
    }
}

// ── Public API (called from TmOverlayPanel) ─────────────────────────────────
export function open(key, panel, anchor, dotNetRef, options) {
    if (!key || !panel) {
        return;
    }
    const existing = tracked.get(key);
    if (existing) {
        // An orphaned entry being reopened carries a NEW panel element (Blazor's @if deleted the
        // old div and rendered a fresh one): stop observing the dead node and start observing the
        // live one, or size changes never re-place the panel and the dead node is held forever
        // (N164, review 2026-09-22).
        if (existing.panel !== panel) {
            resizeObserver?.unobserve(existing.panel);
            resizeObserver?.observe(panel);
            // Fresh element, fresh stylesheet cap (N318) — the previous element's value may not
            // apply, and this element has no overlay-written inline style yet.
            existing.cssMaxHeight = parseFloat(getComputedStyle(panel).maxHeight);
        }
        existing.panel = panel;
        existing.anchor = anchor;
        existing.dotNetRef = dotNetRef;
        existing.options = normalizeOptions(options);
        existing.dismissed = false;
        // A fresh open re-arms the parked/first-visibility bookkeeping (place()) and stamps the
        // entry with the key's next open sequence, so a first-visibility report of the PREVIOUS
        // open (already in flight when .NET closed and reopened) is recognizably stale on the
        // C# side (m2).
        existing.parked = false;
        existing.visibleReported = false;
        existing.openSeq = nextOpenSeq(key);
        // Restore stacking order: a reopened entry counts as freshly opened, not stuck wherever
        // it was first inserted — onKeyDown walks [...tracked.values()].reverse() (N164).
        tracked.delete(key);
        tracked.set(key, existing);
        showPanel(existing);
        // A fresh open starts at the top: placement passes keep the scroll offset of a capped panel, so a reused element must not
        // reappear scrolled to wherever the previous open left it.
        panel.scrollTop = 0;
        place(existing);
        return;
    }

    const entry = {
        key,
        panel,
        anchor,
        dotNetRef,
        options: normalizeOptions(options),
        // N318: the STYLESHEET's own max-height, read once before place() writes any inline cap —
        // from the first place() on, getComputedStyle resolves our inline override instead.
        cssMaxHeight: parseFloat(getComputedStyle(panel).maxHeight),
        usesPopover: supportsPopover,
        dismissed: false,
        // Parked/first-visibility bookkeeping: place() parks the panel visibility:hidden while the
        // anchor is off-screen and reports the first real visibility to .NET (once per open). The
        // sequence number rides on every report so .NET can drop a stale one (m2).
        parked: false,
        visibleReported: false,
        openSeq: nextOpenSeq(key),
    };
    tracked.set(key, entry);
    bindListeners();
    ensureResizeObserver();
    resizeObserver?.observe(panel);
    showPanel(entry);
    panel.scrollTop = 0;
    place(entry);
}

export function update(key, anchor, options) {
    const entry = tracked.get(key);
    if (!entry) {
        return;
    }
    entry.anchor = anchor ?? entry.anchor;
    entry.options = normalizeOptions(options);
    place(entry);
}

export function close(key) {
    release(key);
}

function release(key) {
    const entry = tracked.get(key);
    if (!entry) {
        return;
    }
    tracked.delete(key);
    resizeObserver?.unobserve(entry.panel);
    if (entry.panel.isConnected) {
        hidePanel(entry);
    } else if (entry.restoreAnchorOnClose && entry.restoreAnchorOnClose.isConnected
        && typeof entry.restoreAnchorOnClose.focus === 'function'
        && focusWentNowhere(entry, document.activeElement)) {
        // The panel node was already replaced, so hidePanel never runs — the restore it owns
        // still has to happen or Escape leaves focus on the body. Same guard as hidePanel:
        // a focus that already landed somewhere stays there.
        entry.restoreAnchorOnClose.focus({ preventScroll: true });
        entry.restoreAnchorOnClose = null;
    }
    unbindListeners();
}
