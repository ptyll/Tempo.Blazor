// A spell checker built from a marshalable word list. Its own module so the canvas engine's proofing service does not reach the facade of the legacy render host
// (core-editor.mjs imports render-host.mjs) just to get this pure function.

// R.5.23c — build a spell checker from a marshalable word list (C#/JSON friendly):
//   { flagged: [...] }       → those words are misspelled
//   { known: [...] }         → anything NOT in the list is misspelled
//   { suggestions: { word: [...] } } → replacement candidates surfaced in the context menu
export function buildWordListChecker(options) {
    const o = options || {};
    const flagged = new Set((o.flagged || []).map(function (w) { return String(w).toLowerCase(); }));
    const known = o.known ? new Set((o.known || []).map(function (w) { return String(w).toLowerCase(); })) : null;
    const suggestions = o.suggestions || {};
    return {
        isMisspelled: function (word) {
            const w = String(word == null ? '' : word).toLowerCase();
            if (!w) return false;
            if (known) return !known.has(w);
            return flagged.has(w);
        },
        suggest: function (word) {
            const w = String(word == null ? '' : word);
            return suggestions[w] || suggestions[w.toLowerCase()] || [];
        },
    };
}
