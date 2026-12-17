# Responsive windows

Every Studio window must stay usable when it is docked in a narrow column. No text may be cut off and no window may need a horizontal scroll bar.

## What the core does

`StudioTheme.Apply(root)` also calls `StudioResponsive.Install(root)`. From then on:

- The root has the class `studio-window`.
- Below 560 px it also has `studio-narrow`; below 380 px it has `studio-narrow` and `studio-compact`.
- Every `ScrollView` of the window scrolls vertically only, and its horizontal scroller is hidden. A scroll view that really needs both directions, such as a canvas, adds the class `studio-scroll-both`.

## Rules for a module style sheet

1. **Rows wrap.** A row of buttons or fields gets `flex-wrap: wrap` (or the shared class `studio-row`) so what does not fit goes to the next line.
2. **Text wraps.** Use `white-space: normal` for messages and descriptions. Use an ellipsis only for single-line names that have a tooltip, such as paths, and give them `flex-shrink: 1` and `min-width: 0`.
3. **Small fixed pieces keep their size.** Badges, status words and icons use `flex-shrink: 0` (class `studio-fixed`).
4. **Never fix a width that is wider than a narrow window.** Use `min-width` for the smallest useful size, and `flex-basis: 0` with `flex-grow: 1` for a text that takes the free room beside a button.
5. **Two panels side by side stack when narrow.** Put the rule under `.studio-narrow`, for example `.studio-narrow .my-split { flex-direction: column; }`.
6. **Secondary columns hide when narrow.** Use `.studio-narrow .my-column { display: none; }` or the class `studio-hide-narrow`.

The rules for a wide window must not depend on `.studio-narrow`: a module can be newer than the core, and then it simply keeps its wide layout.

## Shared classes

| Class | Effect |
| --- | --- |
| `studio-row` | A row that wraps; its buttons get a small gap. |
| `studio-grow` | Takes the free room of a row and may shrink below its content. |
| `studio-text` | Wrapping text that may shrink. |
| `studio-ellipsis` | One line that ends in an ellipsis. |
| `studio-fixed` | Keeps its size. |
| `studio-hide-narrow` | Hidden below 560 px. |
