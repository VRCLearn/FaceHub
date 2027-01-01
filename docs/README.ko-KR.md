<p align="center">
  <a href="https://github.com/VRCLearn/FaceHub"><img src="assets/icon.svg" width="84" alt="FaceHub"></a>
</p>

<p align="center">
  <a href="../README.md">English</a>&nbsp;·&nbsp;<a href="README.ja-JP.md">日本語</a>&nbsp;·&nbsp;<strong>한국어</strong>&nbsp;·&nbsp;<a href="README.zh-CN.md">简体中文</a>&nbsp;·&nbsp;<a href="README.zh-TW.md">繁體中文</a>
</p>

<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/banner-dark.png">
    <source media="(prefers-color-scheme: light)" srcset="assets/banner.png">
    <img src="assets/banner.png" width="100%" alt="FaceHub">
  </picture>
</h1>

<p align="center">
  NDMF 기반 VRChat 아바타용 비파괴 얼굴 커스터마이징, 표정 제작, 제스처 관리 및 네이티브 페이셜 트래킹 연동 도구.
</p>

<p align="center">
  <a href="https://vrclearn.github.io/FaceHub/"><img src="assets/buttons/ko-KR/vpm.svg" alt="VPM으로 설치"></a>
  <a href="https://github.com/VRCLearn/FaceHub/releases"><img src="assets/buttons/ko-KR/download.svg" alt=".unitypackage 다운로드"></a>
  <a href="#install-via-git"><img src="assets/buttons/ko-KR/upm.svg" alt="Git으로 설치"></a>
</p>

<p align="center">
  <a href="https://github.com/VRCLearn/FaceHub/releases"><img src="https://img.shields.io/github/v/release/VRCLearn/FaceHub?include_prereleases&amp;label=version&amp;color=1c6b50" alt="FaceHub version"></a> &nbsp; · &nbsp; Unity 2022.3+ &nbsp; · &nbsp; FaceHub → Expression Manager
</p>

<p align="center">
  <a href="guide.ko-KR.md">시작하기</a> &nbsp; · &nbsp; <a href="https://vrclearn.github.io/FaceHub/index.json">VPM</a> &nbsp; · &nbsp; <a href="https://github.com/VRCLearn/FaceHub/releases">릴리스</a> &nbsp; · &nbsp; <a href="../CHANGELOG.md">변경 로그</a>
</p>

## 주요 기능

- **얼굴 편집기(Face Sculptor)**: 여러 개의 비파괴 기본 얼굴 프로필을 관리하고 원본 얼굴 비교 슬라이더와 표정 미리보기를 지원합니다.
- **표정 편집기(Expression Editor)**: 독립 `.anim` 파일을 직접 편집하며 타임라인, 키프레임, 루프 설정, 호버 미리보기 및 분리 가능한 패널을 제공합니다.
- **세 가지 제스처 뷰**: **Single Hand**, **Matrix**, **Rules** 뷰를 동기화해 편집하며 언어와 무관한 표준 영어 제스처 이름(`Any`, `Neutral`, `Fist`, `Open`, `Point`, `Victory`, `Rock`, `Gun`, `ThumbsUp`)을 사용합니다.
- **VRChat 네이티브 페이셜 트래킹**: VRCSDK 3.10.6+ 네이티브 얼굴·아이 트래킹(`UserEyeTracking` / `UserFaceTracking`)과 연동하여 `Forward to Animator` 기반 동적 전환과 충돌 검사를 수행합니다.
- **NDMF FX 격리**: Modular Avatar 병합 이후 관리 대상 블렌드셰이프 커브만 FX에서 제거하고 나머지 애니메이션, 본, 머티리얼 및 토글 커브를 유지합니다.

<a id="install-via-git"></a>

## Git으로 설치

Unity에서 **Window → Package Manager**를 열고 **+ → Add package from git URL**을 선택한 뒤 아래 URL을 붙여넣고 **Add**를 누릅니다.

```text
https://github.com/VRCLearn/FaceHub.git?path=/Packages/com.vrclearn.facehub
```

## 개발 및 테스트

개발 프로젝트는 Unity `2022.3.22f1`, VRCSDK Avatars `3.10.6`, NDMF `1.15.4`, Modular Avatar `1.20.2`를 기준으로 합니다. VCC 또는 VPM으로 `Packages/vpm-manifest.json`의 종속성을 복원하세요.

```powershell
New-Item -ItemType Directory -Path TestResults -Force
unity test . --editor-version 2022.3.22f1 --mode EditMode --filter FaceHub.Tests --output "$PWD\TestResults\edit.xml" --timeout 600 -- -logFile "$PWD\TestResults\edit.log"
```

## License

[MIT](../LICENSE-MIT) OR [Apache-2.0](../LICENSE-APACHE)
