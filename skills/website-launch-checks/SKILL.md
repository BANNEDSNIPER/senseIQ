---
name: website-launch-checks
description: Review a public website or app for launch readiness across privacy, accessibility, trust, and applicable policy disclosures. Use before public releases or when asked for the user's saved website checks.
---

# Website Launch Checks

Use for SenseIQ public distribution or a future public website. Scope to real features; private desktop testing does not require website-only components. Read context/context.md. Do not publish automatically.

Inspect actual features, data collection, audience, business model, and intended launch regions. Ask for jurisdiction or other missing facts only when they materially change the findings. Keep this review proportional to the product and release scope.

Review relevant privacy notices, terms, cookie disclosures and consent behavior, refund disclosures where purchases exist, and other applicable legal concerns. Check form consent, data minimization, analytics, trackers, and third-party embeds against what the implementation actually does. Verify current authoritative guidance before making jurisdiction-specific legal claims. Distinguish confirmed requirements, conditional issues, and recommended practices; do not declare every checklist item mandatory or promise legal compliance.

Check meaningful image alternatives, readable contrast, keyboard navigation, visible focus, understandable button labels, accessible form labels and error messages, and relevant accessibility standards. Test observable behavior where possible.

Check truthful claims and testimonials, accurate business and contact details, image usage rights, and consistency between disclosures and product behavior. Flag missing evidence without inventing policies, reviews, business facts, or licenses.

Return prioritized findings with affected pages or components, supporting evidence, applicability, and practical fixes. If implementation is requested, make supported changes within scope and surface decisions requiring real business facts. Review alone does not authorize publishing, changing consent settings in external accounts, or sending messages. Report verification limits and unresolved launch decisions.

## Website features to consider

Add these where they solve a specific task. Check existing features before adding another implementation.

| Feature | When it belongs |
| --- | --- |
| Site search | Users need to find content that navigation alone cannot expose efficiently. |
| Dark-mode toggle | Both themes are supported. Honor system preference and persist an explicit choice. |
| Contact button | There is a real, useful support or contact route. |
| Loading animations | There is a wait worth communicating. Apply principles 8 and 18. |
| Sticky header | Persistent navigation helps on long pages. Keep anchor destinations and focus visible. |
| Cookie banner | The site’s actual consent requirements call for one. |
| Hover states | Controls need interaction feedback. Provide visible focus and appropriate touch feedback too. |
| Progress bars | Progress can be measured or useful phases can be shown. |
| Password toggle | Password entry benefits from revealing the value. Use an accessible toggle and allow paste. |
| Mobile menus | The navigation needs a compact viewport treatment with accessible open, close, and focus behavior. |
| Copy buttons | Users regularly reuse commands, codes, or links. Confirm actual clipboard success. |
| FAQ sections | Real recurring questions can be answered there without hiding essential instructions. |
| Back to top | A long page makes returning to the start a repeated task. |
| Confirm modals | An irreversible or high-impact action warrants explicit confirmation. Apply principle 5. |
| Updated dates | Recency affects trust or applicability, and the date reflects an actual revision. |
| Print stylesheet | People print or export the content. Check the printed layout. |
| Skip to content | Repeated web navigation precedes main content. Give keyboard users a visible-on-focus bypass. |
| UTM tracking | Campaign attribution is explicitly in scope and consistent with the site’s privacy choices. |
| Error state | An action can fail. Preserve work, explain the outcome, and offer recovery. |
| Success state | An important operation completes. Confirm what happened and show the next step if needed. |
