# 弥音 · 回声蝠

**MIO　/　ECHO BAT**　　角色 02 · 天然洞穴测绘员

> 「嘘。上面还有一层。」

![弥音起跳、正面与背面](01_Mio_EchoBat_Concept_v2.png)

第二版为当前造型参考。弥音采用浅肤色的欧美成年女性面容，眉弓柔和，鼻梁挺直，蓝绿色眼睛下保留青色光点。手臂、指尖与脚踝的肤色和脸部一致。[查看初版](01_Mio_EchoBat_Concept.png)

凯恩送来的最后一张地图上，矿井到第七层就断了。弥音用指节敲了敲井壁，听见了第八次回声。她把耳机里的杂音调大，往图纸上补了一小段虚线，纵身跳了下去。

弥音平时话少，喜欢用手指在耳罩上敲出一长两短的节奏。她每次画完一张地图，都会留一条只有自己走过的近路。凯恩每次都能找到。

## 模型近景

[正面](06_Mio_Face.png) · [侧前方](06_Mio_ThreeQuarter.png) · [正面对比](07_Mio_Before_After.png) · [转头对比](07_Mio_Before_After_Side.png)

[设定图与两版模型正面对照](08_Mio_Reference_Comparison.png)

三栏图从左到右为第二版设定图、上一版模型和当前模型。两版模型都沿用瓜子脸的轮廓。新版把设定图中的眉眼、腮红和唇色映射到眼窝、鼻梁和嘴唇的曲面。角色转头时，皮肤明暗随角度变化。两张双栏对比图均为左旧右新，使用相同的 Unity 相机。

## 游戏内选角

[中文选角](03_Mio_Selection.png) · [正面近景](03_Mio_Selection_Front.png) · [全身](03_Mio_Selection_Full.png) · [英文选角](03_Mio_Selection_en.png) · [首页](04_Mio_Home.png) · [局内](05_Mio_Run.png)

在首页点「角色选择」，再点凯恩或弥音的头像。镜头从全身推近到半身，点角色或右上角的放大镜切换远近。亮框和「已选择」标记显示当前角色。点选时保存，可以直接开始攀登或返回首页。两人共用攀登、练习和挑战规则。

## 造型对照

| | 凯恩 · 火燕 | 弥音 · 回声蝠 |
|---|---|---|
| 一眼认出的轮廓 | 向上挑的头发、长燕尾围巾 | 向两边张开的接收耳、短发、圆耳罩 |
| 主色块 | 橙衣、红围巾、深色裤 | 珍珠白外套、紫色护具、薄荷青亮边 |
| 背部标志 | 金色罗盘 | 同心声环 |
| 选中动作 | 转身后抬头 | 转身后抬手轻按耳罩、侧头听一拍 |
| 备选短句 | 遗迹信使 | 听见下一处落点。 |

选角卡用头像和双耳做识别，角色名和称号交给语言包。头像裁切时要保留两个耳尖，左右各留约一成空间。首页展示完整跳姿，起跳时鞋底离开面板边缘。

在两张设定稿的等高缩略对比中，站姿约 55 像素高。凯恩的橙色上衣和红围巾、弥音的白色袖子和双尖耳机仍能分清。面颊光点和耳罩刻线已看不清。建模时优先保住耳尖间的负空间和白色袖子的面积。两人共用青色鞋底，方便玩家判断弹索接触点。

## 无字徽章

[SVG 源文件](02_Mio_EchoBat.svg) · [透明 PNG](02_Mio_EchoBat.png)

徽章把耳机外轮廓、展开的蝠翼和两道回声合在一起，中心的黄色菱形取自鞋扣和拉链。建议选角头像旁使用展开版，局内背饰只保留圆形声环。

| 语言包字段 | 简体中文 | 英文 |
|---|---|---|
| `mio` | 弥音 | Mio |
| `echoBat` | 回声蝠 | Echo Bat |
| `characters` | 角色选择 | Characters |
| `selected` | 已选择 | Selected |

## 游戏资源

- [弥音预制体](../BlazeRushUnity/Assets/_Game/Resources/MioEchoBat.prefab) 使用 [EchoBat 蒙皮网格](../BlazeRushUnity/Assets/_Game/Resources/EchoBat.asset)，共 30 根骨骼，25,427 个顶点。弥音使用[独立材质](../BlazeRushUnity/Assets/_Game/Resources/EchoBat.mat)和[面部贴图](../BlazeRushUnity/Assets/_Game/Resources/EchoBatFace.asset)，与凯恩共用[动作与金币拾取采样](../BlazeRushUnity/Assets/_Game/Gameplay/FireSwallowMotion.cs)。
- [菜单镜头](../BlazeRushUnity/Assets/_Game/Gameplay/ClimbPortrait.cs) 通过 RunnerPreview 层单独渲染角色，在设备支持的范围内使用最高 4 倍多重采样。离开菜单会恢复模型的原有层并销毁预览相机和渲染纹理。游戏截图来自本地 Unity 运行版，画质设为 iPhone 默认的 Medium。
- 耳机跟随 `Head`，背部声环绑在 `Core`。收拢的小翼固定在 `Chest`，展开的翼面由 `WingL` 和 `WingR` 驱动。两条短带使用 `Scarf0_0…5` 和 `Scarf1_0…5`。耳机、飘带和翼尖不参与拾取判定。
- [角色视图](../BlazeRushUnity/Assets/_Game/Gameplay/KaneRunnerView.cs) 负责切换预制体，选角卡和入口在 [ClimbPanels.cs](../BlazeRushUnity/Assets/_Game/Gameplay/ClimbPanels.cs)。存档字段为 `HeightRecords.runner`。保留 `RunnerId` 的编号，凯恩为 0，弥音为 1。旧存档和未知编号默认使用凯恩。
- 角色名和称号在 [简体中文](../BlazeRushUnity/Assets/_Game/Resources/Locales/zh-Hans.json) 与 [英文](../BlazeRushUnity/Assets/_Game/Resources/Locales/en.json) 中维护，头像、图标和面板不含文字。

## 重新烘焙

用安装了 NumPy 的 Python 3 运行 `python3 CharacterDesign_02_Mio/EchoBat/sculpt.py /path/to/UnityProject`，在临时 Unity 工程根目录生成 `echo.bin`。工程需包含现有游戏资源。将 [第二版设定图](01_Mio_EchoBat_Concept_v2.png) 复制到临时工程根目录并命名为 `MioConcept.png`，保持原始的 1536 × 1024 尺寸。将 [BakeEchoBat.cs](EchoBat/BakeEchoBat.cs) 放入该工程的 `Assets/_Game/Editor`，用 Unity 6 执行 `-executeMethod BakeEchoBat.Bake`。复制更新后的网格、材质、面部贴图和预制体时保留原有的 .meta 标识。游戏运行时只依赖烘焙后的资源。

[图像生成记录](Prompt.md)
