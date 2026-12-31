# Changelog

## [Unreleased]

Initial development snapshot (`0.1.0`, not yet released).

### Added

- NDMF build pass (`FaceHubPlugin`) that isolates managed blend shape curves from the merged FX controller while preserving unrelated curves, object toggles, motion timing and native tracking controls.
- VRChat native face and eye tracking integration (SDK 3.10.6+) via `Forward to Animator`, with dynamic hand-gesture handoff, conflict validation and `FaceHub/Paused` parameter support.
- Dedicated editor windows under **FaceHub**: **Expression Manager**, **Expression Editor** and **Face Sculptor**, including live offscreen avatar preview, detachable panels and Unity Undo/Redo integration.
- Timeline-based authoring for multi-frame and looping `.anim` expression clips with keyframe editing and direct asset references.
- Three synchronized gesture assignment views: Single Hand, Matrix and Rules list.
- Language-independent standard English gesture names (`Any`, `Neutral`, `Fist`, `Open`, `Point`, `Victory`, `Rock`, `Gun`, `ThumbsUp`) and automatic clip naming with gesture context and ISO-style local timestamps.
- Default asset save folder fixed to `Assets/FaceHub/<AvatarName>` with cross-platform folder name sanitization.
- `en-US` and `zh-CN` editor localization infrastructure with dynamic Unity top-menu switching.
- EditMode regression test suite (`FaceHub.Tests`) covering NDMF isolation, Animator playback, native tracking forwarding, editor windows and localization.
