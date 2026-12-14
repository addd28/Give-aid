# GiveAid hand and heart animation

New illustration created with built-in ImageGen using the user's GIF as a conceptual
reference. Animation composed and encoded locally with Node.js, sharp and gifenc.
The original uploaded GIF is unchanged. CampaignProgress displays the v2 80px GIF
in the circular badge at the end of the fundraising progress bar. For campaigns
currently accepting donations, the badge opens the campaign's donation popup.

## Current version v2

- `hand-heart-giveaid-v2-80.gif`: transparent 80 × 80 GIF used by the progress badge.
- `hand-heart-giveaid-v2.gif`: transparent 160 × 160 GIF.
- `hand-heart-giveaid-v2.webp`: animated WebP with full alpha.
- `hand-heart-giveaid-v2.png`: static reduced-motion fallback, with the heart in the palm.

The hand waves around its wrist through a 28 degree arc. The heart starts in
the palm, rises gently by 18px in the 160px canvas and lands with a small squash.
Two inviting waves and bounces form a seamless 3 second loop. This version
reuses the existing generated raster hand/heart, with no new illustration generation.
Script: `artifacts/giveaid-heart-icon/animate-icon-v2.cjs`.

## Previous version v1

- `hand-heart-giveaid-v1-80.gif`: transparent 80 × 80 GIF, 60 frames, 3 second loop.
- `hand-heart-giveaid-v1.gif`: transparent 160 × 160 GIF, same animation.
- `hand-heart-giveaid-v1.webp`: animated 160 × 160 WebP with full alpha.
- `hand-heart-giveaid-v1.png`: static 160 × 160 PNG for reduced motion.

Palette follows theme.css: forest green #356859, sage #C9DCCB and #DCE8DD,
and cream #FAF7F0. Intended for the cream/white circular Donate button background.
Motion: two soft heart pulses, a gentle upward float, subtle hand lift, and three
staggered green/sage sparkles. No flashes or rapid changes.

The component uses the PNG when `prefers-reduced-motion: reduce` is set.
If the selected image fails to load or decode, CampaignProgress retries with the
static PNG outside the picture element. If that also fails, an inline hand/heart
icon keeps the badge visible without another image request. The Donate link
continues to target the same campaign. The small badge loads eagerly.
The GIF at 160px supports display around 48–80 CSS pixels on high density screens.

## Generation prompt

Create ONE new small UI icon for the Give-AID charity website. Use the attached
hand-with-heart icon only as a conceptual reference, not a tracing. A graceful
open palm facing upward occupies the LOWER HALF of a square canvas, with a
distinct heart FLOATING separately above it in the UPPER HALF. This asset will
be animated later, so the heart and hand MUST NOT touch: leave a clear transparent
horizontal gap around the middle of the canvas, with heart entirely above y=45%
and hand entirely below y=54%. The hand enters diagonally from the bottom-left
and gently cradles empty space under the heart, fingers toward the upper-right.
Clean friendly vector-like flat 2D illustration with smooth rounded forest-green
outlines (#356859), sage-green fills (#C9DCCB and #DCE8DD), heart filled
forest-green with a subtle lighter green highlight. A small cream-colored sleeve
cuff with green outline is fine. Match the current muted botanical Give-AID
palette, no orange, no lettering, no circular badge or enclosing frame, no
background, no shadow outside icon, no sparkles (these will be added in
animation). Bold legible contours with approximately 5% padding on each side,
centered composition, intended to read beautifully at 48-80px in a donate button.
Sharp professional icon, restrained and fresh, not 3D, not photorealistic.
Actual transparent alpha background.

Reproduction script and validation report: `artifacts/giveaid-heart-icon/`.
