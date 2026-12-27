# 赤焰冲顶 · 火燕

[设计稿](../03_Kane_FireSwallow_Concept.png) · [Unity 渲染](../04_Kane_Unity.png) · [转身与动作视频](../05_Kane_Motion.mp4) · [带动作的 GLB](../06_Kane_FireSwallow.glb)

主场景已绑定 [KaneFireSwallow](../../BlazeRushUnity/Assets/_Game/Resources/KaneFireSwallow.prefab)。根节点位于骨盆附近，局部坐标 Y 向上，面朝负 Z。共 30 根骨骼、23,512 个顶点、46,254 个三角面，单个 SkinnedMeshRenderer，每个顶点最多两个骨骼权重。凯恩和弥音共用移动端着色器，各有独立的材质和面部贴图。服装、头发与护目镜使用顶点色及烘焙环境遮蔽。背部双翼在待机时缩入罗盘。围巾每一条有六个独立关节。

## 模型近景

[发型正面对照](../10_Kane_Hair_Comparison.png) · [发型侧前方对照](../10_Kane_Hair_ThreeQuarter.png) · [选角近景](../08_Kane_Selection.png) · [全身](../08_Kane_Selection_Full.png) · [首页](../09_Kane_Home.png)

正面对照从左到右为原始设定、旧模型、新模型，侧前方为左旧右新。主发束沿两条独立的曲线收窄，发尖向右回钩。调整 `sculpt.py` 内的 `sweep` 控制点可以分别改变正面轮廓、前后位置和发束厚度。

[上一轮面部正面对照](../07_Kane_Reference.png) · [面部侧前方对照](../07_Kane_ThreeQuarter.png)

眉眼、鼻贴与笑容来自设定图的正面，映射到眼窝、鼻梁、嘴角和下颌曲面。UV0 的前两维为贴图坐标，第三维控制贴图在额头与脸颊边缘的过渡。游戏仅打包 128 × 128 的面部贴图及其多级渐远纹理。选角和首页截图来自本机 Unity 独立播放器，使用 iPhone 默认画质档位。

## 查看和调整动作

在 Unity 打开主场景并按 Play 可以测试实战。选择[动作目录](../../BlazeRushUnity/Assets/_Game/FireSwallowClips)中的片段，使用 KaneFireSwallow 作为预览模型。视频包含慢放，便于观察转身与落脚。

| 片段 | 触发与动作 |
| --- | --- |
| Showcase | 首页展示，提膝、摆臂和围巾摆动 |
| Ascend / Fall | 上升蹬腿，下降时展开双臂并错开脚掌 |
| Backflip | 普通接弹后收膝翻转 |
| SpinKick | 完美接弹后转身踢腿 |
| WallLeft / WallRight | 左右墙分别蹬出，随后切回空中姿势 |
| JetWings | 三连或氮气冲刺时展开双翼 |

[KaneRunnerView](../../BlazeRushUnity/Assets/_Game/Gameplay/KaneRunnerView.cs) 把事件和实时速度传给 [FireSwallowMotion](../../BlazeRushUnity/Assets/_Game/Gameplay/FireSwallowMotion.cs)。游戏按帧计算各关节的旋转，暂停冻结动作，重开清除之前的旋转和展翼。编辑器中的 8 个 .anim 片段是按 60 Hz 采样的独立副本，编辑这些副本不会改变实战动作。需要调整实战时修改 FireSwallowMotion 中的姿势和时间参数。GLB 保留骨骼、面部贴图、顶点色及同一组动作，通用查看器的光照与 Unity 发光效果会有差异。

## 再生成

1. 在临时 Unity 6 工程副本中操作。将本目录中的 .cs 文件复制到副本的 Assets/_Game/Editor，保留项目原有的角色代码与着色器。将上级目录中的 `03_Kane_FireSwallow_Concept.png` 复制为临时工程根目录下的 `KaneConcept.png`，保持原始尺寸 1536 × 1024。模型生成需要 Python 3 和 NumPy，导出 GLB 还需要 Pillow。
2. 执行 `python3 sculpt.py <临时Unity工程根目录>` 生成 fire.bin。Unity 在该工程中执行 `Studio.Preview`，生成或更新网格、面部贴图、材质和预制体，并在工程上一级输出 KaneFace.png、motion.bin 和 frames 目录。只导出动作采样时使用 `Studio.Action`。渲染预览需要图形设备。
3. Unity 执行 `BakeClips.Bake`，在 Assets/_Game/FireSwallowClips 下生成并逐帧校验动作。执行 `python3 export_glb.py <包含motion.bin和KaneFace.png的目录> <输出文件.glb>` 生成通用模型。
4. 将检查通过的资产与对应 .meta 一起复制回主项目，保留原 GUID。若修改了根对象标识，请复核主场景上的引用。
