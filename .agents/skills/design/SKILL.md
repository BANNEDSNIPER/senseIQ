---
name: design
description: Design, redesign, or audit interfaces using the Tastify workflow.
---

# Design

Apply this to the named screen or flow, or the one under discussion. Ask which one if neither is clear.

For SenseIQ, read `context/context.md` and `context/agents.md` first. SenseIQ's project-specific design brief wins where the examples differ. This is a native Windows Forms app: use platform equivalents, no browser toolchain or new runtime just for design.

1. Inspect the existing screen, visual style, UI stack, and primary user flow.
2. Set a visual direction before editing. Use Taste Skill and Anthropic Frontend Design for hierarchy, typography, spacing, and art direction, and Awesome DESIGN.md for design-system structure. Use Image to Code when a concept or supplied mockup would clarify the direction.
3. Apply the relevant rules below. For a critique or concept request, return findings or a concept without changing app files.
4. Check contrast, keyboard navigation, visible focus, text scaling, loading and error states, and reduced motion as relevant. Use Vercel's guidelines for web UI and Playwright CLI for runnable web surfaces.
5. Use Impeccable for critique. Use Motionify for focused motion work and Unslop for generic-pattern cleanup.

Consult the upstream sources below when the installed skill is unavailable.

## UI design and review

When building or reviewing an interface, identify the primary task, applicable states, and input methods. Apply the four or five rules most relevant to the screen. Preserve the product’s existing design language and platform conventions. Treat motion timings, sizes, and counts as starting points. Verify interaction with mouse, keyboard, touch where applicable, and reduced motion. When building, mention important decisions in one line each. When reviewing, report the location, principle, observable problem, and concrete fix.

### Spacing and alignment

- Use the existing spacing scale consistently. For a new scale, try 4, 8, 16, 24, 32, and 48 px. Use 8, 16, and 32 px as starting points for tight groups, default gaps, and section separation.
- Use smaller gaps within related groups and larger gaps between distinct sections. In a compact form, try 8 px between related fields and 32 px between groups.
- Keep the gap inside a group clearly smaller than the gap around it, so each label, caption, or price reads as part of its own item. A price should sit closer to its product than to the next card.
- Start list dividers where the row text starts, clear of avatars and leading icons. Full-width lines still suit section breaks and rows without leading artwork.
- Size control padding and heading separation around the type and the control's minimum hit area. The reel uses 10 px for button padding and 32 px after a large heading as examples.
- Check major edges against the layout grid, such as an 8 px grid. Keep optical adjustments and type-driven padding where they improve the result.

```css
.row { --lead: 40px; --gap: 12px; position: relative; display: flex; gap: var(--gap); }
.row > .avatar { flex: 0 0 var(--lead); }
.row + .row::before {
  content: ""; position: absolute; top: 0;
  inset-inline: calc(var(--lead) + var(--gap)) 0;
  border-top: 1px solid var(--hairline);
}
```

#### Optical alignment

- Center asymmetric artwork by eye inside its existing slot. Keep the hit area and focus ring fixed. Nudge a play triangle toward its point, to the right in a standard play button. Try about 1/12 of the glyph's width, and first check that the icon file doesn't already include the offset.
- Compare filled and outlined icons at their actual size. Adjust artwork size or stroke thickness to balance visual weight. Keep stroke weight, cap style, and corner joins consistent across the set. Scaling an icon scales its stroke, so a 24 px icon with a 2 px stroke draws about 1.33 px at 16 px. Use artwork made for that size or correct the stroke.
- Allow slight overshoot for curves and pointed tips when flat and curved shapes look uneven at equal measured heights. Let them extend slightly past the alignment edge too, usually by 1 to 3% of their size, without clipping.
- Judge visible gaps around curves and diagonals while keeping the main layout grid consistent.
- Slightly thin horizontal strokes when they look heavier than vertical strokes.
- Check light and dark versions at actual display size. If a light mark looks heavier on a dark surface, adjust its weight and keep it legible.

```css
.play-button { display: grid; place-items: center; }
.play-button svg { width: 24px; transform: translateX(2px); } /* 24 / 12 */

.icon {
  fill: none; stroke: currentColor; stroke-width: 1.5px;
  stroke-linecap: round; stroke-linejoin: round;
}
.icon * { vector-effect: non-scaling-stroke; } /* same stroke at every size */
```

- Use switches for on/off settings and segmented controls for compact named choices such as Grid/List. Make the active state readable through position, text, or shape as well as color.

[Optical alignment reference](https://www.anthonyalexander.me/optic)

### Nested corner radii

- For a child close to a rounded parent corner with an even inset on both sides, start with `inner radius = max(0, outer radius - inset)`. Measure from the parent’s outside edge to the child’s edge. Include any uniform border, padding, and child margin in the inset. For example, a 24 px card radius and an 8 px total inset give a 16 px child radius.
- When the child sits well away from the parent’s curve, use the child component’s normal radius. For unequal insets, judge each nearby corner against its actual spacing and check it at the layout’s tightest and roomiest sizes.

```css
.card {
  --radius: 24px; --border: 1px; --pad: 7px;
  border: var(--border) solid var(--hairline);
  border-radius: var(--radius); padding: var(--pad);
}
.card > .media { border-radius: max(0px, calc(var(--radius) - var(--border) - var(--pad))); } /* 16px */
```

### Typography

- **Shared baselines.** Align mixed-size text on one line by its baseline, especially prices, currencies, units, and billing periods. Use a deliberate offset only for a true superscript, such as a raised currency sign.
- **Stable numbers.** Use tabular figures for timers, counters, statistics, and other values that update in place or line up in columns. Confirm the font includes them. Proportional figures still suit running text and static display numbers.
- **Balanced headings.** Use `text-wrap: balance` on short headings so a single word isn't stranded on the last line. Browsers only balance a few lines, so use `text-wrap: pretty` for body text. Check narrow widths, larger text, and translated copy instead of adding manual line breaks.
- **Optical kerning.** Keep kerning on and inspect pairs such as AV, WA, and To at display sizes. Adjust a single pair only in fixed artwork such as a wordmark or hero title. Keep live text selectable and readable by screen readers.
- **Hanging punctuation.** Let an opening quotation mark hang outside the text edge in pull quotes and large display text when the margin has room. Keep it from clipping or causing horizontal scroll on narrow screens. Support for `hanging-punctuation` is limited, so include a fallback tuned to the font.

```css
.price { display: flex; align-items: baseline; gap: 4px; }
.timer, .stat, td.number { font-variant-numeric: tabular-nums; }
h1, h2, h3 { text-wrap: balance; font-kerning: normal; }

.pull-quote { hanging-punctuation: first; }
@supports not (hanging-punctuation: first) {
  .pull-quote { text-indent: -0.45em; } /* about one quote mark; tune per font */
}
```

### Color, emphasis, and surfaces

- **Simultaneous contrast.** Judge each color on the surface it actually sits on. The same gray or accent can look lighter, darker, or tinted on another background, so adjust it per surface when needed. Matching by eye doesn't replace measuring: aim for at least 4.5:1 for body text, and 3:1 for large text and essential control graphics.
- **Single primary accent.** Give each action group one visually dominant action and step the rest down to outline, tonal, or text styles. A group with no clear main action can have none. Quieter actions still need readable labels, visible focus, and full hit areas, and destructive actions need to stay recognizable.
- **Tinted neutrals.** Consider a slight brand hue in grays and surfaces so the palette feels related. Keep the chroma low, use one hue direction, and leave existing palette tokens alone unless the palette is in scope.
- **Dark-mode elevation.** Make sheets, menus, and dialogs slightly lighter than the dark surface beneath them, since shadows barely show there. Step up evenly with each level and recheck text contrast on the lightest one. Lift during a drag is covered under Elevation below.

```css
:root[data-theme="dark"] { /* hue 255 stands in for the brand hue */
  --surface-0: oklch(0.17 0.008 255); /* page */
  --surface-1: oklch(0.21 0.009 255); /* card */
  --surface-2: oklch(0.25 0.010 255); /* menu, sheet, dialog */
}
```

### Imagery

- **Photo scrims.** Put a localized gradient behind text on a photo instead of dimming the whole image. Test it with the brightest and busiest images the slot can receive, at every crop. This is separate from the modal Scrim below.
- **Focal-point cropping.** Keep faces, eyes, and the main subject in frame at every aspect ratio. Store a focal point with the image when the content varies, and use a different crop when one position can't work at all sizes.

```css
.hero { position: relative; }
.hero img { width: 100%; height: 100%; object-fit: cover; object-position: var(--focus, 50% 30%); }
.hero::after {
  content: ""; position: absolute; inset: 50% 0 0; pointer-events: none;
  background: linear-gradient(to top, rgb(0 0 0 / 0.72), transparent);
}
.hero .caption { position: absolute; inset: auto 24px 24px; z-index: 1; color: white; }
```

### Charts

- **Honest bars.** Start standard magnitude bar charts at zero so bar length matches the value: 50 is half as long as 100. Avoid broken axes and minimum bar lengths that distort the ratio. If small differences matter, label the values or use a dot or line chart with a clearly marked range.

```js
const barHeight = (value / maxValue) * plotHeight; // nonnegative values, baseline at 0
```

### Outside the browser

The CSS above illustrates the rule; use the platform's equivalent. In Qt Quick, use `anchors.baseline`, `font.features: { "tnum": 1 }` (Qt 6.6+), `font.kerning`, and `Image.PreserveAspectCrop` with the image's horizontal and vertical alignment. Where there's no equivalent, such as balanced wrapping, check the result by eye.

### Interaction and motion principles

1. **Visual stability.** Reserve space for late images, banners, embeds, skeletons, and field messages with dimensions, aspect ratio, or minimum height. Keep actionable targets stable. Prefer transform and opacity for visual motion. On the web, target CLS ≤0.1 and treat >0.25 as poor. [CLS thresholds](https://web.dev/articles/cls)
2. **Shared element transition.** Expand the same perceived element from its trigger, interpolating bounds, clipping, and radius. Preserve the crop with `object-fit: cover` where appropriate. Reverse to the originating card on close. Try 400–500 ms with `cubic-bezier(0.32, 0.72, 0, 1)` for a full-screen transition. Use View Transitions, Motion’s `layoutId`, or native shared-element behavior when available. Use a crossfade or instant swap for reduced motion.
3. **Chunking.** Format digits by context, such as 4-4-4-4 for many 16-digit cards, 4-6-5 for Amex, regional phone formatting, and groups of three or four for long codes. Preserve the caret and selection, accept formatted paste, normalize at validation, and use tabular numerals where alignment matters.
4. **Direct manipulation.** Preserve the grab point and follow pointer displacement 1:1 while held. Use pointer capture and transforms where appropriate. Apply momentum after release. Provide a click or tap alternative to nonessential dragging and keyboard access to the same outcome. [WCAG 2.2 dragging guidance](https://www.w3.org/WAI/WCAG22/Understanding/dragging-movements)
5. **User control and freedom.** For reversible actions, apply the UI change immediately and offer one clear Undo action. Start with 4–10 seconds when recovery is also available afterward or the timeout is accessible. Keep the data recoverable until the undo window ends. Confirm irreversible or high-impact actions with explicit wording such as “Delete 3 files.”
6. **Odometer effect.** Use fixed-width, clipped digit columns and animate only changed digits. Roll up for a rise and down for a fall. Try roughly 300 ms and a 30 ms stagger from the right. Swap immediately for reduced motion or frequently refreshed data.
7. **Menu aim.** Preserve an open submenu while the cursor crosses the triangle formed by its position and the submenu’s near edge. Try Floating UI’s `safePolygon` or a menu-aim delay around 300 ms. Use tap for touch and support keyboard navigation.
8. **Skeleton screens.** Match skeleton dimensions to the content. Try a 160 ms ease-out reveal and one shared shimmer, with a static placeholder for reduced motion. A brief wait can need no separate indicator. Use a skeleton for a loading screen, a small spinner for a local task, and meaningful progress for longer operations. Keep immediate press feedback separate from the delayed loading indicator.
9. **Elevation.** On grab, try scale 1.03–1.06, tilt 2–4°, and a stronger shadow over around 150 ms. Lighten the picked-up surface in a dark theme when needed. Show the destination gap and settle into it around 160 ms after release. Keep decorative lift separate from the element’s pointer tracking.
10. **Scrim.** Dim a genuinely modal background, lock background scrolling, manage focus, and restore focus on close. Start near 32% black and test 60–75% on dark surfaces if extra separation is useful. Try a 200 ms entrance and a quicker exit. Allow scrim dismissal when it is safe. Leave menus, popovers, and toasts nonmodal.
11. **Shape morphing.** Keep the button center and reserved footprint stable. Fade the label and morph the button to a circular progress indicator in about 200 ms, then restore the button and draw a check in about 180 ms. Give quick successes a direct confirmation. Expose a pending state and block duplicate submissions. Announce success or failure independently of the animation.
12. **Illusion of completeness.** Where scrolling is easy to miss, reveal part of the next item or section. A row showing roughly 3½ cards can communicate overflow. Keep keyboard access and visible controls where needed. Use start-aligned snap only when it helps browsing and keeps all content reachable.
13. **Inline validation.** Show known requirements early and acknowledge each one as it is met. A small 260 ms pop is optional. Show errors after blur or submit, clear them as soon as the input becomes valid, and preserve the entered text. Reserve message space and associate help and errors with the field.
14. **Inertial scrolling.** Prefer native scrolling. On a custom canvas or map, estimate release velocity from the last 50–100 ms and decay it immediately. Apple-style rates of 0.998 or 0.99 per ms are starting points. At a rate expressed per millisecond, the projected distance is `velocityPerSecond / 1000 * rate / (1 - rate)`. Use a restrained rubber-band return at boundaries where it clarifies the limit.
15. **Change blindness.** Put feedback near the action or guide attention to the actual change. A roughly 400 ms item-to-target animation followed by a single 200 ms pulse can work for a distant target. Use a clear status message or accessible live region and an instant confirmation for reduced motion.
16. **Progressive disclosure.** Put frequently used controls up front. Start with the three most relevant settings if helpful. Label secondary settings by what they contain, and aim for no more than two levels where possible. Keep defaults safe and reversible.
17. **Common fate.** During a group drag, move every selected item on the same frame and path while preserving their relative positions. Keep unrelated items stable. Reserve stagger for optional entry effects.
18. **Visibility of system status.** Aim for immediate visual feedback, with about 0.1 s feeling immediate and about 1 s maintaining flow. Around 10 s, show real progress, a phase or amount completed, an estimate if reliable, and cancel when supported. Use indeterminate status when work cannot be measured. Prefer rounded milestones and honest progress over fabricated percentages.
19. **Toast stacking.** Start with at most three visible, newest in front. Try 14 px offsets and 5% scale reductions per older layer, with older text revealed on expansion. Support focus or an explicit control as well as hover, and pause timers during interaction. Start around 4 s for informational toasts and 356 px width with a viewport cap. Keep important messages available, announce routine updates politely, and avoid covering primary actions.

Apply standard UX laws (proximity, similarity, Fitts, Hick, recognition over recall, progressive disclosure, Doherty threshold) where they fit; they are not a checklist.

Before shipping, exercise layout stability, drag alternatives, undo and confirmations, progress and recovery, validation timing, local feedback, and reduced motion. For motion reference images, incorporate only practices that are legible and applicable.

### Visual QA checklist

Check the items that apply, at actual display size, in light and dark themes, and at narrow and wide widths.

- [ ] **Color:** Colors look right and meet contrast on their real backgrounds. Neutrals share one undertone.
- [ ] **Depth:** In dark mode, sheets, menus, and dialogs are subtly lighter than what's beneath them.
- [ ] **Optical balance:** Play triangles and other asymmetric icons look centered. Round and pointed shapes look as large as their flat neighbors.
- [ ] **Icons:** Stroke weight, caps, and joins match across the interface.
- [ ] **Corners:** Nested radii follow the outer radius minus the full inset, including borders and padding.
- [ ] **Type:** Mixed sizes share a baseline, headings leave no stranded word, and large letter pairs and opening quotes look even.
- [ ] **Numbers:** Changing values don't shift the layout.
- [ ] **Grouping:** Related items sit closer together than unrelated ones, and every price clearly belongs to its product.
- [ ] **Dividers:** List separators start at the text, clear of avatars and icons.
- [ ] **Emphasis:** Each action group has at most one dominant action, and the others are still easy to read and reach.
- [ ] **Images:** Text stays readable over the brightest photo, and crops keep faces and subjects in frame.
- [ ] **Charts:** Magnitude bars start at zero and their lengths match the values.

Visual principles adapted from @ali.builds.things, "18 Visual Tricks AI Always Misses".

## Upstream sources

- [Taste Skill](https://github.com/Leonxlnx/taste-skill)
- [Vercel Web Design Guidelines](https://github.com/vercel-labs/agent-skills/tree/main/skills/web-design-guidelines)
- [Image to Code](https://github.com/Leonxlnx/imagegen-skills/tree/main/skills/image-to-code)
- [Awesome DESIGN.md](https://github.com/VoltAgent/awesome-design-md)
- [Playwright CLI](https://github.com/microsoft/playwright-cli)
- [Anthropic Frontend Design](https://github.com/anthropics/skills/tree/main/skills/frontend-design)
- [Impeccable](https://github.com/pbakaus/impeccable)
- [Emil Kowalski's motion skills](https://github.com/emilkowalski/skills)
