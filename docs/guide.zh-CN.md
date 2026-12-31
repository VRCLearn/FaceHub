# FaceHub 使用指南

[FaceHub](README.zh-CN.md)

<a id="installation"></a>

## 安装

FaceHub 面向 Unity `2022.3`，依赖 VRCSDK Avatars `>=3.10.6 <3.11.0`、NDMF `>=1.15.4` 与 Modular Avatar `>=1.20.2`。

1. 在 VCC 或 ALCOM 中添加 `https://vrclearn.github.io/FaceHub/index.json` 并安装 **FaceHub**，或先通过 VPM 安装依赖后将 `Packages/com.vrclearn.facehub` 放入 Avatar 工程。
2. 本包不附带第三方依赖。

## 语言设置

打开 **FaceHub → 表情管理**、**表情制作台** 或 **捏脸制作台**，在工具栏切换 **English (US)** 或 **简体中文**。顶部 **FaceHub** 下的三个入口会即时切换。偏好保存在本机 Unity 编辑器中，不会重命名已有文件、形态键或捏脸方案。

## 打开自己的 Avatar

从顶部菜单打开 **FaceHub → 表情管理**。场景中只有一个 Avatar 时会自动选中；多个 Avatar 时可先在层级选中目标模型的子对象，或在窗口顶部切换。打开窗口不会修改场景。

## 编辑表情文件

1. 打开 **FaceHub → 表情制作台**，拖入独立 `.anim` 文件、点击选择按钮，或点击 **新建**。
2. 新建、复制与另存为始终默认保存到 `Assets/FaceHub/<模型名>`（会自动清理非法路径字符）。从手势格新建时，预填文件名采用 `Left_<Gesture>`、`Right_<Gesture>` 或 `<Left>_<Right>` 加本地时间戳（`yyyy-MM-ddTHH-mm-ss`）；无绑定手势时默认为 `NewExpression_<时间戳>.anim`。
3. 编辑会直接修改当前 `.anim` 文件，影响所有引用该文件的模型。需要副本请先 **另存为**，完成后点击 **保存**。
4. 右侧支持按部位浏览或首字母搜索（如输入 `ebr` 查找 `eye_brink_1_R`），悬停试看、点击以初值 `100` 添加。**面板** 菜单可分离和收回三个面板。
5. 拖动时间轴、逐帧或按关键帧跳转，调整形态键会自动写入关键帧；在中途首次添加曲线时，第 0 帧记录当前基础脸值。**循环** 会修改动画循环设置。

## 分配手势

1. 将 `.anim` 拖到手势格，或在 **表情库** 中选择并分配；空格点击 **+** 可直接新建并绑定。
2. 手势名称在所有语言下统一采用标准英文：`Any`、`Neutral`、`Fist`、`Open`、`Point`、`Victory`、`Rock`、`Gun`、`ThumbsUp`。
3. **单手**分别配置左右手；**矩阵**展示双手组合（箭头表示沿用规则）；**规则列表**自上而下匹配，第一条命中生效。
4. **设置** 中可查看构建接管范围，取消 **构建时启用 FaceHub** 可保留配置并跳过构建。

## 捏脸与对比

打开 **FaceHub → 捏脸制作台**。添加首个形态键时会自动创建方案并沿用模型当前权重。下方新建/切换方案，上方重命名/另存为，右上角可试表情，预览下方滑块用于对比原脸与当前方案。

表情目标值 `0` 始终得到 `0`，无曲线的键沿用当前捏脸值。

## VRChat 原生面捕

- 先在 VRC Avatar Descriptor 中配置 [Face Tracking](https://creators.vrchat.com/avatars/face-tracking/)。
- 同时使用手势与 SDK 面捕的键会在 NDMF 构建副本上自动切换为 **Forward to Animator**，按 `UserEyeTracking` / `UserFaceTracking` 动态切换与恢复；未映射键可选择始终响应或追踪期间暂停。
- `FaceHub/Paused` 为构建时创建的 FX Bool 参数，开启后暂停手势并保留追踪，不会自动创建游戏菜单或同步参数。
- 高级开关可将 FX 中 Tracking Control 的眼/口指令清空为 `NoChange`。

## 独占的边界

FaceHub 在 NDMF Transforming 阶段的 Modular Avatar 合并之后处理 FX，仅移除受管形态键对应的显式浮点曲线，保留无关曲线、对象开关、动画时长和原始资产。

- 骨骼、材质和开关曲线保留在 `.anim` 文件中，当前暂不参与 FaceHub 手势播放。
- 其他 Playable Layer、后续插件新增写入与运行时脚本不在处理范围内。
- 预览滑块仅模拟输入强度，不会连接摄像头；实机追踪与远端同步请在 VRChat 内确认。

## License

[MIT](../LICENSE-MIT) OR [Apache-2.0](../LICENSE-APACHE)
