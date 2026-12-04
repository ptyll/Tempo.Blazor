// Tempo.Blazor toolbar module (ES module) - the toolbar overflow mechanism of the core TmToolbar (F4). The
// core toolbar measures how many of its buttons FIT and reports that single number; C# (ToolbarOverflowLayout,
// over the shared ActionOverflowLayout partition) decides WHICH buttons leave, so the ordering rule exists once.
// It is the mechanism the DocumentEditor ribbon runs on (its own scroll-measuring module was deleted in the
// DE-1.2 migration, redesign plan 146c7e1b phase 4) and the DiagramEditor, Wireframe and Spreadsheet toolbars.
//
// This file holds the pure maths (testable without a DOM), the bar measurement and the DOM wiring:
//   - fit/collapse: ResizeObserver + MutationObserver, rAF-coalesced, signature dedup - .NET is
//     called only when the answer changes, so there is no render loop;
//   - roving tabindex + ArrowLeft/Right/Home/End (ArrowRight/Left swap in an RTL toolbar).

const DEFAULT_TRIGGER_WIDTH = 44; // 2.75rem = --tm-touch-target; the CSS pins the More trigger to it.
const ITEM = '[data-tm-toolbar-item]';

/**
 * The order buttons leave the bar: lowest rank first, ties - the LATER button first. This is the
 * rule of ActionOverflowLayout.Partition (C#); the C# side stays the single decision-maker for
 * which buttons overflow, this exists so the JS can count how many must go.
 * @param {number[]} ranks overflow rank per button, in bar order
 * @returns {number[]} button indexes in leaving order
 */
export function collapseOrder(ranks) {
    return ranks.map((rank, index) => ({ rank, index }))
        .sort((a, b) => a.rank - b.rank || b.index - a.index)
        .map(entry => entry.index);
}

/**
 * How many of the (non-pinned) buttons stay on the bar.
 * @param {{width:number, rank:number}[]} items the collapsible buttons in bar order
 * @param {number} available room for the buttons: the bar width minus the fixed children
 * @param {number} gap the flex gap
 * @param {number} triggerWidth the More trigger width
 * @param {boolean} hasPinned whether an OverflowOnly button forces the trigger to exist
 * @returns {number} the count of buttons kept; 0 when not even one fits
 */
export function chooseVisibleCount(items, available, gap, triggerWidth, hasPinned) {
    if (items.length === 0) return 0;
    const order = collapseOrder(items.map(item => item.rank));
    for (let removed = 0; removed < items.length; removed++) {
        const gone = new Set(order.slice(0, removed));
        const kept = items.filter((_, index) => !gone.has(index));
        let width = kept.reduce((sum, item) => sum + item.width, 0) + gap * (kept.length - 1);
        if (removed > 0 || hasPinned) width += gap + triggerWidth;
        if (width <= available) return kept.length;
    }

    return 0;
}

/**
 * The roving-tabindex target for a key.
 * @param {number} count how many roving controls there are
 * @param {number} current the index of the focused control, -1 when none
 * @param {string} key the pressed key
 * @param {boolean} rtl whether the toolbar is right-to-left
 * @returns {number} the target index, or -1 when the key moves nothing
 */
export function nextRovingIndex(count, current, key, rtl) {
    if (!(count > 0)) return -1;
    const forward = rtl ? 'ArrowLeft' : 'ArrowRight';
    const backward = rtl ? 'ArrowRight' : 'ArrowLeft';
    if (key === forward) return current < 0 ? 0 : (current + 1) % count;
    if (key === backward) return current < 0 ? count - 1 : (current - 1 + count) % count;
    if (key === 'Home') return 0;
    if (key === 'End') return count - 1;
    return -1;
}

const CONTROL_SELECTOR = 'button.tm-toolbar-btn, button.tm-toolbar-more, [data-tm-toolbar-control]';
// C1: a TmToolbarItem wrapper contributes ONE control (its first non-text-entry focusable, or the
// host-marked [data-tm-toolbar-control]) to the roving set.
const ITEM_WRAPPER = '.tm-toolbar-item';
// Controls that are not reachable: a collapsed bar copy (visibility:hidden) or anything inside the
// open More menu / its panel (the menu has its own keyboard, tm-menu-nav.js).
const COLLAPSED_SELECTOR = '.tm-toolbar-item--collapsed';
const GROUP_SELECTOR = '[data-tm-toolbar-group]';
const EXCLUDED_SELECTOR = '.tm-toolbar-item--collapsed, [role="menu"], .tm-overlay-panel';

/** The reason a control states for being disabled (the data-tm-reason value: TmToolbarButton.DisabledReason, a reason proxy), or '' when it states none. */
function reasonOf(control) {
    return control.getAttribute?.('data-tm-reason') ?? '';
}

function isDisabled(control) {
    if (control.disabled === true) return true;
    // A disabled control that states its reason is aria-disabled ON PURPOSE - it stays focusable so a keyboard and a screen reader reach the reason - so it stays in the
    // roving order. Any other aria-disabled control is skipped, as before.
    return control.getAttribute?.('aria-disabled') === 'true' && reasonOf(control) === '';
}

/**
 * The control a TmToolbarItem wrapper contributes to the roving set: the host-marked
 * [data-tm-toolbar-control] or the module-roved [data-tm-toolbar-roved] when there is one, else the
 * first non-text-entry focusable (a button, a [tabindex] widget, a link). A text-entry control
 * (select/input/textarea/contenteditable) stays its own Tab stop and contributes nothing — but it
 * must not hide a LATER focusable either, so the plain selector is filtered, not first-match.
 * @param {ParentNode} wrapper the .tm-toolbar-item element
 * @returns {Element|null} the control to rove, or null
 */
function itemControl(wrapper) {
    // The first marked control that is NOT disabled: a disabled marked trigger (a colour picker that became disabled) must not hide the reason proxy that follows it.
    const marked = Array.from(wrapper.querySelectorAll?.('[data-tm-toolbar-control], [data-tm-toolbar-roved]') ?? []).find(el => !isDisabled(el));
    if (marked) return marked;
    const focusables = wrapper.querySelectorAll?.('button:not([disabled]), [tabindex]:not([tabindex="-1"]), a[href]') ?? [];
    return Array.from(focusables).find(el => !isTextEntry(el)) ?? null;
}

/**
 * The controls the arrow keys visit: enabled, on the bar, not inside the More menu. Plain controls
 * come from CONTROL_SELECTOR; a TmToolbarItem wrapper contributes itemControl(wrapper). A control is
 * returned exactly once even when it matches both (a host-marked control inside a wrapper).
 * @param {ParentNode} root the toolbar body
 */
export function rovingItems(root) {
    return rovingSets(root).items;
}

/**
 * The roving set AND the reason stops that dropped out of it. A group whose controls are ALL disabled for the SAME reason (a read-only ribbon: every command of a group states
 * "Read-only document") contributes ONE roving stop - its first control - so the keyboard does not walk a dozen identical dead ends. The others stay aria-disabled with the
 * reason (hover, tap and a screen reader's browse mode still reach it), but they are no stops: `dropped` lets the caller take them out of the Tab order.
 * @param {ParentNode} root the toolbar body
 * @returns {{items: Element[], dropped: Element[]}}
 */
export function rovingSets(root) {
    const seen = new Set();
    const all = [];
    for (const el of Array.from(root.querySelectorAll(`${CONTROL_SELECTOR}, ${ITEM_WRAPPER}`))) {
        const control = el.classList?.contains('tm-toolbar-item') ? itemControl(el) : el;
        if (!control || seen.has(control) || isDisabled(control) || control.closest(EXCLUDED_SELECTOR)) continue;
        seen.add(control);
        all.push(control);
    }

    const groups = new Map();
    for (const control of all) {
        const group = control.closest?.(GROUP_SELECTOR) ?? null;
        if (!group) continue;
        if (!groups.has(group)) groups.set(group, []);
        groups.get(group).push(control);
    }

    const dropped = new Set();
    for (const members of groups.values()) {
        // EVERY roving control of the group must state the same reason: one enabled control keeps the whole group's stops.
        const reason = reasonOf(members[0]);
        if (members.length > 1 && reason !== '' && members.every(member => reasonOf(member) === reason)) {
            for (const member of members.slice(1)) dropped.add(member);
        }
    }

    return { items: all.filter(control => !dropped.has(control)), dropped: Array.from(dropped) };
}

function px(value) {
    const parsed = parseFloat(value);
    return Number.isFinite(parsed) ? parsed : 0;
}

const DIVIDER = 'tm-toolbar-divider';
const COLLAPSED = 'tm-toolbar-item--collapsed';
const REDUNDANT = 'data-tm-divider-redundant';

function isFlattened(child) {
    const classes = child.classList;
    if (classes?.contains('tm-toolbar-start') || classes?.contains('tm-toolbar-actions')) return true;
    // C1: a TmToolbarItem wrapper is a measured ITEM, never a layout group - even when a host nests
    // another [data-tm-toolbar-item] inside it (the wrapper is measured as ONE item, whole).
    if ('tmToolbarItem' in (child.dataset ?? {})) return false;
    // A group wrapper (data-tm-toolbar-group, role="group" or ANY wrapper that holds items) is a layout box
    // only: its children take the room. Registration is by the cascade at any depth, so measurement must
    // see items at any depth too - otherwise a wrapped group looks like one fixed block with no items and
    // the toolbar collapses everything into More forever.
    if ('tmToolbarGroup' in (child.dataset ?? {})) return true;
    return typeof child.querySelector === 'function' && child.querySelector(ITEM) !== null;
}

/**
 * Walks the bar in DOM order, flattening the start/actions containers and group wrappers.
 * @param {Iterable<Element>} children the children of the bar
 * @param {(child: Element, wrapper: boolean) => void} visit called for every leaf, and for every flattened wrapper (wrapper=true)
 */
function walk(children, visit) {
    for (const child of Array.from(children)) {
        if (isFlattened(child)) {
            visit(child, true);
            walk(child.children ?? [], visit);
        } else {
            visit(child, false);
        }
    }
}

/**
 * Measures a bar (the .tm-toolbar element). The start/actions containers and any group wrapper are
 * flattened: only their children take room (a wrapper's own padding and border count as fixed width).
 * Items (data-tm-toolbar-item) are measured even when collapsed - a collapsed button stays in the DOM
 * out of flow and invisible precisely so its width is known. Non-item children (title, divider, custom
 * content) are fixed width including their margins; out-of-flow ones (a popover panel) take no room. The
 * More trigger is not an item: its real width is used once it is rendered.
 * @param {HTMLElement} bar the toolbar row
 * @returns {{maxVisible:number, hasPinned:boolean, signature:string|null, ids:string[], unmeasured:boolean}}
 *   `ids` are the item ids in DOM order (the order of record, reported to .NET); `unmeasured` is true when
 *   nothing could be measured (no items, or a bar with no width) - the caller must NOT report a fit then.
 */
export function computeFit(bar) {
    const style = globalThis.getComputedStyle?.(bar);
    const gap = px(style?.columnGap) || px(style?.gap);
    const items = [];
    const ids = [];
    let fixed = 0;
    let triggerWidth = DEFAULT_TRIGGER_WIDTH;
    let hasPinned = bar.dataset?.tmToolbarPinned === 'true';

    walk(bar.children, (child, wrapper) => {
        const classes = child.classList;
        if (wrapper) {
            // start/actions carry no box of their own; a group wrapper may have padding/border.
            const wrapperStyle = child.computed ?? globalThis.getComputedStyle?.(child);
            fixed += px(wrapperStyle?.paddingLeft) + px(wrapperStyle?.paddingRight)
                + px(wrapperStyle?.borderLeftWidth) + px(wrapperStyle?.borderRightWidth);
            // C5: a wrapper's own margins are fixed width; its own column gap, when WIDER than the bar
            // gap, is reserved for every adjacency between its direct in-flow children — items AND
            // fixed content like dividers — as if all of them stayed (conservative: never
            // over-commits - the I6 invariant; a narrower gap is already over-reserved by the bar
            // gap). OverflowOnly markers (data-pin=always) and hidden children take no room and
            // cost no adjacency. The start/actions containers share the bar gap and are skipped
            // (their margins must not be double-counted).
            if (!classes?.contains('tm-toolbar-start') && !classes?.contains('tm-toolbar-actions')) {
                fixed += px(wrapperStyle?.marginLeft) + px(wrapperStyle?.marginRight);
                const innerGap = px(wrapperStyle?.columnGap) || px(wrapperStyle?.gap);
                const innerItems = Array.from(child.children ?? [])
                    .filter(c => c.dataset?.pin !== 'always' && c.hidden !== true).length;
                if (innerGap > gap && innerItems > 1) fixed += (innerGap - gap) * (innerItems - 1);
            }
            return;
        }

        if (classes?.contains('tm-toolbar-more')) {
            if (child.offsetWidth > 0) triggerWidth = child.offsetWidth;
            return;
        }

        const data = child.dataset ?? {};
        if ('tmToolbarItem' in data) {
            ids.push(String(data.tmToolbarItem));
            if (data.pin === 'always') { hasPinned = true; return; }
            // Pinned (data-pin=never): never collapses, so it is plain fixed width on the bar.
            if (data.pin === 'never') { fixed += outerWidth(child) + gap; return; }
            items.push({ width: outerWidth(child), rank: Number(data.rank) || 0 });
            return;
        }

        const childStyle = globalThis.getComputedStyle?.(child);
        const position = childStyle?.position;
        if (position === 'fixed' || position === 'absolute') return;
        if (child.offsetWidth > 0) fixed += outerWidth(child) + gap;
        else if (classes?.contains('tm-toolbar-divider') && childStyle?.display !== 'none') {
            // A divider squeezed to 0px by a flex-shrinking row still takes its declared width and margins once it is
            // laid out again; counting 0 here over-commits the bar (the next control overlaps the pinned one).
            fixed += px(childStyle?.width) + px(childStyle?.marginLeft) + px(childStyle?.marginRight) + gap;
        }
    });

    const padding = px(style?.paddingLeft) + px(style?.paddingRight);
    // Nothing measurable (no item in the DOM, or a bar that is not laid out - display:none, detached): a
    // "0 fit" answer would collapse every button into More and never recover. Report nothing instead.
    if (ids.length === 0 || !(bar.clientWidth > 0)) {
        return { maxVisible: 0, hasPinned, signature: null, ids, unmeasured: true };
    }

    const available = bar.clientWidth - padding - fixed;
    const maxVisible = chooseVisibleCount(items, available, gap, triggerWidth, hasPinned);
    return {
        maxVisible,
        hasPinned,
        collapsing: maxVisible < items.length,
        signature: `${maxVisible}|${items.length}|${hasPinned}|${bar.hasAttribute?.(LABELS_COLLAPSED) === true}|${ids.join(',')}`,
        ids,
        unmeasured: false,
    };
}

const LABELS_COLLAPSED = 'data-tm-labels-collapsed';

/**
 * ToolbarLabels.ShrinkBeforeOverflow: measures the bar with its labels first; when a button would have to leave, the labels
 * of the icon+text buttons go first (the root carries data-tm-labels-collapsed, which the stylesheet turns into icon-only) and the
 * bar is measured again. The marker is re-evaluated on EVERY pass, so a widened bar takes its labels back - there is no sticky state.
 * @param {HTMLElement} bar the toolbar row
 */
export function computeFitLabelsFirst(bar) {
    bar.removeAttribute?.(LABELS_COLLAPSED);
    let fit = computeFit(bar);
    if (!fit.unmeasured && fit.collapsing) {
        bar.setAttribute?.(LABELS_COLLAPSED, 'true');
        fit = computeFit(bar);
    }

    return fit;
}

function outerWidth(element) {
    const style = globalThis.getComputedStyle?.(element);
    return element.offsetWidth + px(style?.marginLeft) + px(style?.marginRight);
}

/**
 * Marks the dividers that separate nothing with data-tm-divider-redundant (CSS hides them with
 * visibility, so the measured width stays stable): a divider that is first/last among the visible
 * content, or directly followed by another divider. The attribute is NOT observed (no mutation loop).
 * @param {HTMLElement} bar the toolbar row
 */
export function markRedundantDividers(bar) {
    const flow = [];
    walk(bar.children, (child, wrapper) => {
        if (wrapper) return;
        const classes = child.classList;
        if (classes?.contains('tm-toolbar-more')) return;
        if (classes?.contains(DIVIDER)) { flow.push({ el: child, divider: true }); return; }
        if (classes?.contains(COLLAPSED)) return;
        const position = globalThis.getComputedStyle?.(child)?.position;
        if (position === 'fixed' || position === 'absolute') return;
        if (child.offsetWidth > 0) flow.push({ el: child, divider: false });
    });

    let seenContent = false;
    for (let i = 0; i < flow.length; i++) {
        const entry = flow[i];
        if (!entry.divider) { seenContent = true; continue; }
        const next = flow[i + 1];
        const redundant = !seenContent || !next || next.divider;
        if (redundant) {
            if (!entry.el.hasAttribute(REDUNDANT)) entry.el.setAttribute(REDUNDANT, 'true');
        } else if (entry.el.hasAttribute(REDUNDANT)) {
            entry.el.removeAttribute(REDUNDANT);
        }
    }
}
const attached = new WeakMap();

/**
 * Writes the roving tabindex for one control: the ORIGINAL host value is recorded before the first
 * write (detach restores it) and a control the plain selectors would lose — a non-native item
 * control such as a TmColorPicker trigger div[role=button], reachable only through [tabindex]
 * while that is not -1 — is marked data-tm-toolbar-roved so itemControl keeps finding it.
 * @param {{managed:Map<Element,string|null>}} state the toolbar state
 * @param {Element} item the control
 * @param {string} value "0" (the tab stop) or "-1"
 */
function writeTabStop(state, item, value) {
    if (!state.managed.has(item)) state.managed.set(item, item.getAttribute?.('tabindex') ?? null);
    item.setAttribute('tabindex', value);
    if (typeof item.matches !== 'function' || !item.matches(CONTROL_SELECTOR)) {
        item.setAttribute?.('data-tm-toolbar-roved', '');
    }
}

function refreshTabStops(state) {
    const { items, dropped } = rovingSets(state.root);
    // A reason stop that dropped out of the roving set (its group states ONE shared reason) is no Tab stop either - nor is any other reason control the roving set does not
    // contain (a freshly rendered proxy authors tabindex="0" until the first pass reaches it).
    for (const control of dropped) {
        writeTabStop(state, control, '-1');
    }

    for (const control of Array.from(state.root.querySelectorAll?.('[data-tm-reason]') ?? [])) {
        if (!items.includes(control) && control.getAttribute?.('tabindex') === '0') writeTabStop(state, control, '-1');
    }

    if (items.length === 0) return;
    const stop = items.find(item => item.getAttribute('tabindex') === '0') ?? items[0];
    for (const item of items) {
        writeTabStop(state, item, item === stop ? '0' : '-1');
    }
}

const REASON_MAX_WIDTH_REM = 16;
const REASON_MARGIN_PX = 8;

/**
 * Places the reason tooltip of a control (the `.tm-toolbar-btn-reason` card, data-tm-reason) with `position: fixed` coordinates the CSS reads (--tm-reason-left / --tm-reason-top,
 * data-tm-reason-placed): clamped into the viewport horizontally (the first and the last button of a row, a phone's 390 px) and flipped above the control when there is no room
 * below, so a row that scrolls or clips its overflow (the phone ribbon) cannot cut it off. (A size container - `container-type: inline-size` - does NOT contain fixed
 * descendants: only `contain: layout` / a transform would; the coordinates are plain viewport coordinates.)
 * @param {Element} control the [data-tm-reason] control
 */
export function placeReason(control) {
    const win = globalThis;
    if (!control?.getBoundingClientRect || !control.style) return;
    const rect = control.getBoundingClientRect();
    const rem = parseFloat(win.getComputedStyle?.(win.document?.documentElement)?.fontSize) || 16;
    const gap = rem * 0.25;
    const width = REASON_MAX_WIDTH_REM * rem;
    const viewportWidth = win.innerWidth || 0;
    const viewportHeight = win.innerHeight || 0;
    const left = Math.max(REASON_MARGIN_PX, Math.min(rect.left, viewportWidth - width - REASON_MARGIN_PX));
    const above = rect.bottom + gap + rem * 4 > viewportHeight && rect.top - gap - rem * 4 >= 0;
    const top = above ? rect.top - gap : rect.bottom + gap;
    control.style.setProperty('--tm-reason-left', `${left}px`);
    control.style.setProperty('--tm-reason-top', `${top}px`);
    if (above) control.setAttribute('data-tm-reason-above', ''); else control.removeAttribute('data-tm-reason-above');
    control.setAttribute('data-tm-reason-placed', '');
}

function isTextEntry(target) {
    const tag = String(target?.tagName ?? '').toUpperCase();
    return tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || target?.isContentEditable === true;
}

/**
 * Publishes the MEASURED state on the toolbar root: data-tm-toolbar-measured is "false" from the moment a pass is scheduled until its result has been
 * delivered to .NET (the call returned, i.e. the collapsed set the fit decided is rendered) and "true" otherwise. A host or a test that must act on which
 * commands are on the bar waits for "true" instead of a delay: the split is computed AFTER the render, so right after a tab switch or a resize the DOM
 * still shows the previous answer. The attribute is not in the MutationObserver's filter, so writing it never schedules a pass.
 */
function markMeasured(state, measured) {
    if (state.disposed) return;
    state.root.setAttribute?.('data-tm-toolbar-measured', measured ? 'true' : 'false');
}

function measure(state) {
    state.frame = 0;
    if (state.disposed || !state.options.overflow) { markMeasured(state, true); return; }
    // The root IS the measured row; the selector exists so a host can point at an inner row.
    const bar = state.root.querySelector('[data-tm-toolbar-row]') ?? state.root;
    const fit = state.options.labelsFirst ? computeFitLabelsFirst(bar) : computeFit(bar);
    // A bar that is not rendered (clientWidth 0) has nothing to measure: it stays "not measured" until it is laid out and a pass runs again.
    if (fit.unmeasured) return;
    markRedundantDividers(bar);
    if (fit.signature === state.lastSignature) { if (!state.frame) markMeasured(state, true); return; }
    state.lastSignature = fit.signature;
    // The count and the DOM order of the items cross the interop boundary; C# decides which buttons leave
    // (ToolbarOverflowLayout, the shared partition) from that order, so the ordering rule exists once.
    // "Measured" is only true when THIS answer is the newest: a pass scheduled while the call is in flight (or already queued) keeps the bar "measuring".
    const seq = state.measureSeq ?? 0;
    const settle = () => { if (seq === (state.measureSeq ?? 0) && !state.frame && !state.disposed) markMeasured(state, true); };
    markMeasured(state, false);
    try {
        const call = state.dotNetRef?.invokeMethodAsync('OnFitChanged', fit.maxVisible, fit.ids);
        if (call && typeof call.then === 'function') {
            // Measured once .NET has taken the answer (settled either way - a lost circuit must not leave the bar "measuring" for ever).
            call.then(settle, settle);
        } else {
            settle();
        }
    } catch { settle(); /* the circuit is gone */ }
}

/**
 * Focus never drops to <body> because the toolbar re-laid itself out: when the control that had focus
 * collapsed into More (inert + hidden) or its menu item unmounted with the closing menu, hand focus to the More
 * trigger, else to the last roving control. A focus that is still valid, or went elsewhere on purpose, is
 * left alone.
 */
function restoreLostFocus(state) {
    const last = state.lastFocus;
    if (!last) return;
    const doc = globalThis.document;
    const active = doc?.activeElement;
    if (active && active !== doc.body && active !== doc.documentElement) {
        // Focus is somewhere real: keep following it while it is inside the bar (the next pass may collapse it),
        // forget it once it left the toolbar on purpose.
        state.lastFocus = state.root.contains?.(active) === true ? active : null;
        return;
    }
    // A control that was replaced by another one of the same item (a select that became disabled and is covered by its reason proxy, or the other way round) hands the
    // focus to the replacement, so a keyboard reader is not dropped onto <body> by a disabled-state change.
    const item = state.lastFocusItem;
    if ((last.isConnected === false || last.disabled === true) && item?.isConnected) {
        const replacement = itemControl(item) ?? item.querySelector?.('select:not([disabled]), input:not([disabled]), textarea:not([disabled])');
        if (replacement) {
            state.lastFocus = null;
            replacement.focus?.();
            return;
        }
    }

    const unreachable = last.isConnected === false || last.disabled === true || Boolean(last.closest?.(COLLAPSED_SELECTOR));
    state.lastFocus = unreachable ? state.lastFocus : null;
    if (!unreachable) return;
    state.lastFocus = null;
    const trigger = state.root.querySelector?.('button.tm-toolbar-more');
    const target = trigger && !trigger.disabled ? trigger : (state.lastRoving?.isConnected !== false && !state.lastRoving?.closest?.(EXCLUDED_SELECTOR) ? state.lastRoving : rovingItems(state.root)[0]);
    target?.focus?.();
}

function schedule(state) {
    if (state.disposed || state.frame) return;
    // A newer pass invalidates the answer of one that is still in flight (see measure()).
    state.measureSeq = (state.measureSeq ?? 0) + 1;
    markMeasured(state, false);
    state.frame = globalThis.requestAnimationFrame(() => {
        state.frame = 0;
        if (state.disposed) return;
        // The element left the document without a detach (a host that removed it, a lost circuit): let go of
        // the observers and listeners instead of measuring a corpse every frame.
        if (state.root.isConnected === false) { detach(state.root); return; }
        restoreLostFocus(state);
        refreshTabStops(state);
        measure(state);
    });
}

/**
 * Attaches the toolbar behaviour to a .tm-toolbar element: the roving tabindex always, the fit
 * measurement when options.overflow is set. Idempotent: attaching again replaces the registration.
 * @param {HTMLElement} root the .tm-toolbar element
 * @param {{invokeMethodAsync:Function}|null} dotNetRef receives OnFitChanged(maxVisible)
 * @param {{overflow?:boolean, labelsFirst?:boolean}} [options] labelsFirst: icon+text buttons drop their text before any button leaves
 */
export function attach(root, dotNetRef, options) {
    if (!root) return;
    detach(root);

    const state = {
        root,
        dotNetRef,
        options: { overflow: Boolean(options?.overflow), labelsFirst: Boolean(options?.labelsFirst) },
        lastSignature: null,
        frame: 0,
        disposed: false,
        observers: [],
        // C1: every control that received a tabindex from this module — detach returns each to the
        // tabindex it had before the first write (null = none) and never touches a host-owned value.
        managed: new Map(),
    };

    const onKeyDown = event => {
        if (event.defaultPrevented || event.ctrlKey || event.metaKey || event.altKey) return;
        // A reason proxy is a span that Enter / Space reveal (the component does it): Space must not also scroll the page.
        if (event.key === ' ' && event.target?.closest?.('.tm-toolbar-reason-proxy')) {
            event.preventDefault();
            return;
        }

        if (isTextEntry(event.target)) return;
        const items = rovingItems(root);
        const current = items.indexOf(event.target);
        // Only a control of the toolbar itself roves - a stray target (the menu, a custom widget in
        // the bar) keeps its own keys.
        if (current < 0) return;
        const rtl = globalThis.getComputedStyle?.(root)?.direction === 'rtl';
        const target = nextRovingIndex(items.length, current, event.key, rtl);
        if (target < 0) return;
        event.preventDefault();
        items[target].focus();
    };
    const placeFrom = event => {
        const control = event.target?.closest?.('[data-tm-reason]');
        if (control && root.contains?.(control)) {
            state.activeReason = control;
            placeReason(control);
        }
    };
    // A moving pointer re-places the control it is over once (a page that scrolled under a still pointer changes what is hovered without a pointerover of its own).
    const placeOnMove = event => {
        const control = event.target?.closest?.('[data-tm-reason]');
        if (control && control !== state.activeReason) placeFrom(event);
    };
    // The card is fixed, the page may move under it (a scroll, a resize): every card that is showing follows its control.
    const followReason = () => {
        const shown = Array.from(root.querySelectorAll?.('[data-tm-reason]:hover, [data-tm-reason]:focus-visible, [data-tm-reason][data-tm-reason-open]') ?? []);
        if (state.activeReason?.isConnected && !shown.includes(state.activeReason)) shown.push(state.activeReason);
        for (const control of shown) placeReason(control);
    };
    const onFocusIn = event => {
        state.lastFocus = event.target;
        state.lastFocusItem = event.target?.closest?.(ITEM_WRAPPER) ?? null;
        placeFrom(event);
        const items = rovingItems(root);
        if (!items.includes(event.target)) return;
        state.lastRoving = event.target;
        for (const item of items) {
            writeTabStop(state, item, item === event.target ? '0' : '-1');
        }
    };
    const onFocusOut = event => {
        // Focus moved to another element on purpose: never pull it back. (A null relatedTarget is a window blur
        // or a focus fixup - the pass decides.)
        if (event.relatedTarget) state.lastFocus = null;
    };

    root.addEventListener('keydown', onKeyDown);
    root.addEventListener('focusin', onFocusIn);
    root.addEventListener('focusout', onFocusOut);
    // The reason tooltip is placed when it is about to show: on hover and on a tap (focus is placed in onFocusIn).
    root.addEventListener('pointerover', placeFrom);
    root.addEventListener('pointermove', placeOnMove, { passive: true });
    root.addEventListener('click', placeFrom, true);
    state.placeFrom = placeFrom;
    state.placeOnMove = placeOnMove;
    state.followReason = followReason;
    globalThis.addEventListener?.('scroll', followReason, { capture: true, passive: true });
    globalThis.addEventListener?.('resize', followReason, { passive: true });
    state.onKeyDown = onKeyDown;
    state.onFocusIn = onFocusIn;
    state.onFocusOut = onFocusOut;

    const schedulePass = () => schedule(state);
    if (state.options.overflow && typeof globalThis.ResizeObserver === 'function') {
        const resize = new globalThis.ResizeObserver(schedulePass);
        resize.observe(root);
        state.observers.push(resize);
    }

    if (typeof globalThis.MutationObserver === 'function') {
        // Buttons come and go (a priority change, a conditional action): the roving set and the
        // measurement follow the DOM, coalesced into one frame.
        const mutation = new globalThis.MutationObserver(schedulePass);
        // data-tm-divider-redundant is deliberately NOT in the filter: the measurement sets it (no loop).
        mutation.observe(root, { childList: true, subtree: true, characterData: true, attributes: true, attributeFilter: ['class', 'disabled', 'aria-disabled', 'data-rank', 'data-pin'] });
        state.observers.push(mutation);
    }

    attached.set(root, state);
    refreshTabStops(state);
    schedule(state);
}

/**
 * Detaches everything attach() set up on the element and returns the controls to their original
 * tab order: a control that had a tabindex before the first write gets that value back, one that
 * had none loses the module's, and the roved marker leaves with the module.
 * @param {HTMLElement|null} root the element passed to attach
 */
export function detach(root) {
    const state = root ? attached.get(root) : null;
    if (!state) return;
    state.disposed = true;
    for (const observer of state.observers) observer.disconnect();
    if (state.frame) globalThis.cancelAnimationFrame?.(state.frame);
    state.frame = 0;
    root.removeAttribute?.('data-tm-toolbar-measured');
    root.removeEventListener('keydown', state.onKeyDown);
    root.removeEventListener('focusin', state.onFocusIn);
    root.removeEventListener('focusout', state.onFocusOut);
    root.removeEventListener('pointerover', state.placeFrom);
    root.removeEventListener('pointermove', state.placeOnMove);
    root.removeEventListener('click', state.placeFrom, true);
    globalThis.removeEventListener?.('scroll', state.followReason, true);
    globalThis.removeEventListener?.('resize', state.followReason);
    for (const [control, original] of state.managed) {
        if (original === null) control.removeAttribute('tabindex');
        else control.setAttribute('tabindex', original);
        control.removeAttribute?.('data-tm-toolbar-roved');
    }
    state.managed.clear();
    attached.delete(root);
}

/** Test seam: kept for symmetry with the other modules (state is per element and weakly held). */
export function __resetForTests() {
}