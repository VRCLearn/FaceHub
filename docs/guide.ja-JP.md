# FaceHub はじめに

[FaceHub](README.ja-JP.md)

<a id="installation"></a>

## インストール

FaceHub は Unity `2022.3` を対象とし、VRCSDK Avatars `>=3.10.6 <3.11.0`、NDMF `>=1.15.4`、Modular Avatar `>=1.20.2` に依存します。

1. VCC または ALCOM で `https://vrclearn.github.io/FaceHub/index.json` を追加して **FaceHub** をインストールするか、依存パッケージを導入した上で `Packages/com.vrclearn.facehub` をプロジェクトに配置します。
2. サードパーティ依存パッケージは同梱していません。

## 言語設定

**FaceHub → Expression Manager**、**Expression Editor**、または **Face Sculptor** を開き、ツールバーから **English (US)** と **简体中文** を切り替えられます。上部 **FaceHub** メニュー配下の 3 項目も即時更新されます。設定はローカルの Unity Editor 環境設定に保存され、ファイル名やブレンドシェイプ名、プロファイル名は変更されません。

## アバターの選択

**FaceHub → Expression Manager** を開きます。シーン内にアバターが 1 体だけある場合は自動的に選択されます。複数ある場合は Hierarchy で対象アバターの子オブジェクトを選択してから開くか、上部ドロップダウンで切り替えます。

## 表情ファイルの編集

1. **FaceHub → Expression Editor** を開き、独立した `.anim` ファイルをドラッグ＆ドロップするか、ピッカーまたは **New** で作成します。
2. 新規作成・複製・別名保存の既定保存先は常に `Assets/FaceHub/<アバター名>` です（使用不可文字は自動置換）。ジェスチャー枠から作成した場合は `Left_<Gesture>`、`Right_<Gesture>`、または `<Left>_<Right>` にローカルタイムスタンプ（`yyyy-MM-ddTHH-mm-ss`）を付与します。未割り当て時は `NewExpression_<タイムスタンプ>.anim` になります。
3. 編集内容は `.anim` ファイルへ直接書き込まれ、参照中の全アバターへ反映されます。複製が必要な場合は先に別名保存してください。
4. 右側で部位別に閲覧・検索でき（例：`ebr` で `eye_brink_1_R` を検索）、ホバーでプレビュー、クリックで初期値 `100` として追加できます。**Panels** メニューから各パネルを切り離し・復元できます。
5. タイムラインの操作・キーフレーム移動に対応し、数値を変更するとキーが自動追加されます。途中で初めてカーブを追加した場合、フレーム `0` に現在のベースフェイスの値が記録されます。

## ジェスチャー割り当て

1. `.anim` をジェスチャー枠へドラッグするか、**Library** から割り当てます。空き枠の **+** で直接新規作成・割り当てが可能です。
2. ジェスチャー名は言語を問わず標準英語を使用します：`Any`、`Neutral`、`Fist`、`Open`、`Point`、`Victory`、`Rock`、`Gun`、`ThumbsUp`。
3. **Single Hand** は左右個別、**Matrix** は両手の組み合わせ（矢印は継承ルール）、**Rules** は上から順に最初に一致したルールが適用されます。
4. **Settings** でビルド時の管理範囲を確認でき、有効化をオフにすると設定を保持したままビルド処理をスキップできます。

## ベースフェイス編集と比較

**FaceHub → Face Sculptor** を開きます。最初のブレンドシェイプを追加すると、現在のアバターのウェイトを初期値としたプロファイルが作成されます。下部のスライダーで元の顔と現在のプロファイルを比較できます。

表情のターゲット値 `0` は常に `0` になり、カーブを持たないシェイプは現在のベースフェイスのウェイトを維持します。

## VRChat ネイティブフェイストラッキング

- 先に VRC Avatar Descriptor で [Face Tracking](https://creators.vrchat.com/avatars/face-tracking/) を設定してください。
- ジェスチャーと SDK トラッキングの両方が設定されたシェイプは、NDMF ビルド時に自動で **Forward to Animator** へ切り替わり、`UserEyeTracking` / `UserFaceTracking` で動的に制御されます。
- `FaceHub/Paused` はビルド時に生成される FX Bool パラメーターです。Expressions Menu や同期パラメーターは自動作成されません。
- 詳細設定で FX の Tracking Control の目・口コマンドを `NoChange` にクリアできます。

## 管理範囲と境界

FaceHub は NDMF Transforming フェーズで Modular Avatar の結合後に FX を処理し、管理対象ブレンドシェイプに一致する明示的なカーブのみを除去します。無関係なカーブ、オブジェクトのオン・オフ、アニメーションの長さ、元アセットは保持されます。

- ボーン、マテリアル、オブジェクト切り替えカーブは `.anim` 内に保持されますが、現在は FaceHub のジェスチャー再生対象外です。
- 他の Playable Layer、後続プラグインによる書き込み、ランタイムスクリプトは対象外です。
- プレビュースライダーは入力強度のシミュレーションです。実機トラッキングとリモート同期は VRChat 上で確認してください。

## License

[MIT](../LICENSE-MIT) OR [Apache-2.0](../LICENSE-APACHE)
