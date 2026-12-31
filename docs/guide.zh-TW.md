# FaceHub 使用指南

[FaceHub](README.zh-TW.md)

<a id="installation"></a>

## 安裝

FaceHub 面向 Unity `2022.3`，相依於 VRCSDK Avatars `>=3.10.6 <3.11.0`、NDMF `>=1.15.4` 與 Modular Avatar `>=1.20.2`。

1. 在 VCC 或 ALCOM 中加入 `https://vrclearn.github.io/FaceHub/index.json` 並安裝 **FaceHub**，或先透過 VPM 安裝相依套件後將 `Packages/com.vrclearn.facehub` 放入 Avatar 專案。
2. 本套件不內含第三方相依套件。

## 語言設定

開啟 **FaceHub → Expression Manager**、**Expression Editor** 或 **Face Sculptor**，於工具列切換 **English (US)** 或 **简体中文**。頂部 **FaceHub** 選單項目會即時更新，設定儲存於本機 Unity 編輯器偏好中，不會重新命名現有檔案、形態鍵或捏臉方案。

## 選取 Avatar

開啟 **FaceHub → Expression Manager**。場景僅有一個 Avatar 時會自動選取；多個 Avatar 時請先在階層選取目標模型的子物件，或於工具列切換。開啟視窗不會修改場景。

## 編輯表情檔案

1. 開啟 **FaceHub → Expression Editor**，拖入獨立 `.anim` 檔案、點擊選取按鈕，或點擊 **New**。
2. 新增、複製與另存新檔預設皆會儲存至 `Assets/FaceHub/<模型名>`（自動清理非法路徑字元）。自手勢格建立時，檔名採用 `Left_<Gesture>`、`Right_<Gesture>` 或 `<Left>_<Right>` 加上本機時間戳記（`yyyy-MM-ddTHH-mm-ss`）；未綁定手勢時預設為 `NewExpression_<時間戳記>.anim`。
3. 編輯會直接修改目前 `.anim` 檔案，影響所有引用該檔案的模型。需要副本請先另存新檔，完成後再儲存。
4. 右側支援依部位瀏覽或縮寫搜尋（例如輸入 `ebr` 尋找 `eye_brink_1_R`），懸停預覽、點擊以初值 `100` 加入。可使用 **Panels** 選單分離或收回面板。
5. 拖曳時間軸、逐格或跳至關鍵影格，調整數值會自動新增關鍵影格；在中途首度加入曲線時，第 0 格會記錄目前基礎臉數值。

## 分配手勢

1. 將 `.anim` 拖至手勢格，或自 **Library** 選取並分配；空白格點擊 **+** 可直接建立並綁定。
2. 手勢名稱在所有語言下統一使用標準英文：`Any`、`Neutral`、`Fist`、`Open`、`Point`、`Victory`、`Rock`、`Gun`、`ThumbsUp`。
3. **Single Hand** 分別設定左右手；**Matrix** 顯示雙手組合（箭頭代表沿用規則）；**Rules** 由上而下比對，第一條符合者生效。
4. 可在 **Settings** 檢視建置接管範圍，取消勾選啟用即可保留設定並略過建置。

## 捏臉與對比

開啟 **FaceHub → Face Sculptor**。加入第一個形態鍵時會自動建立方案並沿用模型目前權重。可於下方建立/切換方案，上方重新命名/另存新檔，並使用預覽下方滑桿對比原臉與目前方案。

表情目標值 `0` 永遠得到 `0`，沒有曲線的鍵則沿用目前捏臉值。

## VRChat 原生面捕

- 請先於 VRC Avatar Descriptor 設定 [Face Tracking](https://creators.vrchat.com/avatars/face-tracking/)。
- 同時受手勢與 SDK 面捕控制的鍵會在 NDMF 建置副本上自動轉換為 **Forward to Animator**，依 `UserEyeTracking` / `UserFaceTracking` 動態切換；未對應的鍵可選擇始終響應或於追蹤期間暫停。
- `FaceHub/Paused` 為建置時建立的 FX Bool 參數，不會自動建立遊戲內選單或同步參數。
- 進階開關可將 FX 中 Tracking Control 的眼/口指令清空為 `NoChange`。

## 獨占邊界

FaceHub 在 NDMF Transforming 階段的 Modular Avatar 合併完成後處理 FX，僅移除受管形態鍵對應的顯式浮點曲線，保留無關曲線、物件開關、動畫時長與原始資產。

- 骨骼、材質與開關曲線保留於 `.anim` 檔案中，目前暫不參與 FaceHub 手勢播放。
- 其他 Playable Layer、後續外掛新增的寫入與執行期腳本不在處理範圍內。
- 預覽滑桿僅模擬輸入強度，不會連接攝影機；實際追蹤與遠端同步請於 VRChat 內確認。

## License

[MIT](../LICENSE-MIT) OR [Apache-2.0](../LICENSE-APACHE)
