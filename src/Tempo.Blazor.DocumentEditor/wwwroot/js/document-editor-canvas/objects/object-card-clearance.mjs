import { ROTATE_HANDLE_OFFSET, ROTATE_HANDLE_REACH } from './object-handles.mjs';

// The box a floating object card must stay clear of (page units, before the zoom): the object's ROTATED bounding box (all four corners after the rotation about
// the centre) united with the target of the rotate handle. The handle floats ROTATE_HANDLE_OFFSET over the top edge on the object's own axis, so a clockwise
// rotation by `rotation` degrees carries it to centre + d * (sin, -cos) with d = height / 2 + ROTATE_HANDLE_OFFSET. Its target is a square of half side
// ROTATE_HANDLE_REACH that turns with the object, so its axis-aligned half extent is ROTATE_HANDLE_REACH * (|sin| + |cos|): the plain reach at 0 / 90 / 180 / 270 degrees,
// ~1.41 times that at 45.
// Pure: no DOM, no layout state - entry.mjs buildMiniToolbarPayload places the card from this box.
export function rotatedObjectCardClearance(rect, rotation = 0) {
    const x = Number(rect?.x || 0) || 0;
    const y = Number(rect?.y || 0) || 0;
    const width = Math.max(1, Number(rect?.width || 0) || 0);
    const height = Math.max(1, Number(rect?.height || 0) || 0);
    const radians = (Number(rotation || 0) || 0) * Math.PI / 180;
    const sin = Math.sin(radians);
    const cos = Math.cos(radians);
    const centerX = x + width / 2;
    const centerY = y + height / 2;
    // Half extents of the rotated rectangle.
    const halfWidth = (Math.abs(cos) * width + Math.abs(sin) * height) / 2;
    const halfHeight = (Math.abs(sin) * width + Math.abs(cos) * height) / 2;
    const bounds = {
        left: centerX - halfWidth,
        top: centerY - halfHeight,
        right: centerX + halfWidth,
        bottom: centerY + halfHeight,
    };
    const distance = height / 2 + ROTATE_HANDLE_OFFSET;
    const reach = ROTATE_HANDLE_REACH * (Math.abs(sin) + Math.abs(cos));
    const handle = { x: centerX + distance * sin, y: centerY - distance * cos };
    return {
        bounds,
        handle,
        clear: {
            left: Math.min(bounds.left, handle.x - reach),
            top: Math.min(bounds.top, handle.y - reach),
            right: Math.max(bounds.right, handle.x + reach),
            bottom: Math.max(bounds.bottom, handle.y + reach),
        },
    };
}
