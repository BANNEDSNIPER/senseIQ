---
name: motionify
description: Improve UI animations, transitions, micro-interactions, loading states, and responsive feedback. Use for motionify requests or focused interface motion work, preserving accessibility and existing behavior.
---

# Motionify

SenseIQ scope: read context/context.md and context/agents.md before applying. Use Windows-native equivalents; no new runtimes or unnecessary animations during capture or analysis.

Motion should make an interface feel better without making it slower or needlessly flashy. Informed by https://github.com/LemonFace0309/charles-skills/tree/main/skills/charles-ux-animation.

Inspect the requested interactions and the project's existing animation tools. Establish what each animation communicates, its trigger, how frequently it runs, and whether users can interrupt it.

Use the current stack and shared timing tokens. Prefer simple CSS transitions for ordinary state changes; use existing animation libraries for layout, exit, or gesture-driven motion when they provide a clear benefit. Avoid adding dependencies for small transitions.

Give immediate feedback to user input. Keep frequent interactions brief. Use easing and coherent entry/exit directions to explain continuity and spatial relationships. Reserve stagger, spring, anticipation, and expressive effects for interactions that benefit from them. Keep sequences from delaying task completion. Ensure interruption, rapid repeated actions, and reversals settle correctly.

Support prefers-reduced-motion, keyboard and touch input, visible focus, and stable layouts. Avoid essential information conveyed only by movement. Keep loading, success, error, and optimistic feedback truthful, and preserve recovery on failure. Prefer transform and opacity when appropriate; inspect performance rather than assuming smoothness.

## Toggle motion

- Commit the on/off state immediately. Keep the hit area and surrounding layout stable while animating the thumb, icon, or track within its footprint.
- Reserve elastic or liquid effects for featured controls. Keep everyday switches direct.
- Under reduced motion, show the new state immediately. Test repeated reversals before the animation finishes and check that the final visual and accessible state match the actual value.

Verify key interactions, reduced motion, repeated activation, and relevant mobile behavior when the app can be run.

## Motion treatments

- **Crossfade icons with blur.** Keep both icons aligned in a stable slot. Use a slight blur only when it reads clearly. Expose the current state or action with an accessible label.
- **Reveal with masks.** Reveal within existing bounds using clipping or a mask. Keep essential information available regardless of animation.
- **Stage the focus.** Give the active element or dialog visual emphasis and predictable keyboard focus. Restore the previous focus when dismissing an overlay. Avoid motion that delays input.

- **Stagger list rows.** Use a short stagger for the first few visible rows on entry when it helps people scan. Keep every row usable as soon as it renders. Reveal long or frequently refreshed lists together and keep grouped drags synchronized.
- **Give dropdowns a quick entrance.** Use about 250 ms as a starting point for the visual transition. Open the menu and enable its controls immediately.
- **Make exits shorter.** Dismiss overlays faster than they open unless a reverse shared-element transition needs time to preserve context. Restore focus and let the next interaction proceed promptly.
- **Start popovers at 0.95 scale.** Combine a small scale-up to 1 with a fade from the trigger or anchor edge. Keep the layout and hit targets stable.
- **Use squash and stretch selectively.** Reserve a subtle deformation for expressive objects or feedback that benefits from a sense of weight. Keep text, icons with fixed proportions, and everyday controls crisp.
- **Use anticipation as feedback.** A brief press or compression can prepare the eye for an intentional transition. Start the action immediately and keep the effect optional.
- **Allow brief follow-through.** Let a lifted or released object settle after it reaches its destination if that helps explain the movement. Preserve the pointer relationship during the drag.
- **Use arcs for expressive moves.** An arc can guide the eye between clearly related points, such as an item moving to a cart. Use a direct path for alignment and pointer tracking.
- **Use ease-in-out for moves between positions.** Use it for an element traveling between two resting states. Use ease-out for entrances and release momentum that should respond immediately.
- **Keep everyday UI free of bounce.** Give menus, toolbars, and routine controls a clean stop. Reserve spring overshoot for occasional expressive feedback where it communicates something.

Use a simple fade or immediate swap under reduced motion. Keep focus, status, and available controls clear with motion disabled. [WCAG guidance on animation from interactions](https://www.w3.org/WAI/WCAG22/Understanding/animation-from-interactions.html)

The Design skill's interaction and motion principles carry specific timings for transitions, toasts, skeletons, and scrims.
