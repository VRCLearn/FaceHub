# FaceHub 시작하기

[FaceHub](README.ko-KR.md)

<a id="installation"></a>

## 설치

FaceHub는 Unity `2022.3`을 대상으로 하며 VRCSDK Avatars `>=3.10.6 <3.11.0`, NDMF `>=1.15.4`, Modular Avatar `>=1.20.2`에 의존합니다.

1. VCC 또는 ALCOM에서 `https://vrclearn.github.io/FaceHub/index.json`을 추가해 **FaceHub**를 설치하거나, 종속성을 설치한 뒤 `Packages/com.vrclearn.facehub`를 프로젝트에 배치하세요.
2. 서드파티 종속 패키지는 포함되어 있지 않습니다.

## 언어 설정

**FaceHub → Expression Manager**, **Expression Editor** 또는 **Face Sculptor**를 열고 툴바에서 **English (US)** 와 **简体中文** 을 전환할 수 있습니다. 상단 **FaceHub** 하위 메뉴 3개도 즉시 갱신되며, 선택 내용은 로컬 Unity 에디터 환경설정에 저장됩니다. 기존 파일명, 블렌드셰이프 이름, 프로필 이름은 변경되지 않습니다.

## 아바타 선택

**FaceHub → Expression Manager**를 엽니다. 씬에 아바타가 하나만 있으면 자동으로 선택됩니다. 여러 아바타가 있는 경우 Hierarchy에서 대상 아바타의 하위 오브젝트를 선택한 뒤 열거나 상단 드롭다운에서 전환하세요.

## 표정 파일 편집

1. **FaceHub → Expression Editor**를 열고 독립 `.anim` 파일을 끌어다 놓거나 선택 버튼 또는 **New**로 새로 만듭니다.
2. 새로 만들기, 복사 및 다른 이름으로 저장의 기본 경로는 항상 `Assets/FaceHub/<아바타 이름>`입니다(경로에 사용할 수 없는 문자는 자동 치환). 제스처 슬롯에서 만들면 `Left_<Gesture>`, `Right_<Gesture>` 또는 `<Left>_<Right>` 뒤에 로컬 타임스탬프(`yyyy-MM-ddTHH-mm-ss`)가 붙으며, 연결되지 않은 표정은 `NewExpression_<타임스탬프>.anim`이 됩니다.
3. 편집 내용은 `.anim` 파일에 직접 반영되며 해당 파일을 참조하는 모든 아바타에 영향을 줍니다. 복사본이 필요하면 먼저 다른 이름으로 저장하세요.
4. 오른쪽에서 부위별로 탐색하거나 이니셜 검색(예: `ebr`로 `eye_brink_1_R` 검색)할 수 있으며, 호버로 미리 보고 클릭하면 초기값 `100`으로 추가됩니다. **Panels** 메뉴에서 패널을 분리하거나 다시 붙일 수 있습니다.
5. 타임라인 탐색 및 키프레임 이동을 지원하며 값을 변경하면 키가 자동으로 기록됩니다. 중간 프레임에서 처음 커브를 추가할 때 `0` 프레임에는 현재 기본 얼굴 값이 기록됩니다.

## 제스처 할당

1. `.anim` 파일을 제스처 슬롯으로 드래그하거나 **Library**에서 선택해 할당합니다. 빈 슬롯의 **+** 버튼을 누르면 새 파일을 생성하면서 바로 바인딩됩니다.
2. 제스처 이름은 모든 언어에서 표준 영어를 사용합니다: `Any`, `Neutral`, `Fist`, `Open`, `Point`, `Victory`, `Rock`, `Gun`, `ThumbsUp`.
3. **Single Hand**는 좌우를 개별 설정하고, **Matrix**는 양손 조합을 보여주며(화살표는 상속 규칙), **Rules**는 위에서 아래로 첫 번째 일치 규칙이 적용됩니다.
4. **Settings**에서 빌드 시 관리 범위를 확인하고, 빌드 시 활성화를 끄면 설정을 유지한 채 빌드를 건너뜁니다.

## 얼굴 편집 및 비교

**FaceHub → Face Sculptor**를 엽니다. 첫 블렌드셰이프를 추가하면 현재 아바타 가중치를 초기값으로 프로필이 생성됩니다. 미리보기 아래 슬라이더로 원본 얼굴과 현재 프로필을 비교할 수 있습니다.

표정의 목표값 `0`은 항상 `0`이 되며 커브가 없는 블렌드셰이프는 현재 기본 얼굴 가중치를 유지합니다.

## VRChat 네이티브 페이셜 트래킹

- 먼저 VRC Avatar Descriptor에서 [Face Tracking](https://creators.vrchat.com/avatars/face-tracking/)을 설정하세요.
- 제스처와 SDK 트래킹을 모두 사용하는 블렌드셰이프는 NDMF 빌드 시 자동으로 **Forward to Animator**로 전환되며 `UserEyeTracking` / `UserFaceTracking`에 따라 동적으로 제어됩니다.
- `FaceHub/Paused`는 빌드 시 생성되는 FX Bool 파라미터이며, Expressions Menu나 동기화 파라미터는 자동 생성되지 않습니다.
- 고급 옵션을 통해 FX의 Tracking Control 눈/입 명령을 `NoChange`로 비울 수 있습니다.

## 관리 범위 및 한계

FaceHub는 NDMF Transforming 단계에서 Modular Avatar 병합 이후 FX를 처리하며, 관리 대상 블렌드셰이프와 일치하는 명시적 커브만 제거합니다. 무관한 커브, 오브젝트 토글, 애니메이션 길이 및 원본 에셋은 유지됩니다.

- 본, 머티리얼 및 토글 커브는 `.anim`에 보존되지만 현재 FaceHub 제스처 재생 대상에는 포함되지 않습니다.
- 다른 Playable Layer, 이후 플러그인의 쓰기 및 런타임 스크립트는 범위 밖입니다.
- 미리보기 슬라이더는 입력 강도를 시뮬레이션할 뿐 카메라에 연결하지 않으므로, 실제 트래킹과 원격 동기화는 VRChat에서 확인하세요.

## License

[MIT](../LICENSE-MIT) OR [Apache-2.0](../LICENSE-APACHE)
