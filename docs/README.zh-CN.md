<p align="center">
  <a href="https://github.com/VRCLearn/FaceHub"><img src="assets/icon.svg" width="84" alt="FaceHub"></a>
</p>

<p align="center">
  <a href="../README.md">English</a>&nbsp;·&nbsp;<a href="README.ja-JP.md">日本語</a>&nbsp;·&nbsp;<a href="README.ko-KR.md">한국어</a>&nbsp;·&nbsp;<strong>简体中文</strong>&nbsp;·&nbsp;<a href="README.zh-TW.md">繁體中文</a>
</p>

<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/banner-dark.png">
    <source media="(prefers-color-scheme: light)" srcset="assets/banner.png">
    <img src="assets/banner.png" width="100%" alt="FaceHub">
  </picture>
</h1>

<p align="center">
  面向 VRChat Avatar 的非破坏式 NDMF 捏脸、表情制作、手势管理与原生面捕集成工具。
</p>

<p align="center">
  <a href="https://vrclearn.github.io/FaceHub/"><img src="assets/buttons/zh-CN/vpm.svg" alt="通过 VPM 安装"></a>
  <a href="https://github.com/VRCLearn/FaceHub/releases"><img src="assets/buttons/zh-CN/download.svg" alt="下载 .unitypackage"></a>
  <a href="#install-via-git"><img src="assets/buttons/zh-CN/upm.svg" alt="通过 Git 安装"></a>
</p>

<p align="center">
  <a href="https://github.com/VRCLearn/FaceHub/releases"><img src="https://img.shields.io/github/v/release/VRCLearn/FaceHub?include_prereleases&amp;label=version&amp;color=1c6b50" alt="FaceHub version"></a> &nbsp; · &nbsp; Unity 2022.3+ &nbsp; · &nbsp; FaceHub → 表情管理
</p>

<p align="center">
  <a href="guide.zh-CN.md">使用指南</a> &nbsp; · &nbsp; <a href="https://vrclearn.github.io/FaceHub/index.json">VPM</a> &nbsp; · &nbsp; <a href="https://github.com/VRCLearn/FaceHub/releases">发行版</a> &nbsp; · &nbsp; <a href="../CHANGELOG.md">更新日志</a>
</p>

## 功能亮点

- **捏脸制作台**：维护多套非破坏式基础脸方案，支持滑块对比原脸与带表情试妆。
- **表情制作台**：直接编辑独立 `.anim` 文件，支持时间轴、关键帧、循环设置、形态键悬停试看及可分离面板。
- **三种手势视图**：在**单手**、**矩阵**和**规则列表**之间同步编辑，统一使用标准英文手势名（`Any`、`Neutral`、`Fist`、`Open`、`Point`、`Victory`、`Rock`、`Gun`、`ThumbsUp`）。
- **VRChat 原生面捕**：适配 VRCSDK 3.10.6+ 原生面捕与眼追（`UserEyeTracking` / `UserFaceTracking`），通过 `Forward to Animator` 实现同一形态键在手势与追踪间的动态切换和冲突检查。
- **NDMF FX 隔离**：在 Modular Avatar 合并后仅剥离受管形态键的 FX 曲线，保留其余动画、骨骼、材质与开关曲线。

<a id="install-via-git"></a>

## 通过 Git 安装

在 Unity 中打开 **Window → Package Manager**，选择 **+ → Add package from git URL**，粘贴下方地址并点击 **Add**。

```text
https://github.com/VRCLearn/FaceHub.git?path=/Packages/com.vrclearn.facehub
```

## 开发与测试

开发工程使用 Unity `2022.3.22f1`、VRCSDK Avatars `3.10.6`、NDMF `1.15.4` 和 Modular Avatar `1.20.2`。通过 VCC 或 VPM 还原 `Packages/vpm-manifest.json` 依赖。

```powershell
New-Item -ItemType Directory -Path TestResults -Force
unity test . --editor-version 2022.3.22f1 --mode EditMode --filter FaceHub.Tests --output "$PWD\TestResults\edit.xml" --timeout 600 -- -logFile "$PWD\TestResults\edit.log"
```

## License

[MIT](../LICENSE-MIT) OR [Apache-2.0](../LICENSE-APACHE)
