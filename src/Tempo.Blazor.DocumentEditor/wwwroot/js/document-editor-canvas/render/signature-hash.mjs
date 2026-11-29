// Phase 24: shared value-signature helpers of the per-page display-list cache (render/display-list.mjs) and the header/footer cache key
// (layout/header-footer-layout.mjs). A signature is `<length>:<hashA>:<hashB>` - two independent 32-bit rolling hashes over the JSON text plus the
// text length - so two different values collide only if length and both hashes agree.
//
// Every string is hashed IN FULL. A string longer than LONG_STRING (an inline image source can be megabytes) is replaced in the JSON by its own
// signature, and that per-string signature is memoized by string VALUE in a small bounded map, so the same source costs one pass over its
// characters, not one per build. (An earlier version sampled long strings by head and tail; a same-length edit in the middle then went unnoticed.)
const LONG_STRING = 4096;
const LONG_STRING_MEMO_LIMIT = 64;
const longStringMemo = new Map();

export function hashText(text) {
    let hashA = 5381;
    let hashB = 52711;
    for (let index = 0; index < text.length; index += 1) {
        const code = text.charCodeAt(index);
        hashA = (((hashA << 5) + hashA) + code) | 0;
        hashB = (((hashB << 7) - hashB) ^ code) | 0;
    }

    return `${text.length}:${hashA >>> 0}:${hashB >>> 0}`;
}

function longStringSignature(text) {
    let signature = longStringMemo.get(text);
    if (signature === undefined) {
        signature = `~${hashText(text)}`;
        longStringMemo.set(text, signature);
        if (longStringMemo.size > LONG_STRING_MEMO_LIMIT) {
            longStringMemo.delete(longStringMemo.keys().next().value);
        }
    }

    return signature;
}

// A string itself when short, its memoized full-content signature when long: what a hash accumulator mixes in for an image source.
export function stringSignature(text) {
    const value = String(text ?? '');
    return value.length > LONG_STRING ? longStringSignature(value) : value;
}

// Signature of a JSON-able value, or null when it cannot be serialized (a cycle, a BigInt).
export function hashJson(value) {
    let text;
    try {
        text = JSON.stringify(value, (_key, item) => (typeof item === 'string' && item.length > LONG_STRING ? longStringSignature(item) : item));
    } catch {
        return null;
    }

    return typeof text === 'string' ? hashText(text) : null;
}
