# 赤焰冲顶 · Unity 6

用 Unity 6000.0.0f1 打开本目录，打开 [主场景](Assets/_Game/Scenes/Phase1_Level01_Kane.unity)，将 Game 视图设为竖屏，按 Play。首次点「开始攀登」可练习三次接弹，随时能跳过。进入正式局后从 0 米起算，掉落不会扣掉已经达到的最高米数。

## 闪电金币与氮气

| 吃金币蓄能 | 满槽提示 | 氮气冲刺 |
|---|---|---|
| ![拾取](Docs/Nitro-Pickup.jpg) | ![满槽](Docs/Nitro-Ready.jpg) | ![冲刺](Docs/Nitro-Rush.jpg) |

[从收集金币到双击冲刺的模拟器录像](Docs/Nitro-Run.mp4)

- 左上角火焰徽章下方有 20 格氮气刻度，右上角显示高度、金币和三次完美接弹的进度。底部留给角色、弹索与熔岩。
- 每串 5 枚，靠近时金币吸向角色，随后飞往左侧刻度。普通状态每枚增加 2% 氮气，每串点亮两格，累计 50 枚充满。普通状态击碎石板奖励 5 枚，也增加 10%。满槽后继续计数，不能存第二次冲刺。
- 满槽时火焰徽章发光。在空中双击游戏区或轻点徽章、刻度，松手时启动 2.5 秒氮气冲刺。从刻度上滑出仍可画索。压下弹索时满槽提示保持亮起，离开弹索后可以冲刺。
- 氮气冲刺时刻度变为青色，由上向下消退，百分比切换为剩余秒数。氮气和翼装冲刺都会扩大吸附范围，此时金币飞往右上角，仅增加数量。完美接弹负责翼装连击，不额外增加氮气。
- 金币计数仅限本局，高度仍是无尽模式的排名依据。录像由临时演示版自动画索和模拟两次轻点，正式版由玩家操作。

![同样长度的弹索，左侧为旧版，右侧为新版](Docs/Cord-Precision.jpg)

左侧为旧版，右侧为新版。图中两条弹索都长 120 个逻辑单位，金色区从 43.2 缩至 19.2。两端的接弹范围保持不变。

## 无尽攀登 · 龙焰深井

以下历史画面用于展示场景、石挡板和动作。金币和能量条以本页开头的演示为准。

| 翼装冲刺 | 氮气冲刺 | 坠入熔岩 |
|---|---|---|
| ![翼装尾焰](Docs/Furnace-Sprint.jpg) | ![高处冲刺](Docs/Furnace-Nitro.jpg) | ![落入熔岩](Docs/Furnace-Lava.jpg) |

[翼装冲刺到落入熔岩](Docs/Furnace-Run.mp4) · [氮气冲刺](Docs/Furnace-Nitro.mp4) · [漏接与落入熔岩慢放](Docs/Furnace-Splash.mp4)

三次完美接弹或主动开启氮气后，角色身后会出现一束随冲刺强度变化的[火焰和飞散余烬](Assets/_Game/Resources/BlazeHeat.shader)。冲刺速度和持续时间保持不变。

**顶碎石挡板**　可以从缺口穿过，也可以从下方顶开挡板。未冲刺时，第一次上顶会让岩石开裂、掉下小碎屑，角色被弹回，连击清零。重新画索接住角色，再顶同一块石头，岩块就会散开掉落。裂缝随移动挡板保留，左右两侧共享同一块挡板的受损状态。穿过缺口和下落都不会增加撞击次数。

翼装或氮气冲刺能一次撞穿。单次完美接弹仍需顶两次。只有击碎挡板才会奖励 5 枚金币，落石不会造成二次碰撞。[实速演示](Docs/Stone-Run.mp4) · [两次撞击慢放](Docs/Stone-Slow.mp4)

| 完好岩石 | 第一次顶裂 | 第二次掉落 |
|---|---|---|
| ![挡板](Docs/Stone-Intact.jpg) | ![撞裂](Docs/Stone-Crack.jpg) | ![落石](Docs/Stone-Fall.jpg) |

[石挡板与峭壁的接缝对比](Docs/Stone-Joint.jpg) 左侧是旧版，右侧是新版。深井的挡板根部按上下岩壁的轮廓伸入山体，首次撞击时挡板震动，接缝处的岩石仍贴着峭壁。两侧的岩石和阴影在挡板脱落时淡出，不占用通行缺口。

**熔岩追击**　背景深处的火山口用来表现纵深。真正的危险来自下方不断上升的熔岩面。出现「熔岩逼近！」时仍可用弹索自救。脚部触及液面后停止操作，锁定本局最高高度。角色从落点沉入熔岩，两侧溅起熔浆，约 0.83 秒后显示结算面板。

无尽模式全程沿用地心深井，原有的弯道、侧风、分岔和追击速度仍随高度变化。雷鹰峡谷和星轨天阙只在进入对应冒险章节时加载。

**如何蹬墙**　压低弹索右端向右跳，压低左端向左跳。斜向撞上峭壁，凯恩会自动蹬墙，向场内上方弹回。青色箭头之间的岩壁同样可以借力。轻擦岩壁只改变横向速度，避免侧风把角色连续弹起。蹬墙不增加完美连击，下一次下落仍要用弹索接住。

演示来自 iPhone 16 Pro Max 模拟器。另有[蹬墙慢放](Docs/Furnace-Slow.mp4)和[旧版高处试跑](Docs/Furnace-Loop.mp4)供核对地形。高处试跑分三段，分别快进至 763 米、1563 米和 3963 米，再以正常速度越过原切图高度和[首次坐标重置](Docs/Furnace-4000.jpg)。演示版用脚本放置弹索，碰撞、弹跳和镜头都由游戏计算。正式版由玩家画索。

[峭壁轮廓](Assets/_Game/Core/ClimbRoute.cs) 左右独立生成，每 800 米重复一轮岩脊。宽阔处有较大的岩台，窄道内的突起较小。[前景岩壁](Assets/_Game/Gameplay/ClimbArena.Furnace.cs) 沿碰撞边界生成，远处岩层与漂浮碎岩不参与碰撞。

[地核透视](Assets/_Game/Resources/FurnaceDepth.cginc) 让脚下的岩层随攀升向深处收拢。熔岩的亮流与暗壳由连续噪声驱动，暂停时冻结。镜头随高度重置坐标时，背景保留攀升进度。[角色和弹索](Assets/_Game/Gameplay/ElasticBandView.cs) 附近的背景会降低对比度，碎岩也会淡出。

[场景测试](Assets/_Game/Editor/VistaTests.cs) 检查两侧的蹬墙方向、起跳高度和循环接缝。[无尽攀登测试](Assets/_Game/Editor/ClimbTests.cs) 自动试跑至 18000 米，检查全程使用深井场景、计分连续和机关刷新。

当前主角为[火燕 · 凯恩](Assets/_Game/Resources/KaneFireSwallow.prefab)，可查看[实际练习画面局部](Docs/FireSwallow-Practice.png)、[动作视频](../CharacterDesign_01_Kane/05_Kane_Motion.mp4)与[模型及动作说明](../CharacterDesign_01_Kane/FireSwallow/README.md)。

## 操作与角色

- 在角色下方拖动鼠标或手指画线。短线弹得更高，压低右端向右弹，压低左端向左弹。每条线只接一次，连续三次落在金色中心才会自动展开翼装。落在两侧青色区域依然能弹起，连击归零。
- 金色区沿弹索量取，从中点向两边各延伸线长的 8%，每侧最短 5、最长 10 个逻辑单位。画线时计算一次，显示和碰撞共用这个宽度。短线仍有可瞄准的中心，拉长弹索主要增加普通接弹范围。
- [弹索演示，原速和四倍慢放](Docs/ElasticBand.mp4)。触点出现后横划至两端成形，松手即可。踩上去后不用再按，凯恩会屈膝压低弹索，随后自动弹起。靠近端点时压得浅，长索压得更深，短索回弹更快。弹出后残留的振动没有碰撞，不会阻挡下一次划线。
- 氮气满后连续轻点两次游戏区，或轻点左上角氮气槽。无尽冲刺期间暂停充能，结束后先手动接弹一次才可再用氮气。右上角可以暂停、关闭目标提示或放弃本局。
- 主场景的 Level01SessionController 已绑定 KaneFireSwallow。默认启动 ClimbSession，勾选 Preview Level Only 可预览旧版第一关。角色位移由物理驱动，骨骼由 [FireSwallowMotion](Assets/_Game/Gameplay/FireSwallowMotion.cs) 驱动。替换为外部 Humanoid 时，保持模型原点在角色中心，Animator 沿用 IsFalling、SpeedY、FlipGood、SpinPerfect、WallKick、IsJetWing。
- 无尽模式使用 [ClimbRoute](Assets/_Game/Core/ClimbRoute.cs) 与 [TrackSimulation](Assets/_Game/Core/TrackSimulation.cs)，循环复用场景中的金币与机关。改动计分或赛道时更新规则版本、记录键与线上榜单 ID，避免混榜。
- 冒险读取 [24 关配置](Assets/StreamingAssets/level_config.json)。依次解锁关卡，第 9 关起支持中继重试。现阶段多种机关共用移动开口、挡板和破障逻辑，专属 Boss、完整角色养成、广告和商店尚未完成。

## 两个人怎样比高度

1. 一人完成正式局并选「分享高度」。在编辑器中会复制挑战文本，iOS 调出系统分享面板。
2. 对方用同版客户端打开链接，或复制整条文本后点「好友挑战 → 粘贴挑战链接」。没有上架服务时也可通过这个方式试玩。首次收到链接不自动打开游戏时，可直接使用粘贴功能。
3. 双方起点都是 0 米。邀请固定发出时的高度，追平后还要再爬 1 米才能反超。结算可再次发起挑战。每周一 UTC 零点换周，旧邀请过期。
4. 本地挑战链接只提供目标米数，不证明成绩真实，也不会把邀请中的数字上传到榜单。未登录的本机记录按设备保存。

## iOS 与 Game Center

使用菜单 BlazeRush → Export iOS Xcode Project。导出会复用已保存场景，默认更新 [BlazeRushUnity_iOSBuild_v3/Unity-iPhone.xcodeproj](../BlazeRushUnity_iOSBuild_v3/Unity-iPhone.xcodeproj)。在 Xcode 中打开该工程，核对 Bundle ID 和签名团队，选择 iPhone 后按 ⌘R 运行。环境变量 `BLAZE_IOS_OUTPUT` 可以覆盖默认导出路径。

Unity 6000.0.0f1 的 iOS 导出由 [IOS27ScenePostProcessor](Assets/_Game/Editor/IOS27ScenePostProcessor.cs) 修正 GameAssembly 脚本。若旧工程提示找不到 `deploy_arm64/il2cpp`，检查 `artifacts/arm64/buildstate`。它应是一个目录，里面分别有 `Il2CppOutputProject` 和 `Libraries` 两个链接。修复后的脚本会在下次构建时自动处理旧的错误链接。

默认可离线玩和分享链接。真实周榜通过 [GameKit 桥接](Assets/Plugins/iOS/ClimbSocial.mm) 接入，工程未默认要求 Game Center 签名权限。启用联调需要以下配置。

1. 在对应应用的开发者配置中启用 Game Center，创建 ID 为 `com.kingxt.blazerush.height.v3` 的循环排行榜。按最高整数成绩降序，每周一 00:00 UTC 开始，每期持续 7 天。如果使用其他 ID，需同时更新桥接代码。
2. 在 iOS 的 Scripting Define Symbols 增加 `BLAZE_GAME_CENTER` 后重新导出。导出脚本加入 GameKit、签名权限和 URL scheme。用户主动从「本周排行」连接，上传本机当周最高分。仅使用测试账号和测试成绩联调。
3. 检查好友和全球两种范围、相同分数、跨周、断网恢复与双账号回邀。当前查询前 100 名和本人记录，未接自有服务端回放验分。发布前需确认账号切换、签名与正式榜单配置。

## 回归测试

界面使用随包内置的 [Noto Sans SC](https://github.com/google/fonts/tree/main/ofl/notosanssc) 字体子集（[许可](Assets/StreamingAssets/NotoSansSC-OFL.txt)）。新增文案时检查新字是否包含在 `Assets/_Game/Resources` 下的 `BlazeHUD.ttf` 和 `BlazeHUDBold.ttf` 中。缺字时同步更新两份字体和 [HudFontTests](Assets/_Game/Editor/HudFontTests.cs) 的测试样本，在启用图形设备的 Unity 编辑器中运行 EditMode 测试。

弹索使用 [CordSpring](Assets/_Game/Core/CordSpring.cs) 在 120 Hz 模拟中计算压缩和回弹。[ElasticBandView](Assets/_Game/Gameplay/ElasticBandView.cs) 根据同一接触位置画出弯曲的带面。EditMode 的 CordSpringTests 覆盖短索、长索、偏心、落速、倾角、单次释放和重开。iOS 触感需在支持 Core Haptics 的设备上体验。

Unity Test Runner → EditMode → BlazeRush.Tests.ClimbTests。覆盖循环到 18,000 米、各阶段限长和追速、氮气锁定、跨年换周、邀请解析、失败保留最高点、24 关自动通关与中继点。使用理想输入验证可达性，实际玩家的操作难度仍需真机盲测。
