<p align="center">
  <a href="https://github.com/VRCLearn/FaceHub"><img src="assets/icon.svg" width="84" alt="FaceHub"></a>
</p>

<p align="center">
  <a href="../README.md">English</a>&nbsp;·&nbsp;<strong>日本語</strong>&nbsp;·&nbsp;<a href="README.ko-KR.md">한국어</a>&nbsp;·&nbsp;<a href="README.zh-CN.md">简体中文</a>&nbsp;·&nbsp;<a href="README.zh-TW.md">繁體中文</a>
</p>

<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/banner-dark.png">
    <source media="(prefers-color-scheme: light)" srcset="assets/banner.png">
    <img src="assets/banner.png" width="100%" alt="FaceHub">
  </picture>
</h1>

<p align="center">
  NDMF ベースの VRChat アバター向け非破壊フェイシャル編集・表情作成・ジェスチャー管理・ネイティブフェイストラッキング連携ツール。
</p>

<p align="center">
  <a href="https://vrclearn.github.io/FaceHub/"><img src="assets/buttons/ja-JP/vpm.svg" alt="VPM でインストール"></a>
  <a href="https://github.com/VRCLearn/FaceHub/releases"><img src="assets/buttons/ja-JP/download.svg" alt=".unitypackage をダウンロード"></a>
  <a href="#install-via-git"><img src="assets/buttons/ja-JP/upm.svg" alt="Git でインストール"></a>
</p>

<p align="center">
  <a href="https://github.com/VRCLearn/FaceHub/releases"><img src="https://img.shields.io/github/v/release/VRCLearn/FaceHub?include_prereleases&amp;label=version&amp;color=1c6b50" alt="FaceHub version"></a> &nbsp; · &nbsp; Unity 2022.3+ &nbsp; · &nbsp; FaceHub → Expression Manager
</p>

<p align="center">
  <a href="guide.ja-JP.md">はじめに</a> &nbsp; · &nbsp; <a href="https://vrclearn.github.io/FaceHub/index.json">VPM</a> &nbsp; · &nbsp; <a href="https://github.com/VRCLearn/FaceHub/releases">リリース</a> &nbsp; · &nbsp; <a href="../CHANGELOG.md">変更履歴</a>
</p>

## 主な機能

- **ベースフェイス編集（Face Sculptor）**：複数の非破壊プロファイルを管理し、元の顔との比較スライダーや表情プレビューに対応します。
- **表情エディタ（Expression Editor）**：`.anim` ファイルを直接編集でき、タイムライン、キーフレーム、ループ設定、ホバープレビュー、切り離し可能なパネルを備えています。
- **3 つのジェスチャービュー**：**Single Hand**、**Matrix**、**Rules** の各ビューを同期して編集でき、言語に依存しない標準英語ジェスチャー名（`Any`、`Neutral`、`Fist`、`Open`、`Point`、`Victory`、`Rock`、`Gun`、`ThumbsUp`）を使用します。
- **VRChat ネイティブフェイストラッキング**：VRCSDK 3.10.6+ のネイティブ顔・アイトラッキング（`UserEyeTracking` / `UserFaceTracking`）に対応し、`Forward to Animator` による動的切り替えと競合検証を行います。
- **NDMF FX 分離**：Modular Avatar の結合後に管理対象のブレンドシェイプカーブのみを FX から除去し、関係のないアニメーション・ボーン・マテリアル・切り替えカーブを保持します。

<a id="install-via-git"></a>

## Git でインストール

Unity で **Window → Package Manager** を開き、**+ → Add package from git URL** を選んで次の URL を貼り付け、**Add** を押します。

```text
https://github.com/VRCLearn/FaceHub.git?path=/Packages/com.vrclearn.facehub
```

## 開発とテスト

開発プロジェクトは Unity `2022.3.22f1`、VRCSDK Avatars `3.10.6`、NDMF `1.15.4`、Modular Avatar `1.20.2` を基準としています。VCC または VPM で `Packages/vpm-manifest.json` の依存関係を復元してください。

```powershell
New-Item -ItemType Directory -Path TestResults -Force
unity test . --editor-version 2022.3.22f1 --mode EditMode --filter FaceHub.Tests --output "$PWD\TestResults\edit.xml" --timeout 600 -- -logFile "$PWD\TestResults\edit.log"
```

## License

[MIT](../LICENSE-MIT) OR [Apache-2.0](../LICENSE-APACHE)
