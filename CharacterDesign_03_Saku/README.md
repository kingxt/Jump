# 朔 · 月鸦

**SAKU / MOON CROW**　角色 03 · 古塔探路忍者

> 「听见落地声了？那是我故意的。」

![朔的起跳、正面和背面设定](01_Saku_MoonCrow_Concept.png)

朔负责在古塔里探路。每次穿过一条安全的竖井，他都会在出口留下一枚折纸乌鸦。凯恩总想抢先一步，弥音却发现，纸鸦翅膀上的折痕指着下一处落脚点。

## 造型与取图

以横版主设定的正面和背面为建模依据。银白发束、墨蓝面罩和黄绿色腰带是远景里最醒目的三处。近景保留眉峰的高低差、眼睛里的亮点和面罩上的小月牙。背部鸦翼收起时贴着肩胛，避免遮住双臂。

[概念头像 PNG](03_Saku_Portrait.png) · [头像矢量稿](03_Saku_Portrait.svg) · [动作海报](04_Saku_Action_Poster.png)

头像是适合小尺寸的图形化版本。竖版海报对发束和鸦翼做了夸张处理，腰扣与鞋面细节也有差异，仅作动态表现参考。

## 角色徽章

[矢量原稿](02_Saku_MoonCrow.svg) · [透明底 PNG](02_Saku_MoonCrow.png)

金色月牙托住翡翠晶石，左右各有三枚折叠鸦羽。徽章和角色名分开存放，切换语言时可复用同一份图形。

## 游戏内效果

[持刀挥斩](10_Saku_Blade.png) · [撞裂与击碎岩板的四分之一速演示](10_Saku_Blade.mp4)

朔右手持短刃，左手保留结印。碰到横向岩板、落石、石锤或爆裂晶体时，他会自动向上挥刀，刀尖划出翡翠色弧光。穿过岩板缺口或只收到预警时不会出刀。短刃没有独立碰撞体，岩板仍按原有条件开裂或破碎。

以下为加装短刃前的造型记录。

[原稿与模型对照](05_Saku_Comparison.png) · [选角结印](06_Saku_Selection.png) · [全身](06_Saku_Full.png) · [英文选角](06_Saku_Selection_en.png) · [首页](07_Saku_Home.png) · [局内](08_Saku_Run.png) · [展翼](09_Saku_Wings.png) · [动作视频](09_Saku_Motion.mp4)

三栏对照图从左到右为横版设定、Unity 正面、Unity 侧前方。截图由本机 Unity 独立播放器按 iPhone 默认画质档位渲染。选角卡使用 [3D 模型渲染的头像](../BlazeRushUnity/Assets/_Game/Resources/Panels/Portrait-Saku.png)，文字由中英文语言包提供。

在「角色选择」点击第三张卡片。高亮描边和勾号表示已选择，选择结果保存在本地。朔的编号为 2，凯恩和弥音仍为 0 和 1。点击角色或放大镜可切换近景和全身。

- 朔转身站定后，抬起两指在面罩旁结印。切换到首页或开始攀登后，手指恢复握拳。
- 两条腰带分别由六个关节控制，跟随髋部运动。跑墙、旋踢、展翼和碰撞检测沿用现有动作与规则。
- 完美接弹时背部翡翠晶石亮起，冲刺时向两侧展开鸦翼。初稿中的独立鸦羽粒子和眉毛动画未加入本版。

## 模型维护

[预制体](../BlazeRushUnity/Assets/_Game/Resources/SakuMoonCrow.prefab)共 23,801 个顶点、46,872 个三角面、31 根骨骼。短刃绑定到 `HandR`，调整刃长时需同步修改 `FireSwallowMotion.SlashBlade` 中的刀尖位置。`SealFingers` 控制左手食指与中指。眉眼与面罩取自横版设定正脸，沿鼻梁与颧骨曲面映射到 128 × 128 贴图。UV0 第三维控制脸侧的混合权重。发束由两条独立曲线控制轮廓，配合深度、截面半径和顶点色塑造高马尾和刘海。

1. 在 Unity 6 工程副本中，将 `MoonCrow` 内两个 C# 文件复制到 `Assets/_Game/Editor`，把横版设定图复制为副本根目录的 `SakuConcept.png`，保留原始尺寸 1536 × 1024。
2. 在本目录用安装了 NumPy 的 Python 3 执行 `python3 MoonCrow/sculpt.py <Unity副本根目录>`。在副本执行 Unity 的 `-executeMethod SakuStudio.Render`，保留图形设备。仅更新模型时可执行 `BakeMoonCrow.Bake`。
3. 从副本上级的 `saku` 目录检查对照图、头像和动作帧。将通过检查的模型、材质、面部贴图、预制体及头像同步回主工程，保留各自的 .meta 和 GUID。

[查看图像生成记录](Prompt.md)
