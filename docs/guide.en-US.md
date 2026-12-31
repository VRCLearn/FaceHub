# FaceHub Guide

[FaceHub](../README.md)

## Installation

FaceHub targets Unity `2022.3` with VRCSDK Avatars `>=3.10.6 <3.11.0`, NDMF `>=1.15.4`, and Modular Avatar `>=1.20.2`.

1. Add the FaceHub VPM listing (`https://vrclearn.github.io/FaceHub/index.json`) in VRChat Creator Companion (VCC) or ALCOM and install **FaceHub**, or place `Packages/com.vrclearn.facehub` into your avatar project.
2. Restore the required VPM dependencies before opening Unity. No third-party packages are bundled inside FaceHub.

## Language

Open **FaceHub → Expression Manager**, **Expression Editor**, or **Face Sculptor** and use the toolbar picker to switch between **English (US)** and **简体中文**. The three submenu items under **FaceHub** update immediately. The choice is saved locally in Unity Editor preferences and does not rename files, blend shapes, or sculpt profiles.

## Selecting an Avatar

Open **FaceHub → Expression Manager**. When a single avatar is present in the scene, it is selected automatically. With multiple avatars, select any child of the target avatar in the Hierarchy first, or switch from the toolbar dropdown. Opening the window does not modify the scene.

## Authoring Expression Files

1. Open **FaceHub → Expression Editor**. Drag a standalone `.anim` file into the **Clip** field, use the picker button, or click **New**.
2. New, copy and Save As dialogs always default to `Assets/FaceHub/<AvatarName>` (sanitized for cross-platform folder names). Expression files created from a gesture slot use `Left_<Gesture>`, `Right_<Gesture>`, or `<Left>_<Right>` plus a local timestamp (`yyyy-MM-ddTHH-mm-ss`). Unbound expressions default to `NewExpression_<timestamp>.anim`.
3. Edits modify the active `.anim` directly and affect every avatar referencing it. Use **Save As** to duplicate before editing, and **Save** to flush changes to disk.
4. Browse or search blend shapes on the right (including initials matching such as `ebr` for `eye_brink_1_R`). Hover to preview and click to add with an initial weight of `100`. Use the **Panels** menu to detach and reattach the three panes.
5. Scrub the timeline, jump between frames or keyframes, and adjust weights to insert keys automatically. Adding a curve mid-timeline records the base-face value at frame `0`. **Loop** modifies the clip's loop setting.

## Assigning Gestures

1. Drag an `.anim` file onto a gesture slot, or pick one from the **Library**. Click **+** on an empty slot to create and bind a new clip directly.
2. All gesture views share standard English names: `Any`, `Neutral`, `Fist`, `Open`, `Point`, `Victory`, `Rock`, `Gun`, and `ThumbsUp`.
3. **Single Hand** configures each hand independently; **Matrix** displays left-by-right combinations (arrows mark inherited rules); **Rules** evaluates top-to-bottom where the first match wins.
4. **Settings** shows what FaceHub owns at build time. Uncheck **Enable FaceHub on build** to keep your configuration while disabling the build pass.

## Face Sculpting & Comparison

Open **FaceHub → Face Sculptor**. Adding your first blend shape creates a profile initialized with the avatar's current weights. Switch, rename, or Save As profiles below, preview expressions in the upper right, and drag the comparison slider beneath the preview to compare the original face against the active sculpt.

An expression target of `0` always resolves to `0`; shapes without a curve fall back to the active sculpt weight.

## VRChat Native Face Tracking

- Configure [Face Tracking](https://creators.vrchat.com/avatars/face-tracking/) in the VRC Avatar Descriptor first.
- Shapes driven by both gestures and SDK face tracking are automatically switched to **Forward to Animator** during NDMF builds using `UserEyeTracking` / `UserFaceTracking`. Unmapped shapes can either stay active or pause during tracking.
- `FaceHub/Paused` is a build-time FX Bool parameter that pauses gestures while keeping tracked shapes active. No Expression Menu or synced parameters are added automatically.
- Advanced toggles can clear eye or mouth commands on FX Tracking Control states to `NoChange`.

## Ownership Boundaries

FaceHub runs during NDMF Transforming after Modular Avatar merges controllers. It removes only explicit blend shape curves matching managed targets from the merged FX controller while preserving unrelated curves, object toggles, motion timing, and original project assets.

- Non-blend-shape curves (bones, materials, toggles) remain in `.anim` files untouched, and do not currently participate in FaceHub gesture playback.
- Other Playable Layers, subsequent plugins, and runtime scripts are outside this pass's scope.
- Preview sliders simulate input intensity and do not connect to a camera or headset; verify live tracking and remote sync inside VRChat.

## License

[MIT](../LICENSE-MIT) OR [Apache-2.0](../LICENSE-APACHE)
