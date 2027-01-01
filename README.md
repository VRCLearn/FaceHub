<p align="center">
  <a href="https://github.com/VRCLearn/FaceHub"><img src="docs/assets/icon.svg" width="84" alt="FaceHub"></a>
</p>

<p align="center">
  <strong>English</strong>&nbsp;·&nbsp;<a href="docs/README.ja-JP.md">日本語</a>&nbsp;·&nbsp;<a href="docs/README.ko-KR.md">한국어</a>&nbsp;·&nbsp;<a href="docs/README.zh-CN.md">简体中文</a>&nbsp;·&nbsp;<a href="docs/README.zh-TW.md">繁體中文</a>
</p>

<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/assets/banner-dark.png">
    <source media="(prefers-color-scheme: light)" srcset="docs/assets/banner.png">
    <img src="docs/assets/banner.png" width="100%" alt="FaceHub">
  </picture>
</h1>

<p align="center">
  Non-destructive facial sculpting, expression authoring, gesture management and native face tracking integration for VRChat avatars via NDMF.
</p>

<p align="center">
  <a href="https://vrclearn.github.io/FaceHub/"><img src="docs/assets/buttons/en-US/vpm.svg" alt="Install with VPM"></a>
  <a href="https://github.com/VRCLearn/FaceHub/releases"><img src="docs/assets/buttons/en-US/download.svg" alt="Download .unitypackage"></a>
  <a href="#install-via-git"><img src="docs/assets/buttons/en-US/upm.svg" alt="Install via Git"></a>
</p>

<p align="center">
  <a href="https://github.com/VRCLearn/FaceHub/releases"><img src="https://img.shields.io/github/v/release/VRCLearn/FaceHub?include_prereleases&amp;label=version&amp;color=1c6b50" alt="FaceHub version"></a> &nbsp; · &nbsp; Unity 2022.3+ &nbsp; · &nbsp; FaceHub → Expression Manager
</p>

<p align="center">
  <a href="docs/guide.en-US.md">Open the guide</a> &nbsp; · &nbsp; <a href="https://vrclearn.github.io/FaceHub/index.json">VPM</a> &nbsp; · &nbsp; <a href="https://github.com/VRCLearn/FaceHub/releases">Releases</a> &nbsp; · &nbsp; <a href="CHANGELOG.md">Changelog</a>
</p>

## Features

- **Face Sculptor**: Maintain multiple non-destructive base-face profiles with split-view comparison against the original face and live expression previews.
- **Expression Editor**: Edit standalone `.anim` files directly with a timeline, keyframes, loop controls, hover-to-preview blend shape browsing and detachable panels.
- **Gesture Views**: Configure hand gestures across three synchronized views — **Single Hand**, **Matrix** and **Rules** — using language-independent standard English gesture names (`Any`, `Neutral`, `Fist`, `Open`, `Point`, `Victory`, `Rock`, `Gun`, `ThumbsUp`).
- **VRChat Native Face Tracking**: Works with VRCSDK 3.10.6+ native face and eye tracking (`UserEyeTracking` / `UserFaceTracking`), automatically forwarding overlapping shapes through `Forward to Animator` with conflict validation.
- **NDMF FX Isolation**: Runs after Modular Avatar during NDMF Transforming to strip only managed blend shape curves from the merged FX controller while leaving unrelated animations, bones, materials and toggles intact.

## Install via Git

In Unity, open **Window → Package Manager**, choose **+ → Add package from git URL**, paste the URL below and select **Add**.

```text
https://github.com/VRCLearn/FaceHub.git?path=/Packages/com.vrclearn.facehub
```

## Development

This project targets Unity `2022.3.22f1`, VRCSDK Avatars `3.10.6`, NDMF `1.15.4` and Modular Avatar `1.20.2`. Restore VPM dependencies from `Packages/vpm-manifest.json` using VCC or VPM.

EditMode regression tests live under `Assets/Tests` and run without any user avatar assets:

```powershell
New-Item -ItemType Directory -Path TestResults -Force
unity test . --editor-version 2022.3.22f1 --mode EditMode --filter FaceHub.Tests --output "$PWD\TestResults\edit.xml" --timeout 600 -- -logFile "$PWD\TestResults\edit.log"
```

## License

[MIT](LICENSE-MIT) OR [Apache-2.0](LICENSE-APACHE)
