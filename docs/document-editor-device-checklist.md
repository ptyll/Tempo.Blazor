# DocumentEditor — real-device checklist (phone reading reflow)

Phase 40 of plan 146c7e1b tuned the reading reflow on a desktop Chromium with an emulated overlay scrollbar (`DocumentEditorRedesignPhase40E2ETests`). What an
emulation cannot prove is how a REAL phone paints it. Run this list on a real iOS Safari and a real Android Chrome (a phone, not a resized desktop window) and note
the result next to each step. A finding becomes an issue; the gutter is the token `--tm-document-reflow-gutter` (12 px on a phone container, 16 px above it),
so a tuning needs a CSS change only.

## Setup

1. Open the demo `/document-editor` (or `/canvas-engine-host`) over HTTPS on the device. The default phone view is the reading reflow (`PhoneReadingMode="Reflow"`).
2. Portrait, text size and "reduce motion" at the system defaults; repeat step group A with the system text size at the largest setting.
3. Devices to cover: **iOS Safari** (a notched iPhone and a 320 pt-wide one if available - iPhone SE) and **Android Chrome** (one phone at 360 dp, one narrower than 360 dp if available).

## A. Gutter and reading column (measure with a ruler or a screenshot at 1:1)

| Step | What to check | Expected |
|---|---|---|
| A1 | Distance from the screen edge to the first letter of a body paragraph, portrait | about 12 px on every phone width (the E2E allows the mockup + 4 px) |
| A2 | The right edge of the text against the screen edge | symmetrical to A1; no word touches the edge; no horizontal scroll of the page or of the document column |
| A3 | Overlay scrollbar (it appears while scrolling) | it does not cover the first letters of the lines; the text does not jump when it appears or hides |
| A4 | Pinch the text larger (up to 140 %) | the margin stays about the same in screen pixels; the column re-wraps; the reading place is kept |
| A5 | Rotate to landscape and back | the galley re-lays out once; the reading place is kept; the margin stays about 12 px |
| A6 | A table and a picture | the table cells wrap inside the column; the picture is never wider than the column |

## B. Panels and sheets

| Step | What to check | Expected |
|---|---|---|
| B1 | Insert > Link: the link sheet | ONE set of actions: Apply (primary), Remove (only for an existing link), Cancel - stacked, full width, clearing the home indicator / gesture bar; no Done in the header |
| B2 | The on-screen keyboard over the link sheet | the URL field is focused on open; the footer stays reachable above the keyboard |
| B3 | Insert > Image: the tabs | one row, no wrapped label (URL / Upload / Assets - also in Czech, Slovak and French); a long language scrolls the row sideways |
| B4 | Tap a date / drop-down content control | the editor of the field takes the focus; Escape or the Close button returns to the canvas (note where the focus rests after Escape on the phone sheet: the E2E does not assert it) |
| B5 | A locked or plain-text content control | the popover does NOT take the focus; typing continues in the canvas |

## C. Report

For each step write: device + OS + browser version, pass / fail, a screenshot for a fail. Link the results from the manual task of the plan (the real-device tuning
of the phone reading reflow). Nothing here blocks a release by itself; a fail in group A is a CSS token change, a fail in group B is a bug.
