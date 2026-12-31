# 赤焰冲顶 · Unity 6

用 Unity 6000.0.0f1 打开本目录，打开 [主场景](Assets/_Game/Scenes/Phase1_Level01_Kane.unity)，将 Game 视图设为竖屏，按 Play。首次点「开始攀登」进入[画线练习](Assets/_Game/Core/Practice.cs)，也可以随时点首页底部的「练习画线」重练。进入正式局后从 0 米起算，掉落不会扣掉已经达到的最高米数。

## 角色选择

左右拖动头像栏可连续浏览，松手后惯性滑动。轻点卡片切换角色，点上方模型可切换近景与全身。重新打开选角页时会定位到已选角色。桌面端也可以在头像栏上使用滚轮。

[横向滚动演示](Docs/Characters/Scroll.mp4) · [手机比例](Docs/Characters/Selection.png) · [平板比例（日文）](Docs/Characters/Selection-ja.png)。画面由 macOS 临时构建模拟拖动和点击录制。

新增角色时，给 [RunnerId](Assets/_Game/Core/HeightChallenge.cs) 追加独立编号，保留旧编号。在 [RunnerRoster](Assets/_Game/Gameplay/RunnerRoster.cs) 登记模型预制体、强调色和本地化名称及称号。头像路径为 `Resources/Panels/Portrait-<枚举名>.png`。显示顺序取自登记表，滚动范围随角色数自动调整。

## 灯里 · 金鱼灯

在「角色选择」横向滚动并点选[灯里](../CharacterDesign_05_Akari/README.md)，可以看到金鱼发簪、背灯和双尾。未解锁时可以预览，点击下方的「商城」按钮前往购买。解锁后可在练习和正式局中使用。连续三次完美接弹会依次点亮灯窗并展开扇形翼。氮气冲刺不额外点灯。 [早期选角与跑酷录像](../CharacterDesign_05_Akari/07_Akari_Run.mp4)

## 首页和商城

「开始攀登」下方从左到右依次为「本周排行」（Android 为「本周最高」）、「角色选择」、「练习画线」和「商城」。右上角只显示音乐开关。[菜单](Docs/Shop/Menu.png)入口默认隐藏。可在 Unity 播放时勾选 ClimbSession 组件的 Show Home Menu 预览，后续发布时可在 [ClimbPanels.cs](Assets/_Game/Gameplay/ClimbPanels.cs) 中修改 `showHomeMenu` 的默认值。

[商城](Assets/_Game/Gameplay/ClimbShop.cs)显示可用金币余额。点灯里卡片上的「解锁」会扣除 5,000 枚金币，永久解锁并自动选用灯里。每份本机存档只扣一次。余额不足时按钮不可用，并显示还差多少。旧版本中曾免费选用灯里的玩家会回到默认角色，不会自动消费。其余四位角色仍可免费使用。

落入熔岩后可花 10,000 枚金币复活一次，只在局内确认时扣款。下图来自独立竖屏测试程序，使用演示余额。

| 角色预览 | 金币不足 | 可解锁（[日文版](Docs/Shop/AkariReady-ja.png)） | 已解锁 |
|---|---|---|---|
| ![锁定时预览灯里](Docs/Shop/AkariPreview.png) | ![还差的金币](Docs/Shop/AkariShort.png) | ![可解锁灯里](Docs/Shop/AkariReady.png) | ![解锁后自动选用](Docs/Shop/AkariOwned.png) |

练习共五步、七笔。先在脚下横划，缩短弹索体验高度差，再压低右端向右弹，反向斜画触发回声，最后连续三次瞄准金色中心。角色到达顶点时会停下来等你画线，左右起笔都可以。松手时符合要求的线会吸附到虚线，画错可原地重试。体验完翼装冲刺和滑翔后结算。左上角可随时跳过练习，练习不计成绩和金币。

| 反向斜画触发回声 | 瞄准最后一次完美 | 三连后的翼装冲刺 |
|---|---|---|
| ![回声](Docs/Practice/Echo.png) | ![完美](Docs/Practice/Perfect.png) | ![翼装](Docs/Practice/Wings.png) |

## 原创配乐《熔脉跃升》

一轮 60 秒，128 BPM，4/4 拍，共 32 小节。开头用拨弦短句和低鼓呼应弹索起跳，中段留出空间，后半段加密打击乐，再回到第一拍。

- 主菜单和暂停页右上角的音符按钮可以单独开关音乐，设置保存在本机。金币、弹索和碎岩音效独立播放。
- [角色连击试听](Docs/Combo.wav) 每两秒换一位角色，依次为凯恩的火焰掠过、弥音的声呐回响、朔的金属破风声、咚咚的弹鼓和灯里的玻璃风铃与水滴。每组按 1、2、3 次完美接弹的顺序播放。游戏内第三次同时触发展翼。普通接弹、回声弹索的自动回弹和氮气冲刺不会播放角色连击音效。
- 新角色在 [Combo](Assets/_Game/Resources/Combo) 中按 `角色枚举名-1.wav` 到 `角色枚举名-3.wav` 添加三段单声道短音效。现有音效由[离线合成脚本](Tools/render_combo.py)生成，音频文件随工程提供，正常构建无需运行脚本。
- [按钮点击音](Assets/_Game/Resources/ButtonClick.wav) 为 82 毫秒的单声道短音。界面按钮通过 [ClickArea](Assets/_Game/Gameplay/ClimbHud.cs) 在有效松手时播放一次，滑出取消和禁用项保持安静。点击音使用独立音源，关闭配乐后仍能听到。
- 菜单里音乐较轻，开局后逐渐打开高频。冲刺时略微提高音乐音量，重要提示响起时暂时压低。暂停会保留播放位置，再来一局时沿用同一段音乐。
- [游戏音频](Assets/_Game/Resources/MagmaRise.ogg) 为 48 kHz 立体声，Unity 使用压缩内存模式。[播放与混音](Assets/_Game/Gameplay/ClimbMusic.cs) 由 ClimbSession 控制。试听文件和无损母带位于本机 Docs/Music，已从 Git 排除。
- 满能量氮气冲刺按实际出场角色播放 [Nitro](Assets/_Game/Resources/Nitro) 中的 `角色枚举名.wav`。五位角色均使用第二版 2.5 秒立体声混音，已包含人声、点火和破风声。仅在缺少专属音效时使用[通用喷射声](Assets/_Game/Resources/NitroJet.wav)。
- 连续三次完美接弹会触发[角色专属展翼声](Assets/_Game/Resources/Wings)，每段 1.8 秒。按 `角色枚举名.wav` 放入短喊和破风声，第三次接弹的打击声由游戏单独播放。缺少专属文件时使用[通用展翼声](Assets/_Game/Resources/WingRush.wav)。
- 展翼和氮气均使用 48 kHz 立体声，按实际出场角色在开局时预载。两种冲刺共用独立音源，吃金币和碎岩时音高不变。暂停和倒计时期间保留播放位置，结束或放弃本局时停止。

## 闪电金币与氮气

| 吃金币蓄能 | 满槽提示 | 氮气冲刺 |
|---|---|---|
| ![拾取](Docs/Hud/PanelConcept/Nitro-Climb.jpg) | ![满槽](Docs/Hud/PanelConcept/Nitro-Ready.jpg) | ![冲刺](Docs/Hud/PanelConcept/Nitro-Boost.jpg) |

[轻点百分比启动冲刺](Docs/Nitro-Tiered.mp4) · [金币接触判定慢放](Docs/Coin-Contact.mp4) · [双击冲刺的模拟器录像（旧版拾取范围）](Docs/Nitro-Run.mp4)

- 左上角火焰徽章和右上角山峰徽章顶边对齐，氮气百分比和高度共用水平中心线。火焰下方有 20 格斜切刻度，右侧分层显示高度、金币和三次完美接弹进度。右下角的八角按钮用于暂停。
- 普通状态没有磁吸。判定跟随头部、躯干和四肢的动画，金币的实体边缘接触身体后才计数并飞往左侧刻度。光晕、围巾和翼装不参与判定。
- 每串 5 枚，普通状态每枚增加 2% 氮气，收齐一串点亮两格，累计 50 枚充满。普通状态击碎石板奖励 5 枚，也增加 10%。满槽后继续计数，不能存第二次冲刺。
- 满槽时火焰徽章发光。在空中双击游戏区或轻点徽章、百分比、刻度，松手时启动 2.5 秒氮气冲刺。从刻度上滑出仍可画索。压下弹索时满槽提示保持亮起，离开弹索后可以冲刺。
- 氮气冲刺时刻度变为青色，由上向下消退，百分比切换为剩余秒数。氮气和翼装冲刺会吸引附近的金币，接触身体后才飞往右上角，仅增加数量。完美接弹负责翼装连击，不额外增加氮气。
- 金币余额可用于解锁灯里和复活。勋章按游戏中累计赚到的金币计算，达到 100、500、1500、5000 枚分别解锁四级勋章。消费后保留勋章。换周和切换 Game Center 账号保留本机余额。练习和冒险不计入钱包。
- 录像由临时演示版自动画索并模拟触控，正式版由玩家操作。

![同样长度的弹索，左侧为旧版，右侧为新版](Docs/Cord-Precision.jpg)

左侧为旧版，右侧为新版。图中两条弹索都长 120 个逻辑单位，金色区从 43.2 缩至 19.2。两端的接弹范围保持不变。

## 金币复活

正式无尽局中，守护符文优先自动救援。真正落入熔岩后，本局已收集的金币立即入账。余额满 **10,000** 枚时可在 8 秒内选择复活，每局限一次。只有按下复活按钮才扣款。选择结束本局或等到超时都不扣费，余额不足时直接显示成绩。

复活时熔岩下降 100 米，角色向上弹起。接下来 3 秒可以正常画索、使用氮气、撞碎障碍，触及熔岩也会被弹回。角色周围的青色光环随保护时间缩短。保留本局峰值、氮气和已收集的金币，重新计算当前连击。复活后继续按同一局最高高度计入个人纪录和周榜，跨周规则不变。

| 复活确认 | 保护倒计时 | 结算明细 |
|---|---|---|
| ![余额刚好够复活](Docs/Revive/Offer.png) | ![复活后保护](Docs/Revive/Shield.png) | ![金币结算](Docs/Revive/Result.png) |

上图为本地独立测试存档。初始余额 9988 枚，第一段获得 12 枚后复活，第二段获得 7 枚。结算页显示全局共获得 19 枚，扣除 10000 枚后可用余额为 7 枚。

- [本局结算](Assets/_Game/Core/RunRewards.cs)在每次落入熔岩时只发放尚未入账的金币。主动放弃不发放未结算部分。复活扣款后立即保存，重开、超时和重复点击都不会再次扣款。
- [钱包](Assets/_Game/Core/CoinWallet.cs)从旧存档的累计金币初始化余额。玩法通过 `ICoinWallet` 扣费，价格统一取 `BlazePhysicsEngine.ReviveCost`。仅正式游戏所得增加勋章进度。
- 当前未接入真实支付。后续商店应先验证交易，按商品配置确定金币数，再调用 `CreditVerifiedPurchase(transactionId, amount)`。首次成功入账后要持久化余额和订单记录，再确认交付。同一存档重放已处理的交易不会再次发币。本地存档只能在该设备的现有数据内去重，正式售卖前需完善订单核验、跨设备账本和补发流程。
- [复活物理测试](Assets/_Game/Editor/RevivePhysicsTests.cs)与[结算测试](Assets/_Game/Editor/RunRewardsTests.cs)覆盖守护优先、每局一次、保护时长、余额边界、超时放弃和二次结算。

## 局内符文

无尽攀登中，角色碰到符文石就会激活能力。左上角氮气槽下方显示图案、剩余秒数和倒计时环。暂停不耗时，最后 3 秒闪烁提醒。限时符文同时只能有一种，拾取新符文会替换旧效果。守护可以独立保留到落入熔岩时使用。重新开局会清空所有效果，练习和冒险不投放符文。

![六种符文图标](Assets/_Game/Resources/Panels/RuneAtlas.png)

| 符文 | 效果 | 有效期 | 抽取权重 |
|---|---|---|---:|
| 黄金 | 单枚金币计 2 枚，碎岩奖励 10 枚，充能保持原值 | 10 秒 | 30 |
| 引力 | 牵引半径 108 个逻辑单位内的金币，接触身体才结算。冲刺时沿用冲刺吸附 | 8 秒 | 25 |
| 守护 | 落入熔岩时自动弹起。不能叠加，每局最多两次 | 触发一次 | 10 |
| 雷霆 | 每枚金币充能 4%，碎岩充能 20%。冲刺期间仍不充能 | 8 秒 | 15 |
| 破岩 | 一击撞碎普通石门、移动石门、旋转岩锤、爆裂熔晶和坠落巨石 | 10 秒 | 15 |
| 烈焰 | 普通弹索跃升高度提高约 50%，双铆保持 3 倍，冲刺不变 | 8 秒 | 5 |

580 米固定出现引力，让玩家更容易收齐金币、攒出氮气。第二、三处主符文按当周顺序引入守护和雷霆，第三处若在分岔，另一侧提供引力。第四处主符文是黄金。之后按表中权重抽取，排除上一处的选项。已有守护或已用完两次时不显示多余的守护。间隔依据上一处的高度决定，1500 米前为 500–700 米，1500 至 3000 米为 450–650 米，之后为 400–600 米。若位置落在分岔内，两条通道各放一枚，碰到一枚后另一枚消失。每局依据起跑时所在的 UTC 周固定布局，拾取或错过均不改变后续位置和类型。

| 接近黄金符文 | 激活与倒计时 | 黄金与守护同时生效 |
|---|---|---|
| ![接近](Docs/Runes/Approach.png) | ![黄金](Docs/Runes/Gold.png) | ![守护](Docs/Runes/Guard.png) |

画面来自调整符文顺序前的 Unity 6 macOS 竖屏测试程序。脚本自动画索并拾取赛道中的黄金符文。第三张在测试程序中提前激活守护，用于核对两个状态的布局。

[符文规则](Assets/_Game/Core/Runes.cs) · [回归测试](Assets/_Game/Editor/RuneTests.cs) · [图标源文件](Docs/Hud/PanelConcept/Parts/RuneAtlas.svg)

## 无尽攀登 · 龙焰深井

以下历史画面用于展示场景、石挡板和动作。金币和能量条以本页开头的演示为准。

| 翼装冲刺 | 氮气冲刺 | 坠入熔岩 |
|---|---|---|
| ![翼装尾焰](Docs/Furnace-Sprint.jpg) | ![高处冲刺](Docs/Furnace-Nitro.jpg) | ![落入熔岩](Docs/Furnace-Lava.jpg) |

[翼装冲刺到落入熔岩](Docs/Furnace-Run.mp4) · [氮气冲刺](Docs/Furnace-Nitro.mp4) · [漏接与落入熔岩慢放](Docs/Furnace-Splash.mp4)

三次完美接弹或主动开启氮气后，角色身后会出现一束随冲刺强度变化的[火焰和飞散余烬](Assets/_Game/Resources/BlazeHeat.shader)。冲刺速度和持续时间保持不变。

**引力漩涡**　正式无尽局在 900 米右壁向所有玩家开放漩涡。如果在开局完成紫索自动回弹，还能提前在 138 米右壁接上漩涡。画一条左高右低的斜索，向右弹进蓝紫色圆环。角色会自动绕圈，等角色转到朝向井中央的金弧、听见提示音时，轻点游戏区任意位置即可向上甩出。脱离后能立刻重新画索。沿中路上升或在冲刺中穿过圆环都能绕开。

| 进圈后的操作 | 从甩出点算起的上升高度 |
| --- | --- |
| 金弧亮起前轻点 | 斜向对侧，约 31 米 |
| 0.80 秒起至 1.05 秒前轻点 | 完美甩出，约 80 米 |
| 错过金弧后轻点 | 向上约 34 米 |
| 不操作，满 1.20 秒自动释放 | 向上约 30 米 |

每个漩涡只能借力一次。旋转期间熔岩追速降到 20%，最高只到轨道下方。甩出保留已有完美接弹进度，不额外增加连击。900 米之后，下一个漩涡在 1396 米左壁。从 2571 米左壁起，每隔 800 米左右交替出现。练习和冒险关卡不出现漩涡。

[三种脱离方式对比](Docs/GravityVortex.mp4) 使用 Unity 实际场景和物理计算，模拟画索和轻点，隐藏常规界面。首段金弧附近为半速慢放。

**追逐火灵**　正式无尽局越过 350 米的石门后，角色升到 352 米时，一只戴着青色宝石的[小火狐](Docs/EmberFox.png)会从 366 米左壁飞出。它先贴壁上升，向井中央探身后折回左侧，再转向 450 米石门的右侧缺口。它转弯时三束尾焰会跟着摆动，玩家靠近时它会竖起耳朵，转眼望向玩家。

把弹索较低的一端朝向火狐即将飞到的位置，瞄准它的脸。角色身体碰到火灵就会弹起，碰到尾焰、光晕或用弹索划过它都无效。错过时它会在 486 米化成火星，不扣金币、氮气或连击。

从 1885 米开始，每隔 800 米出现一只。火灵从角色所在的岔路飞出，合流后跟着移动石门的缺口穿过。每次飞行 120 米，同一段只出现一次。练习和冒险关卡保持原样。

追上时保留向上的动能，在没有阻挡的情况下额外上升约 70 米。正在下落时会立即向上弹起。压索、跑墙或冲刺中追上，等当前动作结束再兑现一次弹射。奖励不消耗氮气、不计入完美连击，只有追逐路线上的那道石门可以借这次弹射直接击碎。

[Unity 演示](Docs/FireSpirit.mp4) · [飞行与弹射规则](Assets/_Game/Core/FireSpirit.cs) · [回归测试](Assets/_Game/Editor/FireSpiritTests.cs)

演示从通过第一扇门后开始。脚本设置起始位置、速度和画索操作，Unity 实时物理计算追逐与碰撞。视频按 0.8 倍速播放，接触片段放慢至 0.4 倍速。隐藏游戏 HUD，另配说明字幕和音效，火灵出场和弹射声取自游戏。

**回声弹索**　正式无尽局先在 45–99 米出现，后续在 860–884 米、1760–1784 米、3112–3136 米出现，之后每 800 米重复。以青索中点的高度判定。每段只能触发一次。练习在第四步单独演示，冒险关卡不触发。

看到两侧紫晶后，在脚下向通道中央斜画一笔，倾角至少 5°。例如角色在左侧时，画一条左高右低的青索。右上方会同时出现一条反斜的紫索，中点比青索高 23 米。角色踩下青索向右上方弹起，上升时穿过紫索，落回紫索后自动向左折返。反向画法同理。

紫索接住角色后，第二弹的上升高度约为同长度普通弹索的 **2 倍**，从紫索起跳点算起。横向折返速度不变。第二弹保留手动连击，不额外计入完美次数。第三次完美或主动开启氮气时优先冲刺。

水平画索仍可普通弹跳。紫索不会跟着角色移动，角度太浅或向外弹都有可能错过。若落点不对，可以直接重画接管，轻点不会取消紫索。熔岩淹没紫索后提示消失，追速和守护规则不变。

[原速与慢放演示（调整第二弹高度前）](Docs/EchoCord-Gameplay.mp4) · [回声索生成](Assets/_Game/Core/EchoCord.cs) · [弹跳高度计算](Assets/_Game/Core/BlazePhysicsEngine.cs) · [回归测试](Assets/_Game/Editor/EchoCordTests.cs)

演示由 Unity 6 渲染，脚本只设置起始状态和第一笔画索。两次压索、弹起和折返均由游戏物理计算。视频隐藏游戏 HUD，另加字幕和音效，后半段以 1/3 倍速回放。

**坠落巨石**　无尽模式的第一颗巨石嵌在 1250 米的左壁，替代该处的移动石门。约 1182 米时左壁发亮、开裂并落下碎石。顺着右侧两串金币画斜索向右弹，避开落石。两串共 10 枚金币，沿用原来的数量和充能规则。第二颗在 3000 米右壁，之后每隔 1600 米换边出现，与旋转岩锤交替。冒险关卡保持原样。

预警至少持续 1.2 秒。若角色还没获得可画索的下落机会，巨石会等到角色开始下落或已经越过它。巨石用 0.35 秒从岩壁剥离，随后沿所在侧加速滚落。直径约为所在位置通道宽度的 32%，对侧保持畅通。碎石和火花没有伤害。避开后，巨石会砸入下方熔岩并激起浪花。

普通弹射和完美弹射被砸中都会清空连击，向安全侧下方弹开。可立即重新画索，接下来 1 秒内不会被其他落石、岩锤或熔晶再次击退。守护仍在落入熔岩时触发。氮气冲刺、翼装冲刺和破岩符文可以撞碎巨石并保留连击。

[躲避、自救与冲刺演示](Docs/FallingBoulder.mp4) · [场景截图](Docs/CoreAscent/FallingBoulder.png) · [物理规则](Assets/_Game/Core/FallingBoulder.cs) · [回归测试](Assets/_Game/Editor/FallingBoulderTests.cs)

演示由 Unity 6 渲染，脚本设置起始位置、速度和画索操作，最后一段预先充满氮气。视频按 0.6 倍速播放，未叠加 HUD 和声音。

**熔岩喷泉**　无尽模式的第一处喷口在 730 米左壁，第二处在 1350 米右壁，替代原 750 米和 1350 米的双铆石门。从 2110 米起，每隔 800 米左右交替出现，喷口与下一处岩锤或落石相距 90 米。冒险关卡不受影响。

距喷口 22 米时开始预热，0.6 秒后喷出金色气流，最多持续 1.8 秒。顺着 5 枚金币弹入气流，沿中心升满 45 米后还能靠惯性上升约 15 米。斜穿会较早离开，下落时也能借力自救。每处只托举一次，离开后气流消散。可以绕行，喷泉不打断连击、不提供无敌，也不增加金币投放。冲刺和接索优先。

[借力与自救演示](Docs/LavaGeyser.mp4) · [场景截图](Docs/CoreAscent/LavaGeyser.png) · [物理规则](Assets/_Game/Core/LavaGeyser.cs) · [回归测试](Assets/_Game/Editor/LavaGeyserTests.cs)

演示由 Unity 6 渲染。脚本设定起始位置、速度与画索操作，依次展示 730 米的主动弹入和 1350 米的下落自救。视频按 0.6 倍速播放，未叠加 HUD 和声音。

**爆裂熔晶**　无尽模式在 1500 米首次出现，之后每隔 800 米左右交替。距熔晶 41 米时开始预警，红色外环标出危险区域，内环收缩并响起三声提示音。0.6 秒后爆炸，持续 0.15 秒。顺着金币从另一侧绕过，或在爆炸前冲出红环。两串金币沿用原有数量和充能规则。

爆炸命中会清空连击，将角色推向安全侧下方。每颗熔晶只会击退一次，碎片不会造成伤害，可以马上画索接人。守护仍在落入熔岩时生效。翼装冲刺、氮气冲刺和破岩符文能抵御爆炸，在引爆前碰到晶体还会将其击碎，取消爆炸。

[爆裂熔晶演示](Docs/BurstCrystal.mp4) · [场景截图](Docs/CoreAscent/BurstCrystal.png) · [物理规则](Assets/_Game/Core/BurstCrystal.cs) · [回归测试](Assets/_Game/Editor/BurstCrystalTests.cs)

演示由 Unity 6 渲染，脚本设置起始位置、已通过的石门和画索动作，依次展示沿金币避开、被击退后重新接弹、带破岩符文击碎晶体。最后一段预先激活破岩符文。视频按 0.6 倍速播放，未叠加 HUD 和声音。

**旋转岩锤**　无尽模式从 2200 米开始，每隔 1600 米出现一次。锤头在两侧岩壁间来回摆动，完整周期为 2.8 秒。看准锤头摆向一侧的时机，从另一侧弹上去。锁链和支点可以穿过。岩锤下方 50 米处不再放置双铆和石门，附近的金币与符文也会避开摆动区域。

锤头击中角色会清空连击，沿摆动方向把角色打向侧下方。接下来 1 秒内岩锤不会再次击退角色，可以立即画索接人。守护符文留到落入熔岩时触发。氮气冲刺、翼装冲刺和破岩符文都可以直接击碎锤头，普通完美弹射仍需避让。

[旋转岩锤演示](Docs/RockHammer.mp4) · [场景截图](Docs/CoreAscent/RockHammer.png) · [物理规则](Assets/_Game/Core/RockHammer.cs) · [回归测试](Assets/_Game/Editor/HammerTests.cs)

演示由 Unity 6 渲染，脚本设置起始位置、摆动时机和画索操作，依次演示避让、受击后接弹和破岩。最后一段预先激活破岩符文。视频按 0.6 倍速播放，未叠加 HUD 和声音。

**飞檐走壁**　无尽模式的第一段青色发光岩壁在左侧 180–280 米，第二段在右侧 965–1065 米。第三段从 2015 米开始，此后每隔 800 米出现一次，左右交替。压低弹索靠近岩壁的一端，斜弹撞上发光处，角色就会自动以每秒 75 米的速度沿墙跑。轻点屏幕可提前跳回场内，不点则在末端自动跳出，再向上跃升约 40 米。下落时继续画索接住角色。

每段岩壁只能触发一次。沿途有 5 枚金币，碰到一枚增加 2% 氮气，提前跳出会错过余下的金币。跑墙保留完美连击，翼装和氮气冲刺会直接通过。走中路也可以继续攀登。

[飞檐走壁演示](Docs/WallRun.mp4) 先展示凯恩在左壁跑到顶，再展示弥音从右壁提前跳出。演示用脚本模拟画索和离墙操作，由 Unity 6 渲染，以原速的三分之二播放，未叠加 HUD 和声音。

**双铆蓄力**　无尽模式首组铆点位于 314 米，正上方是 350 米的裂心门。铆点连线中点与石门中心相距 36 米。后续每隔 200 米安排一组，跳过分岔、岩锤前的预留区和休息段。角色升过铆点后，沿青色虚线一笔划过两点，左右方向都可以。弹索吸附后整条变金，落在索上即可弹起约同长度普通弹索的 3 倍高度，一次撞碎对应的石门，获得 5 枚金币。蓄力保留原有完美连击，不增加连击，也不消耗氮气。漏连时仍可用普通弹索接住角色，按原规则分两次顶碎石门。

| 划过两点前 | 自动吸附 | 踩下蓄力 |
|---|---|---|
| ![双铆提示](Docs/CoreAscent/Rivets-Ready.png) | ![金色弹索](Docs/CoreAscent/Rivets-Snap.png) | ![弹索受力](Docs/CoreAscent/Rivets-Loaded.png) |

以上为 Unity 6 的场景渲染，未叠加 HUD。赛道规则升级到 v13，本机仍按赛道版本分开存档，旧记录保留在各自的 v3 至 v12 存档中。Game Center 继续使用原周榜，同一账号当周的线上最高成绩可同步到新版。角色选择、教程、标记偏好和冒险进度沿用。

**顶碎石挡板**　普通挡板可以从缺口穿过，也可以从下方顶开。普通弹跳第一次上顶会让岩石开裂、掉下小碎屑，角色被弹回，连击清零。重新画索接住角色，再顶同一块石头，岩块就会散开掉落。裂缝随移动挡板保留，左右两侧共享同一块挡板的受损状态。穿过缺口和下落都不会增加撞击次数。

翼装或氮气冲刺能一次撞穿。单次完美接弹仍需顶两次。只有击碎挡板才会奖励 5 枚金币，落石不会造成二次碰撞。[实速演示](Docs/Stone-Run.mp4) · [两次撞击慢放](Docs/Stone-Slow.mp4)

| 完好岩石 | 第一次顶裂 | 第二次掉落 |
|---|---|---|
| ![挡板](Docs/Stone-Intact.jpg) | ![撞裂](Docs/Stone-Crack.jpg) | ![落石](Docs/Stone-Fall.jpg) |

[石挡板与峭壁的接缝对比](Docs/Stone-Joint.jpg) 左侧是旧版，右侧是新版。深井的挡板根部按上下岩壁的轮廓伸入山体，首次撞击时挡板震动，接缝处的岩石仍贴着峭壁。两侧的岩石和阴影在挡板脱落时淡出，不占用通行缺口。

**无尽追速**　按本局最高米数在相邻节点间线性插值。起步每秒 12 米，首次侧风区（1600–1750 米）保持每秒 22 米，3200 米起接回原曲线，8000 米后封顶。弹索限长不变，冒险仍按各关配置追击。

| 最高高度（米） | 0 | 100 | 300 | 800 | 1600 | 1750 | 2400 | 3200 | 4800 | 8000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 追速（米/秒） | 12 | 14 | 16 | 19 | 22 | 22 | 27 | 31 | 34 | 38 |

650、950、1650、1750 米不设石门，给第一次吸金币、漩涡甩出和侧风换向留出空间。分岔入口前有五枚金币指路。1825、2625 米的分岔在右路收集金币。从 3425 米开始，金币路线每隔 800 米左右交替，先左后右。

**三层环境**　无尽模式按本局最高米数切换环境。首次达到 3000 米、6000 米时，画面分别用 0.75 秒过渡到岩土和海洋。角色回落时仍留在已抵达的环境，暂停时过渡也会暂停。

![地火、岩土、海洋](Docs/Ascent.jpg)

| 环境 | 本局最高高度 | 视觉线索 |
|---|---|---|
| 地火 | 0–2999 米 | 深井火山口、火星和翻滚的玄武岩 |
| 岩土 | 3000–5999 米 | 琥珀色洞光、岩柱、沉积岩和垂藤 |
| 海洋 | 6000 米起 | 水纹、光束、海草、气泡、鳐鱼和鱼群 |

进入海洋后，每上升 3000 米，海底景物衔接到下一段海洋。经过 9000 米、12000 米及之后各循环点时，水光和生物动画持续播放，高度、得分、追击速度和机关进度照常累积。重新开局才从地火出发。

[环境演示](Docs/Ascent.mp4) 使用 Unity 编辑器渲染，选取不同高度的场景，隐藏常规界面。对应的[远景](Assets/_Game/Resources/AscentDepth.cginc)、[岩壁](Assets/_Game/Resources/Furnace.shader)、[动植物和粒子](Assets/_Game/Gameplay/ClimbArena.Regions.cs)实时绘制。侧风与分岔金币按所在路段的高度判定。首页与练习保留地火，冒险按原章节显示。

**熔岩追击**　各层的危险都来自下方不断上升的熔岩面。地火层远处的火山口和海洋层的水面只表现景深。出现「熔岩逼近！」时仍可用弹索自救。失去保护后脚部触及熔岩会停止操作，记录当前最高高度。角色从落点沉入熔岩，两侧溅起熔浆，约 0.83 秒后显示[复活选择](#金币复活)或结算面板。

**辨认侧风**　看浅色风痕、橙色火星和灰烬飘向哪边，角色在空中就会被推向那边。无尽模式从 1600 米起每 800 米有一段 150 米的侧风。前两段风力为原来的 80%，先向右吹 75 米，再向左吹 75 米。岩土层恢复原风力，先向右吹 60 米，中间停风 30 米，再向左吹 60 米。海洋层风力比岩土层弱，每 50 米换一次方向，下一段侧风从相反方向开始。[实速演示](Docs/Crosswind.mp4) 从 1590 米附近开始，临时脚本负责画索。[半速回放](Docs/Crosswind-Slow.mp4) 可看清火星拖尾与风向变化。[风效](Assets/_Game/Gameplay/ClimbArena.Wind.cs) 按每个高度的实际风向绘制，靠近角色与弹索时淡出。

**如何蹬墙**　压低弹索右端向右跳，压低左端向左跳。斜向撞上峭壁，角色会自动蹬墙，向场内上方弹回。两侧的青色箭头每屏只出现一排，没画箭头的岩壁也可以借力。轻擦岩壁只改变横向速度，避免侧风把角色连续弹起。蹬墙不增加完美连击，下一次下落仍要用弹索接住。

演示来自 iPhone 16 Pro Max 模拟器。另有[蹬墙慢放](Docs/Furnace-Slow.mp4)和[旧版高处试跑](Docs/Furnace-Loop.mp4)供核对地形。高处试跑分三段，分别快进至 763 米、1563 米和 3963 米，再以正常速度越过原切图高度和[旧版首次坐标重置](Docs/Furnace-4000.jpg)。演示版用脚本放置弹索，碰撞、弹跳和镜头都由游戏计算。正式版由玩家画索。

[峭壁轮廓](Assets/_Game/Core/ClimbRoute.cs) 左右独立生成，每 800 米重复一轮岩脊。为保持跑墙方向交替，游戏在 4800 米首次重置坐标，之后每 1600 米重置一次。宽阔处有较大的岩台，窄道内的突起较小。[前景岩壁](Assets/_Game/Gameplay/ClimbArena.Furnace.cs) 沿碰撞边界生成，远处岩层与漂浮碎岩不参与碰撞。

[地核透视](Assets/_Game/Resources/FurnaceDepth.cginc) 让脚下的岩层随攀升向深处收拢。熔岩的亮流与暗壳由连续噪声驱动，暂停时冻结。镜头随高度重置坐标时，背景保留攀升进度。[角色和弹索](Assets/_Game/Gameplay/ElasticBandView.cs) 附近的背景会降低对比度，碎岩也会淡出。

[场景测试](Assets/_Game/Editor/VistaTests.cs) 检查三层环境的顺序、过渡、海洋循环接缝、蹬墙方向和起跳高度。[无尽攀登测试](Assets/_Game/Editor/ClimbTests.cs) 自动试跑至 18000 米，检查熔岩追击、连续计分和机关刷新。

当前主角为[火燕 · 凯恩](Assets/_Game/Resources/KaneFireSwallow.prefab)，可查看[实际练习画面局部](Docs/FireSwallow-Practice.png)、[动作视频](../CharacterDesign_01_Kane/05_Kane_Motion.mp4)与[模型及动作说明](../CharacterDesign_01_Kane/FireSwallow/README.md)。

## 操作与角色

- 在角色下方拖动鼠标或手指画线。短线弹得更高，压低右端向右弹，压低左端向左弹。每条线只接一次，连续三次落在金色中心才会自动展开翼装。落在两侧青色区域依然能弹起，连击归零。
- 金色区沿弹索量取，从中点向两边各延伸线长的 8%，每侧最短 5、最长 10 个逻辑单位。画线时计算一次，显示和碰撞共用这个宽度。短线仍有可瞄准的中心，拉长弹索主要增加普通接弹范围。
- [弹索演示，原速和四倍慢放](Docs/ElasticBand.mp4)。触点出现后横划至两端成形，松手即可。踩上去后不用再按，凯恩会屈膝压低弹索，随后自动弹起。靠近端点时压得浅，长索压得更深，短索回弹更快。弹出后残留的振动没有碰撞，不会阻挡下一次划线。
- 氮气满后连续轻点两次游戏区，或轻点左上角氮气槽。冲刺期间暂停充能。翼装结束后若氮气已满，上升或下落时都能直接冲刺，无需再接弹索。轻点右下角暂停键后，可以关闭目标提示或放弃本局。
- 主场景的 Level01SessionController 已绑定 KaneFireSwallow。默认启动 ClimbSession，勾选 Preview Level Only 可预览旧版第一关。角色位移由物理驱动，骨骼由 [FireSwallowMotion](Assets/_Game/Gameplay/FireSwallowMotion.cs) 驱动。替换为外部 Humanoid 时，保持模型原点在角色中心，Animator 沿用 IsFalling、SpeedY、FlipGood、SpinPerfect、WallKick、IsJetWing。
- 无尽模式使用 [ClimbRoute](Assets/_Game/Core/ClimbRoute.cs) 与 [TrackSimulation](Assets/_Game/Core/TrackSimulation.cs)，循环复用场景中的金币与机关。赛道版本决定本地记录键，更新赛道时沿用原有的 Game Center 排行榜 ID。
- 冒险读取 [24 关配置](Assets/_Game/Resources/level_config.json)。依次解锁关卡，第 9 关起支持中继重试。现阶段多种机关共用移动开口、挡板和破障逻辑，专属 Boss、完整角色养成、广告和商店尚未完成。

## 排行与战绩分享

1. 从首页底部或正式无尽局结算页进入「本周排行」（Android 为「本周最高」）。iOS 可切换 Game Center 好友榜和全球榜。
2. 点击「分享战绩」，通过系统分享面板发送本周最高成绩的图片和文字。图片生成失败时仅分享文字，编辑器中复制文字。没有本周成绩时会提示先完成攀登。
3. 每周一 09:00 UTC（北京时间 17:00）换周。未登录时也可以分享本机的本周最高成绩。

### 战绩图

[本周最高中文示例](Docs/Hud/Share-Week.jpg) · [英文示例](Docs/Hud/Share-Week-en.jpg)

[ScoreCard](Assets/_Game/Gameplay/ScoreCard.cs) 在点击分享后生成 1080 × 1440 的 JPEG。排行榜分享本周最高成绩。海报统一使用品牌主视觉弥音，分享文案和高度单位沿用游戏内的语言包和计分字体。示例成绩为演示数据。

更新品牌素材时保留 AppIcons/Mio.png 和 Launch/Mio.png 的 GUID，或在 [ShareBrand](Assets/_Game/Resources/ShareBrand.mat) 中重新指定图标和主视觉。图片保存在系统缓存的 score-cards 子目录，每次分享时清理一天前的旧图。Android 通过 FileProvider 授予单张图片的临时读取权限。生成失败时仍可发送成绩文字。

## 命令行构建

在 macOS 上保存 Unity 中的修改，然后在仓库根目录运行。需要 Python 3、已激活的 Unity 以及对应平台的构建模块。iOS 还需要完整的 Xcode。

| 命令 | 输出（相对仓库根目录） |
|---|---|
| `make build ios` | `BlazeRushUnity_iOSBuild_v3/Unity-iPhone.xcodeproj` |
| `make build android` | `BlazeRushUnity/Builds/Android/BlazeRush.apk` |
| `make build ios android` | 依次更新 Xcode 工程并生成 APK |

[构建脚本](Tools/build.py) 将已保存的源码、资源和工程设置同步到 `Builds/.work` 下的独立副本，保留各平台的编译缓存。原工程可以继续在 Unity 中打开。日志位于 `Builds/iOS/unity.log` 和 `Builds/Android/unity.log`。

- iOS 导出完成后，打开上表中的工程，选择 `Unity-iPhone` 和目标设备，按 ⌘R 编译运行。脚本不调用 Xcode 编译、签名或打包 IPA。
- 首次运行时若目标目录不存在，脚本会复制完整工程。之后只同步游戏数据、生成的 C++ 代码和库，保留 Xcode 中设置的签名、构建号和图标。新增原生插件或更改工程配置时，请对照每次重新导出的 `Builds/iOS/Xcode` 补齐工程设置。
- Android 使用工程当前的签名配置，默认调试签名。Unity Hub 需安装 Android Build Support、SDK & NDK Tools 和 OpenJDK。
- 按 `ProjectSettings/ProjectVersion.txt` 中的版本依次查找 `/Applications/Unity/Hub/Editor` 和 `~/Library/Unity/Editors`。自定义路径可用 `UNITY_IOS` 或 `UNITY_ANDROID` 指向对应的 `Unity.app/Contents/MacOS/Unity`。

## Android 真机试玩

1. 在 Unity Hub 为 6000.0.0f1 安装 Android Build Support，包含 Android SDK & NDK Tools 和 OpenJDK。
2. 在 File → Build Profiles 切换到 Android，再选 BlazeRush → Build Android APK。输出为 `Builds/Android/BlazeRush.apk`，使用项目当前签名配置，默认调试签名。包名为 `com.jzzz.blazerush`，支持 Android 6.0 起的 ARM64 设备。
3. 也可在关闭该工程后，从本目录运行以下命令。安装前请确认 ADB 连接的是目标测试设备。

```sh
/Applications/Unity/Hub/Editor/6000.0.0f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -quit -projectPath "$PWD" -buildTarget Android \
  -executeMethod BlazeRush.Editor.AndroidBuild.BuildApk -logFile -
adb install -r Builds/Android/BlazeRush.apk
```

Android 构建菜单仅在打包期间启用单一的 Input System。局内按返回键或切到后台会暂停，暂停页再按返回键会倒数三秒继续。其他页面按返回键回首页，首页按返回键将游戏移到后台。

Android 保存个人最佳和本周最高，支持系统分享战绩。成绩保存在本机，尚未接入 Android 在线排行榜。两个平台均从 Resources 读取同一份关卡配置。

## iOS 与 Game Center

使用菜单 BlazeRush → Export iOS Xcode Project。导出会复用已保存场景，默认更新 [BlazeRushUnity_iOSBuild_v3/Unity-iPhone.xcodeproj](../BlazeRushUnity_iOSBuild_v3/Unity-iPhone.xcodeproj)。在 Xcode 中打开该工程，核对 Bundle ID 和签名团队，选择 iPhone 后按 ⌘R 运行。环境变量 `BLAZE_IOS_OUTPUT` 可以覆盖默认导出路径。

Unity 6000.0.0f1 的 iOS 导出由 [IOS27ScenePostProcessor](Assets/_Game/Editor/IOS27ScenePostProcessor.cs) 修正 GameAssembly 脚本。若旧工程提示找不到 `deploy_arm64/il2cpp`，检查 `artifacts/arm64/buildstate`。它应是一个目录，里面分别有 `Il2CppOutputProject` 和 `Libraries` 两个链接。修复后的脚本会在下次构建时自动处理旧的错误链接。

iOS 首页左上角可打开隐私政策。按钮文案跟随游戏语言，[PanelText](Assets/_Game/Gameplay/PanelText.cs) 将简中、繁中分别指向[简体中文](https://redonote.com/cinderhop/privacy-zh-Hans.html)和[繁體中文](https://redonote.com/cinderhop/privacy-zh-Hant.html)政策，其余语言打开[英文版](https://redonote.com/cinderhop/privacy.html)。更新数据处理方式时，请同步核对官网和 App Store Connect 的隐私答复。

iOS 默认启用 [GameKit](Assets/Plugins/iOS/ClimbSocial.mm)。启动时自动尝试连接已登录的玩家。需要登录时，从「本周排行 → 连接 Game Center」打开 Apple 登录界面。取消登录后仍可离线玩和分享战绩。

正式无尽局结算时同步当周最高米数。首次连接时合并本机游客成绩，切换账号时分开保存各自的周成绩。未同步的成绩在回到前台、打开周榜或点击「同步周榜」时重试。练习、冒险和跨周结束的局不计入周榜。好友榜和全球榜各取前 100 名及本人排名。

1. 工程默认使用 Ju Zhen Zhuan Zhi 团队（`5NU9S58W2U`）和 `com.jzzz.blazerush`。导出脚本为主应用添加 Game Center 权限，为 UnityFramework 链接 GameKit。真机签名需要包含 `com.apple.developer.game-center` 的专用描述文件。
2. 沿用 [App Store Connect](https://developer.apple.com/help/app-store-connect/configure-game-center/manage-leaderboards/) 已配置的循环排行榜 `com.jzzz.blazerush.height.v12`。每周一 09:00 UTC（北京时间 17:00）重启，持续 7 天，取最高整数成绩并降序排列，单位为米。[周榜代码](Assets/_Game/Gameplay/WeeklyBoard.cs)读取 [HeightChallenge.LeaderboardID](Assets/_Game/Core/HeightChallenge.cs)，好友榜、全球榜和成绩上传共用该 ID。
3. 用测试账号在真机检查好友与全球排名、换号、跨周、断网恢复与战绩分享。若登录成功但周榜一直无法同步，可在 Xcode 日志中过滤 `[BlazeRush] Game Center`，核对榜单 ID 和本期开始日期。当前未接自有服务端回放验分。

## 面板与语言资源

[中文界面](Docs/Hud/PanelConcept/Runtime-zh-Hans.jpg) · [英文界面](Docs/Hud/PanelConcept/Runtime-en.jpg) · [设计尺寸与组件](Docs/Hud/PanelConcept/README.md)

- [ClimbPanels](Assets/_Game/Gameplay/ClimbPanels.cs) 负责布局和点击。标题、按钮文字、提示、成绩均在运行时绘制。预览来自 macOS Unity 测试构建，成绩为示例值。
- [PanelArt](Assets/_Game/Gameplay/PanelArt.cs) 只绘制 [无字贴图](Assets/_Game/Resources/Panels)。更新美术时修改 [Parts](Docs/Hud/PanelConcept/Parts) 的 SVG，在 Node 可加载 sharp 的环境下运行 `node Tools/render_panels.cjs`。完整设计稿含转曲文字，只作参考。
- [PanelText](Assets/_Game/Gameplay/PanelText.cs) 在启动和回到前台时读取系统或应用语言。iOS 使用主应用的本地化目录，Android 在构建时生成应用语言列表。未支持的语言以及译文中遗漏的字段回退到英语。
- [16 种语言旧版首页预览](Docs/Hud/PanelConcept/Runtime-Locales.jpg) 来自 macOS Unity 独立测试构建，每行从左到右依次为简中、繁中、日、韩，英、西、葡、法，德、意、俄、土，以及印尼、越南、波兰、荷兰语。高度为演示数值。
- 简体中文显示「赤焰冲顶」，繁体中文显示「赤焰衝頂」，其他地区显示 Cinderhop。中文优先读取 Hans / Hant 脚本标记，只有地区信息时台港澳使用繁体。巴西和葡萄牙共用葡语文本，拉美与西班牙共用西语文本。
- 新增语言时复制 [英文语言包](Assets/_Game/Resources/Locales/en.json)，保留各字段及格式占位符。为普通和粗体设置 `regularFont`、`boldFont`，路径相对 Resources 且不含扩展名。将语言加入 `PanelText.Languages`，并补充 [PanelTests](Assets/_Game/Editor/PanelTests.cs) 的语言映射用例。所有注册语言会自动参与资源、字形和格式校验。

### 多语言字体

`BlazeHUD` 供简中和英文使用。繁中、日文和韩文分别使用 `BlazeTC`、`BlazeJP`、`BlazeKR`，其他语言使用 `BlazeWorld`。每组含 500、700 两个字重，独立分数和计量数字仍使用 Blaze Digits。面板不包含文字，游戏无需联网获取字体。

重新生成新增的四组字体时，从 Google Fonts 仓库的 `ofl` 目录获取 Noto Sans、Noto Sans TC、Noto Sans JP 和 Noto Sans KR 的可变 TTF 文件，分别保存为 `NotoSans.ttf`、`NotoSansTC.ttf`、`NotoSansJP.ttf` 和 `NotoSansKR.ttf`。安装 Python fonttools 后，在 Unity 工程目录运行 `python3 Tools/build_locale_fonts.py <字体目录>`。保留 [Noto Sans 许可](Assets/StreamingAssets/NotoSans-OFL.txt) 及 [四个东亚字体共用的许可](Assets/StreamingAssets/NotoSansSC-OFL.txt)。该工具只处理新增字体，简中和英文共用的字体仍单独维护。

## 计分字体 Blaze Digits

![数字字样、局内新旧对比和氮气状态](Docs/Hud/BlazeDigits.png)

[首页、结算与倒数预览](Docs/Hud/BlazeDigits-Panels.jpg) 使用临时 macOS 构建和演示数值。正式游戏使用同一份 [BlazeDigits.ttf](Assets/_Game/Resources/BlazeDigits.ttf)。十个数字等宽，单位缩小，计分牌按实际文字宽度缩放字号。

[ClimbHud.cs](Assets/_Game/Gameplay/ClimbHud.cs) 中的 `Number` 只用于独立数值，支持数字、空格及 `m s % . / #`。倒计时小数点固定为 `.`。含翻译、玩家昵称或字母评级的文本继续用 `Label`。调整字形时，安装 Python 的 fonttools 后运行 `python3 Tools/build_blaze_digits.py`，再运行 HudFontTests 检查字符与等宽间距。

## 回归测试

简中和英文界面使用随包内置的 [Noto Sans SC](https://github.com/google/fonts/tree/main/ofl/notosanssc) 字体子集（[许可](Assets/StreamingAssets/NotoSansSC-OFL.txt)）。新增文案时检查新字是否包含在 `Assets/_Game/Resources` 下的 `BlazeHUD.ttf` 和 `BlazeHUDBold.ttf` 中。缺字时同步更新两份字体和 [HudFontTests](Assets/_Game/Editor/HudFontTests.cs) 的测试样本，在启用图形设备的 Unity 编辑器中运行 EditMode 测试。

弹索使用 [CordSpring](Assets/_Game/Core/CordSpring.cs) 在 120 Hz 模拟中计算压缩和回弹。[ElasticBandView](Assets/_Game/Gameplay/ElasticBandView.cs) 根据同一接触位置画出弯曲的带面。EditMode 的 CordSpringTests 覆盖短索、长索、偏心、落速、倾角、单次释放和重开。iOS 触感需在支持 Core Haptics 的设备上体验。

Unity Test Runner → EditMode → BlazeRush.Tests。覆盖[七笔练习和重试](Assets/_Game/Editor/PracticeTests.cs)、[勋章存档](Assets/_Game/Editor/CoinMedalTests.cs)、[符文顺序](Assets/_Game/Editor/RuneTests.cs)、[漩涡与回声](Assets/_Game/Editor/GravityVortexTests.cs)、分岔和风向、循环到 18,000 米、各阶段限长和追速、氮气锁定、跨年换周、失败保留最高点、24 关自动通关与中继点。使用理想输入验证可达性，实际玩家的操作难度仍需真机盲测。
