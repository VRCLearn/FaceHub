<p align="center">
  <a href="https://github.com/VRCLearn/FaceHub"><img src="assets/icon.svg" width="84" alt="FaceHub"></a>
</p>

<p align="center">
  <a href="../README.md">English</a>&nbsp;·&nbsp;<a href="README.ja-JP.md">日本語</a>&nbsp;·&nbsp;<a href="README.ko-KR.md">한국어</a>&nbsp;·&nbsp;<a href="README.zh-CN.md">简体中文</a>&nbsp;·&nbsp;<strong>繁體中文</strong>
</p>

<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/banner-dark.png">
    <source media="(prefers-color-scheme: light)" srcset="assets/banner.png">
    <img src="assets/banner.png" width="100%" alt="FaceHub">
  </picture>
</h1>

<p align="center">
  面向 VRChat Avatar 的非破壞式 NDMF 捏臉、表情製作、手勢管理與原生面捕整合工具。
</p>

<p align="center">
  <a href="https://vrclearn.github.io/FaceHub/"><img src="assets/buttons/zh-TW/vpm.svg" alt="透過 VPM 安裝"></a>
  <a href="https://github.com/VRCLearn/FaceHub/releases"><img src="assets/buttons/zh-TW/download.svg" alt="下載 .unitypackage"></a>
  <a href="#install-via-git"><img src="assets/buttons/zh-TW/upm.svg" alt="透過 Git 安裝"></a>
</p>

<p align="center">
  <a href="https://github.com/VRCLearn/FaceHub/releases"><img src="https://img.shields.io/github/v/release/VRCLearn/FaceHub?include_prereleases&amp;label=version&amp;color=1c6b50" alt="FaceHub version"></a> &nbsp; · &nbsp; Unity 2022.3+ &nbsp; · &nbsp; FaceHub → Expression Manager
</p>

<p align="center">
  <a href="guide.zh-TW.md">使用指南</a> &nbsp; · &nbsp; <a href="https://vrclearn.github.io/FaceHub/index.json">VPM</a> &nbsp; · &nbsp; <a href="https://github.com/VRCLearn/FaceHub/releases">發行版</a> &nbsp; · &nbsp; <a href="../CHANGELOG.md">更新日誌</a>
</p>

## 功能亮點

- **捏臉製作台**：維護多套非破壞式基礎臉方案，支援滑桿對比原臉與帶表情預覽。
- **表情製作台**：直接編輯獨立 `.anim` 檔案，支援時間軸、關鍵影格、循環設定、形態鍵懸停預覽及可分離面板。
- **三種手勢檢視**：在**單手**、**矩陣**與**規則清單**之間同步編輯，統一使用標準英文手勢名稱（`Any`、`Neutral`、`Fist`、`Open`、`Point`、`Victory`、`Rock`、`Gun`、`ThumbsUp`）。
- **VRChat 原生面捕**：支援 VRCSDK 3.10.6+ 原生面捕與眼追（`UserEyeTracking` / `UserFaceTracking`），透過 `Forward to Animator` 實現同一形態鍵在手勢與追蹤間的動態切換與衝突檢查。
- **NDMF FX 隔離**：在 Modular Avatar 合併後僅移除受管形態鍵的 FX 曲線，保留其餘動畫、骨骼、材質與開關曲線。

<a id="install-via-git"></a>

## 透過 Git 安裝

在 Unity 中開啟 **Window → Package Manager**，選擇 **+ → Add package from git URL**，貼上下方網址並按下 **Add**。

```text
https://github.com/VRCLearn/FaceHub.git?path=/Packages/com.vrclearn.facehub
```

## 開發與測試

開發專案使用 Unity `2022.3.22f1`、VRCSDK Avatars `3.10.6`、NDMF `1.15.4` 與 Modular Avatar `1.20.2`。透過 VCC 或 VPM 還原 `Packages/vpm-manifest.json` 相依套件。

```powershell
New-Item -ItemType Directory -Path TestResults -Force
unity test . --editor-version 2022.3.22f1 --mode EditMode --filter FaceHub.Tests --output "$PWD\TestResults\edit.xml" --timeout 600 -- -logFile "$PWD\TestResults\edit.log"
```

## License

[MIT](../LICENSE-MIT) OR [Apache-2.0](../LICENSE-APACHE)
