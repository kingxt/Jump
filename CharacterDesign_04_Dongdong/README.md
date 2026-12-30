# 咚咚 · 踏云龙猫

**DONGDONG / CLOUD HOPPER**　角色 04 · 古塔探风员

> 「嘘，风要往上跑了！」

![咚咚起跳、正面与背面设定](01_Dongdong_CloudHopper_Concept.png)

弥音在一座封死的竖井里听到了两声铃响。她抬头一看，一只灰色龙猫正悬在半空，尾巴卷得像朵云。每当上升气流经过，咚咚就会用后脚在石板上轻敲两下，提醒队友起跳。

## 造型

咚咚的两只大圆耳会独立转向，额头的白色卷毛和尾尖互相呼应。向日葵黄短背心敞开，露出白肚皮。领巾中央系一只金铃，背后是测风用的黄铜气压计。鞋底的薄荷绿爪印与弹索同色。

[气压计徽章 SVG](02_Dongdong_CloudGauge.svg) · [透明底 PNG](02_Dongdong_CloudGauge.png)

## 游戏内效果

在「角色选择」最右侧点选咚咚，点击角色或放大镜可以切换全身与近景。角色选择会保存在本地。圆耳、卷毛和尾巴不参与金币判定，四名角色共用接弹和蹬墙的物理规则。

![左为原设定，中为 Unity 正面，右为 Unity 转头](03_Dongdong_FaceComparison.png)

[选角近景](04_Dongdong_Selection.png) · [英文选角](04_Dongdong_English.png) · [全身](04_Dongdong_Full.png) · [主页](05_Dongdong_Home.png) · [开局](06_Dongdong_Game.png) · [动作预览](07_Dongdong_Motion.mp4)

界面图来自 Mac 上运行的 Unity 独立预览，分辨率为 540 × 1170。动作视频使用游戏内骨骼驱动，时长 8.8 秒。

下图是同一主页姿势的卷尾对比。左侧为上方截图和视频中的初版，右侧为当前游戏模型。

![咚咚卷尾优化前后对比](08_TailComparison.png)

| 时机 | 动作与反馈 |
| --- | --- |
| 选角 | 转身，侧头挥爪，后脚轻点，两耳错开摆动。 |
| 下落 | 尾巴向上卷，双脚向下探。 |
| 接弹 | 双腿弯曲，双耳随蓄力张开。完美接弹时亮起鞋底爪印，足跟冒出小云。 |
| 蹬墙 | 耳朵后折，卷尾转向，双腿按较短的腿长交替迈步。 |
| 冲刺 | 气压计两侧展开云翼，尾巴随速度摆动。 |

## 模型与贴图

模型使用 25 根骨骼、一个蒙皮网格和项目共用的角色着色器。领巾结按设定图中的起跳和背面视角统一系在咚咚自身右侧。面部和卷毛使用原图正面的局部贴图，耳朵、背心、气压计和鞋底爪印由几何造型与顶点色表现。

卷尾由 `sculpt.py` 中的 `cloud_tail()` 生成。内外轮廓分别用三次 B 样条控制，沿卷曲方向采样 46 圈，每圈 40 个顶点。调整弧度时同时检查内侧间距和尾尖收束，避免摆动时内圈折叠。骨骼仍为 `Tail` 和 `TailTip`。

资源位于 `BlazeRushUnity/Assets/_Game/Resources` 下的 `DongdongCloudHopper.prefab`、`CloudHopper.asset`、`CloudHopper.mat`、`CloudHopperFace.asset` 和 `Panels/Portrait-Dongdong.png`。名称和称号来自 `Locales` 中的中英文配置。

### 重新生成

1. 复制 Unity 项目到临时目录。将设定图复制到该副本根目录，命名为 `DongdongConcept.png`。
2. 使用已安装 NumPy 的 Python 3 执行 `python3 CloudHopper/sculpt.py <Unity副本路径>`。
3. 将 `CloudHopper` 下两个 C# 脚本放入副本的 `Assets/_Game/Editor`，在 Unity 6 中执行 `-executeMethod DongdongStudio.Render`。使用支持渲染的图形设备。
4. 烘焙资源写入副本的 `Resources`。头像、对比图和动作帧写入副本同级的 `dong` 文件夹。更新已有游戏资源时保留对应的 .meta 文件。

[概念设计提示词与参考图](Prompt.md)
