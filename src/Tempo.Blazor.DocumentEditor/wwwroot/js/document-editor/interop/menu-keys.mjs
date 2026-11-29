// Roving-group keys: the one thing a Blazor-owned roving group (a menu of menuitemradio, a radio group) cannot do for itself is cancel the BROWSER default of its navigation
// keys. `@onkeydown:preventDefault` is decided at render time for every key of the element (it would swallow Tab and Escape too), so the group lets Blazor move the focus
// and the choice and cancels only the arrows, Home and End here - otherwise they scroll the page behind the popover or the panel. Used by the phone's zoom pill
// (TmDocumentZoomPill, APG menu with menuitemradio) and the alignment radio groups of the table / cell inspector (role="radio"), both through DocumentMenuKeysBinding.
//
// One listener per menu root; Tab, Escape, Enter and Space are never touched (Space / Enter pick through the native click of the item).

const NAVIGATION_KEYS = new Set(['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Home', 'End']);
const ITEM_SELECTOR = '[role="menuitem"], [role="menuitemradio"], [role="menuitemcheckbox"], [role="radio"]';
const attached = new WeakMap();

/** Whether this keydown is a menu navigation key pressed on (or inside) a menu item of `root` and carries no modifier that means something else. */
export function isMenuNavigationKey(event, root) {
    if (!event || !NAVIGATION_KEYS.has(event.key) || event.ctrlKey || event.altKey || event.metaKey) {
        return false;
    }

    const target = event.target;
    const item = target && typeof target.closest === 'function' ? target.closest(ITEM_SELECTOR) : null;
    return !!item && (!root || typeof root.contains !== 'function' || root.contains(item));
}

export function attachMenuKeys(root) {
    if (!root || typeof root.addEventListener !== 'function') {
        return;
    }

    detachMenuKeys(root);
    const handler = event => {
        if (isMenuNavigationKey(event, root)) {
            event.preventDefault();
        }
    };
    root.addEventListener('keydown', handler);
    attached.set(root, handler);
}

export function detachMenuKeys(root) {
    const handler = root && attached.get(root);
    if (!handler) {
        return;
    }

    root.removeEventListener('keydown', handler);
    attached.delete(root);
}
