# S 游戏工程

## 第一张游戏地图

游戏从[开始菜单](Assets/_Game/Res/Scene/Arena/Arena_Scene_StartMenu.unity)启动。点击「开始游戏」，或在按钮选中时按 Enter 或空格，即可进入 [Map01](Assets/_Game/Res/Scene/Arena/Arena_Scene_Map01.unity)。直接在编辑器中运行 Map01 也会自动开局。地图沿用室外地图的地形、草场、树石和玩家出生点。击败重甲 Boss 获胜，玩家生命归零时失败。结算面板可以重开本局。

| 操作 | 输入 |
|---|---|
| 移动、环视、冲刺、跳跃 | WASD、鼠标、左 Shift、空格 |
| 第一人称／右肩第三人称切换 | V |
| 连射、装填 | 按住左键、R |
| 打开精英宝箱、使用升级台 | 靠近小地图标记的物件，按 F |
| 背包、暂停 | Tab、Esc；也可按住左 Alt 释放鼠标，点击右上角暂停 |
| 移动或交换配件 | 依次点击来源格、目标格 |
| 合成 | 依次点击两个同种同级配件，目标格升一级，最高三级 |
| 升级 | 拾取经验达到门槛后暂停，三选一。背包满时可整理或跳过 |

玩家初始生命 100，行走速度 3.0 米/秒，受击保护 0.25 秒。冲刺速度 4.35 米/秒，持续 0.55 秒，冷却 1.4 秒。跳高 1.3 米。初始经验吸取半径 1.65 米，晶体进入范围后飞向玩家，到身边再结算。升到下一级需要 `2L² + 5L + 8` 经验，等级上限 20。每只敌人的爆裂动画播放到 80% 时，原地生成一颗薄荷青露珠经验球，贴地轻浮，水珠随表面张力起伏。

精英或 Boss 成功出场后，环境用 3 秒转入夜景。最后一只精英死亡后恢复白天；击败 Boss 时，即使仍有精英存活，胜利画面也会渐变回白天。

### 宝箱与升级台

击败精英后，折函宝箱掉在精英所在位置。靠近按 F，开箱动画结束后获得 120 点额外经验，从五个不同配件中依次领取两件。整理背包后可以接着选择。开箱经验触发的升级在宝箱奖励领完后依次结算。Map01 的 Battle Session → World Rewards 可调宝箱经验，并通过 Elite Chest Pool 指定高稀有度候选配件。当前留空时从现有配件池抽取。

共鸣音叉升级台按战斗时间每 8–12 秒判定一次。失败后下一次成功率提高，约 70% 的刷新间隔落在 60–90 秒，最晚 120 秒。每次刷新优先在玩家附近寻找随机空地。小地图范围外有白色光柱指引；进入范围后光柱随水平距离逐渐淡出，在小地图半径的 20% 处消失。靠近后切换为特殊待机，按 F 可使用一次，获得一次三选一配件奖励。

### 刷怪参数

选中游戏场景的 **First Person Walker → Battle Session → Waves**。前 480 秒按已过时间在线性曲线上取值，数量取整。到达目标时间后沿用末段密度。威胁从 0 升至 100，新刷出的敌人生命最高 ×1.8、伤害最高 ×1.4。菜单、背包和升级选择会暂停计时。

| Inspector 字段 | 默认值 | 作用 |
|---|---:|---|
| Start Count / End Count | 2 / 9 | 开局、末段每波尝试生成的普通怪数量 |
| Start Cap / End Cap | 14 / 72 | 开局、末段场上普通怪存活上限，每波最多填满剩余名额 |
| Start Interval / End Interval | 2.4 / 1 秒 | 开局、末段两波之间的时间 |
| Ramp Seconds | 480 秒 | 从开局密度、威胁增长到末段值所用的游戏时间 |
| First Elite / Elite Interval | 240 / 90 秒 | 首只精英时间及后续间隔，默认在 4:00、5:30、7:00 入场 |
| Boss At | 480 秒 | 单次 Boss 入场时间，之后保持普通波次 |
| Near Radius / Far Radius | 12 / 21 米 | 以玩家为中心的刷怪环带；落点投到地形上，并检查边界、障碍和已占位置 |

普通怪的每波数量是目标值。存量已满或落点被挡时，实际刷出数可少于目标值。精英与 Boss 单独计数，找不到位置时后续帧继续尝试。默认 4 分钟时约为每波 6 只、上限 43、间隔 1.7 秒。

### 敌人与装备

6 种普通模型以 1.3 倍尺寸随机抽取，4 种精英以 1.8 倍尺寸随机抽取。两个池中，每个远程模型的抽取权重都是同池其他模型的一半。普通轮形怪 FinwheelSoft 和精英轮形怪 FinwheelFins 各发一枚黑色单体弹，攻击收势后随机向侧面移动 0.7–1.35 秒。BoulderSoft 接近玩家后蓄势自爆，命中距离 3.2 米。其余模型用基础近战；8 分钟 Boss 单独使用 BoulderPlated 和基础攻击。基础生命值为普通近战和远程怪 84、自爆怪 64、精英 145、Boss 1250。新刷出的敌人生命值随威胁最高升至基础值的 1.8 倍。普通怪掉 8 经验，精英掉 48 经验，玩家击杀普通怪时，每只独立有 0.5% 概率掉落心形软糖，精英必掉。软糖与经验球在爆裂动作播放到 80% 时分别出现。受伤时靠近可吸取软糖，恢复最大生命值的 50%，上限为满血。满血时软糖留在原地。敌人死亡时立即退出碰撞，在爆裂动作最后约 0.2 秒时掉落经验球。身体收缩后爆散，墨滴按体型在地面铺开，落定后约 2.86–3.86 秒内淡出。Boss 的死亡动作可在胜利界面继续播放。独立行走测试场景还可预览三段冲锋。

青瓷开局右手持[三孔笛枪](Assets/_Game/Res/Model/Prefabs/Battle_Prefab_ThreeHoleFlute.prefab)，两种视角均从笛身前端的 `Muzzle` 节点向准星目标发射。初始装备为标准弹，8 个装备格和 15 个背包格。扣动扳机按格序轮换已装备的子弹，我方弹体使用青瓷身体的暖象牙釉色，敌方弹体使用敌人身体的炭墨色。水滴形弹体沿飞行方向拉长，击中角色或场景时会沿接触面爆开并甩出同色液滴。六种衍生配件装备后作用于整把枪；同类数值按等级强度累加。合成等级 1、2、3 分别提供 1、1.5、2 倍基础强度。融合消耗来源并保留目标，装备区至少保留一个子弹配件。

| 子弹 | 基础伤害 | 速度（米/秒） | 击发间隔 |
|---|---:|---:|---:|
| 标准弹 | 18 | 64 | 0.15 秒 |
| 轻弹 | 12 | 82 | 0.09 秒 |
| 重弹 | 37 | 42 | 0.28 秒 |
| 针弹 | 23 | 110 | 0.18 秒 |

| 衍生 | 一级效果 |
|---|---|
| 增伤 | 伤害 +30% |
| 加速 | 弹速 +25% |
| 扩径 | 弹体和命中半径 +40% |
| 延程 | 射程 +35% |
| 扩容 | 弹匣容量 +10，基础 30 |
| 快装 | 装填速度 +35%，基础装填时间 1.5 秒 |

## 第一人称行走测试

打开 [行走测试场景](Assets/_Game/Res/Scene/Arena/Arena_Scene_WalkTest.unity)，点击 Play，聚焦 Game 视图即可操作。该场景供地图和动作验收。

出生点前方左侧是升级台，右侧是折函宝箱，靠近按 F 进入正式奖励流程。前方的精英靶可用于观察升级台冲击波的击退，也可击败以验收掉落宝箱。更远处的第二座升级台可用于观察白色引导光柱随距离淡出。按 F6 可重置整个验收场景，包括奖励、背包和精英靶。

| 操作 | 输入 |
|---|---|
| 前后左右行走 | WASD 或方向键 |
| 环视 | 移动鼠标 |
| 日景／夜景切换 | 1（含小键盘）或 N |
| 青绿麦地配色 | 2（含小键盘），再按一次返回之前的昼夜配色 |
| 上一把／下一把武器 | Q / E |
| 怪物行走／攻击动作预览 | F1 / F2 |
| 暂停／继续 | Esc |

场景从日景开始。N 键让地面、天空和场景障碍物同步渐变，再按一次可从当前颜色折返，行走速度和重力沿用 `PlayerDef`。玩家胶囊沿实际地形网格移动，并在边缘停下。

## 室外地面与天空

打开 `Assets/_Game/Res/Scene/Arena/Arena_Scene_Day.unity` 或同目录的 `Arena_Scene_Night.unity`，在 Game 视图看同一机位的日夜效果。地面白天为浅杏粉色（#D3A79F），夜间过渡到图 15 中较亮的紫色。白天天空、云带和山脊的调色取自图 16。

树与岩石共享障碍物材质。第一人称相机的水平位置是同心圆的中心，每件障碍物以自身落地点采样距离。白天使用图 16 的环境色。8 米内使用深玫粉（#D44A74），36 米外使用豆沙粉（#D47C83），中间平滑插值。夜间沿用同一距离范围，近处障碍物使用深紫色（#2B014B），远处障碍物使用中间紫色（#512174），地面使用三者中最亮的紫色（#822B86）。三组主色和背光色均取自图 15。地面、近景和远景的每种主色各配一个相近的背光色，由场景中唯一的方向光 Arena Sun 决定亮面与背光面。地面和草面共用树石投影缓存。每个投影纹素从 4 × 4 个子采样求出轮廓覆盖率，近景按屏幕像素细化边缘，远景按屏幕占用范围读取较低分辨率的缓存。阴影内部跟随投影物的主色，与本体同步响应相机距离和昼夜过渡。距离参数位于障碍物材质的 Near Radius 和 Far Radius。

活动区以地块中心为圆心，默认半径 104 米。选中 Ground，在 LandscapePlayArea 中调整 Radius，行走边界、地面灰线和草丛分布会一起更新。草丛按固定种子铺满圆内各方向，局部疏密随位置变化。灰线外默认再种植 16 米，最外侧 8 米逐渐变疏。可在 Ground 的 LandscapeGrassField 中调整 Outer Extension。每簇由四条零厚度圆头草片组成，根部贴地，朝向当前摄像机；草尖按世界坐标错开风摆相位。草根按所在坐标使用地表的受光色、背光色和树石投影色，并随地表一起过渡昼夜。草尖在同一对色阶内轻微变化。

四个树石模型含 UV 和材质槽，可编辑 Blender 源位于 `Assets/_Game/Res/Source/Blender~/Arena_Source_ObstacleKit.blend`。树干使用胶囊碰撞，岩石使用静态网格碰撞。三个场景共用 `Assets/_Game/Res/Model/Prefabs/Arena_Prefab_ObstacleGrove.prefab`。地形和障碍物布局由 `OutdoorLandscapeBuilder` 烘焙。

预览图位于 [日景](refs/Landscape/Arena_Render_Day.png) 和 [夜景](refs/Landscape/Arena_Render_Night.png)。从其他已保存的场景运行编辑器菜单 `S/Environment/Bake Ground and Sky Previews` 可重建两景、网格、材质及 PNG。

青绿麦地使用青绿色天空、黄绿色地平线和麦黄色近地，树石与投影沿用近深远浅的双色阶。

完整过渡默认用 3 秒游戏时间，随游戏暂停。组件的 `TargetIsNight` 记录昼夜目标，`TargetIsGreen` 记录是否选中青绿麦地。`NightBlend` 和 `GreenBlend` 分别表示画面中的夜色和青绿权重，二者均为 0 时为日景。阶段与 Boss 事件由宿主发出，核心规则无需引用 Unity。

## 青瓷玩家资产

青瓷的可编辑网格、蒙皮和动作保存在 [Creature_Rigs.blend](refs/Creatures/Ref21/Turnarounds/modle/Rigged/Creature_Rigs.blend)。Unity 使用 Generic 骨架，模型导入比例为 1，1 个 Unity 单位对应 1 米。象牙白身体和青绿色眼部使用[青瓷材质](Assets/_Game/Res/Material/Player/Battle_Material_Qingci.mat)与[颜色贴图](Assets/_Game/Res/Texture/Player/Battle_Texture_Qingci.png)。

| Blender 源 | Unity 资源 | 用途 |
|---|---|---|
| Qingci_Mesh、Qingci_Rig | [Battle_Model_Qingci.fbx](Assets/_Game/Res/Model/Player/Battle_Model_Qingci.fbx) | 玩家网格、骨架和掌端修形 |
| 青瓷双臂蒙皮与掌端修形 | [Battle_Model_QingciHands.asset](Assets/_Game/Res/Model/Player/Battle_Model_QingciHands.asset) | 第一人称手部，共用青瓷骨架、持握动画和分色材质 |
| Qingci &#124; Run Grip 1H | [Battle_Animation_QingciRunGrip1H.anim](Assets/_Game/Res/Animation/Player/Battle_Animation_QingciRunGrip1H.anim) | 右手持握跑步，24 FPS，0.75 秒循环 |
| Qingci &#124; Idle Grip 1H | [Battle_Animation_QingciIdleGrip1H.anim](Assets/_Game/Res/Animation/Player/Battle_Animation_QingciIdleGrip1H.anim) | 右手持握待机，24 FPS，3 秒循环 |

## 青瓷武器资产

六件武器共用[可编辑 Blender 场景](refs/Weapons/Qingci/Qingci_Weapon_Studies.blend)。花冠喇叭枪、双叉音枪、青籽短铳、三孔笛枪、垂舌铃和荚铃的资源名依次为 `FlowerHorn`、`TuningFork`、`SeedPistol`、`ThreeHoleFlute`、`ClapperBell` 和 `SeedPod`。

- [模型](Assets/_Game/Res/Model/Weapons) 使用 `Battle_Model_<资源名>.fbx`。根节点原点在右手握点，Unity 本地 +Z 指向前方，+Y 朝上。制作场景中每个长度单位按约 0.209 米入库，模型导入比例为 1。
- [动画](Assets/_Game/Res/Animation/Weapons) 使用 `Battle_Animation_<资源名>Fire.anim` 和 `Battle_Animation_<资源名>Reload.anim`。Fire 播放一次射击，时长 0.25 秒。Reload 播放一次换弹，时长 1.5 秒。两种片段均关闭循环，在对应模型根节点播放。
- 六件武器共用[青瓷武器材质](Assets/_Game/Res/Material/Weapons/Battle_Material_QingciWeaponGlaze.mat)与[釉色贴图](Assets/_Game/Res/Texture/Weapons/Battle_Texture_QingciWeaponGlaze.png)，沿用玩家的昼夜分色着色器。

行走测试场景用 Q / E 向前或向后切换武器，共享当前弹匣和装备配件。以下按 E 从默认三孔笛枪开始的顺序排列。表中数值按基础标准弹计算。

| 武器 | 弹药与命中表现 |
|---|---|
| 青籽短铳 | 抛射大水珠榴弹，全程受 1.35 倍场景重力加速。撞障碍物后保留 50% 的相对速度，撞敌人后保留 20%。落地时随机扬起高水冠、低矮宽幅水花或五瓣大水滴。最后一滴落地后，水迹摊开、停留并在原地收尽。基础伤害半径 4 米 |
| 双叉音枪 | 按住左键发射抖动的聚焦光束，优先锁定准星附近可见的敌人。锁定框占视口宽 17.5%、高 26%，目标出框或被遮挡时重新选取。锁定后光束落点在目标身上小范围游移，每次伤害脉冲在实际落点亮起火花并扩散双圈波纹。同一目标在 0.35 秒内连续受到命中，从第三次起造成 1.75 倍脉冲伤害。松手或换目标重置聚焦 |
| 花冠喇叭枪 | 三圈半透明波纹沿飞行方向前后错开，小环在前、大环在后，每环独立颤动，音波中心沿瞄准方向直线前进。标准弹基础速度为 8 米/秒，波面从原尺寸的 24% 起持续扩大，半径每秒增加 70 厘米，默认飞行 4 秒并逐渐淡出，射程配件按比例延长飞行时间。中心撞上地形或障碍物时消散，擦边时仅截去受阻部分。剩余波面最多命中五个不同敌人，每个敌人受击一次并产生回声涟漪 |
| 荚铃 | 五个壳孔轮流发射细小籽弹，标准弹间隔 0.045 秒，命中时调用普通水滴弹的泼溅和留痕，线性尺寸为普通效果的 60% |
| 垂舌铃（暂时停用） | 90° 扇形波向前扩张，范围内每个敌人受击一次，目标数量不限。命中后移动速度降低 50%，持续 2 秒 |
| 三孔笛枪 | 原有水滴弹，命中敌人播放液滴飞散，击中场景同时留下短暂泼痕 |

武器预制体的 `BattleHeldWeapon.round` 引用[弹种配置](Assets/_Game/Res/Data/Weapons)，其中保存发射形态、飞行网格、命中网格和数值倍率。荚铃的飞行网格沿用 `QuickSeed`。大水珠、落地水冠和飞散水滴的可编辑源见[榴弹落水模型](Assets/_Game/Res/Source/Blender~/Battle_Source_WaterLanding.blend)，其余乐器弹模型见[乐器弹源文件](Assets/_Game/Res/Source/Blender~/Battle_Source_InstrumentRounds.blend)。

## 通用接口表

| 用途 | 入口 | 接入约定 |
|---|---|---|
| 地图与开局 | `S.Battle.BattleSession` | 场景宿主持有地图、相机、模型与基础动作、三种材质、HUD 预制体。每次开局建立独立规则状态。Windows 使用 Direct3D 11，Game 视图与 Windows 包体默认 1920×1080。 |
| 玩家控制 | `LandscapeWalkTest.BindBattle`、`PlayerDef` | 共用室外碰撞与活动边界；游戏模式处理跑跳，输入由宿主状态授权。 |
| 时间、刷怪与威胁 | `SpawnRules`、`RunDirector.Tick`、`Pressure / WaveSize / Cap / Interval` | 输入游戏时间步长与普通存活数，输出普通波量、到期精英数及单次 Boss 事件。时间单位为秒。 |
| 基础 AI 与命中 | `BattleEnemy.Init / Hit`、`EnemySpec` | Roster 指定模型、普通或精英池、攻击类型、尺寸、朝向及归一化命中时点。每种模型绑定自己的 Death Burst。移动碰撞与受击共用静止网格长宽高 90% 的实体盒。密集的敌人沿地面分离，地形决定地面高度，Foldwing 在离地约 1.6–1.9 米处悬飞。死亡只结算一次，动画结束后可回收模型。 |
| 死亡泼墨 | `EnemyInkSplash.MeasureBody / Spawn` | 以完整模型尺寸缩放墨滴和落点范围。开局离屏预渲染。卫星墨滴沿抛物线命中地形或周边场景模型，排除敌人，附着后跟随接收表面并淡出。 |
| 玩家受伤、击杀与结算 | `BattleSession.DamagePlayer / EnemyDied / Restart` | 管理受击保护、掉落、胜败及重开。Boss 使用本次生成的身份判定。 |
| 发射与装填 | `GunRuntime.Tick / TryFire / StartReload / Refresh`、`BattleProjectile.Launch` | 核心输出单发伤害、速度、半径与射程；场景执行连续球形检测，地图挡弹，友军阵营过滤。装备变化后刷新弹容。 |
| 经验、升级和奖励 | `BattlePickup.Drop`、`BattleSession.Collect / Choose`、`RunState.AddXp / Roll / TakeReward` | 角色拾取后计经验；连升多级逐次选择；背包满时保留待领奖励。 |
| 背包与合成 | `RunState.At / Move`、`ItemFusion.CanMerge` | 0–7 为装备、8–22 为背包。统一处理移动、交换、合成和最后一枚已装备子弹保护。 |
| 战斗菜单 | `BattleMenus.Bind`、`BattleSession.OpenBag / Resume` | 暂停、升级、装备整理和结算时启用。 |
| 战斗 HUD 视图 | [Battle_Prefab_ArenaHud](Assets/_Game/Res/UI/Prefabs/Battle_Prefab_ArenaHud.prefab)、`S.Battle.UI.BattleHudView` | Map01 开局实例化并绑定玩家。计时器显示距 Boss 出场的剩余时间，右下三格对应前三个装备格。子弹造成伤害时，双弧外侧的四枚描边斜标内收淡出，连射交替强调两组对角线，击杀显示珊瑚红，敌人出生和死亡时同步小地图。用 `SetHealth / SetExperience / SetBoss / SetAmmo / SetTime` 更新数值，数字采用 Baloo 2 ExtraBold 800。道具槽使用 `SetSlot`，命中反馈使用 `ConfirmHit(bool lethal = false)`，小地图使用 `SetMapPlayer / AddMarker / RemoveMarker`。暂停通过 `PauseRequested` 通知宿主。素材位于 `Res/UI/ArenaHud/`。 |
| 环境与边界 | `LandscapeDayNight.SetNight`、`LandscapePlayArea.ClampPosition` | 地图支持昼夜调色及青绿麦地配色（`LandscapeDayNight.SetGreen`），角色与生成位置使用同一圆形边界。 |
| 草地与投影 | `LandscapeGrassField.PlantedArea / RegionArea`、`LandscapeShadowLight.RefreshCasters` | 查询种植面积；编辑树石布局后刷新投影缓存。 |
| 帧时间诊断 | `Tools → Battle Diagnostics`、`tools/battle-frame-trace/run.ps1` | 在当前对局录制 30 秒，或用独立播放器自动对照移动、射击、击杀和密集敌群。日志保存在 `Logs/BattleFrameTrace/`。[复测说明](tools/battle-frame-trace/README.md) |

## 沿用的制作约定

- **目录与命名**　游戏资源进入 `Assets/_Game/Res/<大类>/`。每个大类下最多一层子目录，预制体放在所属大类的 `Prefabs/`，例如 `Res/Model/Prefabs/`。模型、贴图和 UI 分别归类，UI 按页面整理，跨页面素材进 `Res/UI/Common/`。脚本放在 `Assets/_Game/Scripts/<职责>/`。新制作资产按「使用场景_资产类型_资产名称」命名，例如 `Battle_Model_Cloudling`。
- **3D 制作**　使用指定的 arjun988 Blender 工具集（`E:\Unity Development\.agents\skill\arjun988 blender`）。依次完成网格、UV 展开、材质制作；检查轮廓、变形部位拓扑、UV 接缝和材质分配。动画角色继续完成骨骼、蒙皮权重、骨骼动画和导出检查，以压缩、伸展与回弹做出 Q 弹感。保留可编辑源、导出件和入库映射。
- **2D 制作**　通过 APIMart 制作需要新绘的立绘、图标、界面美术，保留参考与生成记录。后续交付逐项登记用途、最终路径、关联接口和实机验收结果。
- **HUD 暂定风格**　参照粉色场景中的粗圆白字、红色生命条、青蓝经验条和彩色配件图标，默认拉丁字体使用 Baloo 2。
- **视觉方向**　以图 16 的暖杏天空和图 15 的紫色夜空为标尺；日景使用杏色地面和粉色树石，夜景使用较亮的紫色地面，树石由近处深紫过渡到远处中间紫。大面积环境控制明暗与饱和度，亮色集中在交互、命中和预警处。我方角色和子弹用白色，敌方用黑色，UI 用简洁纯色边框。下一轮模型制作先聚焦一个角色和一把武器。
- **已知 UI 问题**　部分图像的透明边缘、九宫切片拉伸有异常，目前仅登记。后续处理时按页面补记具体资源、目标显示尺寸及复现截图。

### 过程文件清理规则

- **制作期间**　将一次性导出件、验证工程和逐帧渲染放在本次任务专用的临时目录。验收失败时，保留复现问题所需的文件。
- **归档与验收**　新交付的 Blender 场景源文件按模型类型归入项目根目录的 `root/<模型类型>/`（如 `root/宝箱/`）。从归档位置重新打开源文件，核对外链贴图和库文件。涉及 Unity 导入时，从正式资源路径重新加载模型或预制体，检查网格、材质和动画绑定，实际播放本次交付的动作。
- **清理范围**　验收通过后，删除本次任务产生的临时工程、一次性脚本、重复导出件、逐帧截图和调试日志。保留可编辑源及其依赖、正式导入件、交付的概念图和最终预览，以及制作约定要求的参考和生成记录。
- **删除前后**　逐项核对待删路径及用途。清理 `Assets/` 内的临时资源前，检查序列化引用和按路径加载的代码。删除确认无依赖的临时资源时，一并删除其对应的 `.meta`。只清理本次任务专用的文件或子目录。清理后复查交付文件及引用，并在交付说明中写明归档位置和已清理的内容。

### 子弹与命中特效导入规则

**按弹种绑定命中效果。** 导入新弹种时，将飞行弹体和命中效果一并登记到该弹种。命中时按实际发出的那一发子弹选择效果。若有随机变种，从该弹种绑定的变种中抽取。不同弹种可以使用各自的表现方式。需要相同效果时，显式引用同一份资源。

发射时记录本发的弹种引用，普通飞行命中和枪口被遮挡时的即时命中都使用这份绑定。在 Map01 交替发射两种效果不同的子弹，检查切换装备后仍在飞行的子弹、以及对象池复用后的下一发，各自播放发射时绑定的效果。

#### 现有水滴弹的泼溅效果

以下网格、形态键、入射角和留痕时长仅适用于水滴弹的泼溅效果。三孔笛枪和当前敌方远程弹均显式引用 `Battle_Round_WaterDrop`。

- **源文件与网格**　沿用[子弹 Blender 源文件](Assets/_Game/Res/Source/Blender~/Battle_Source_InkProjectiles.blend)的比例和取色 UV。运行时网格放入 `Assets/_Game/Res/Model/Battle/`，命名为 `Battle_Model_<名称>.asset`。飞行弹体使用立体网格，本地 +Z 指向飞行前方。以 `ShotDrop` 为尺寸基准，运行时会按弹径缩放。
- **材质与动画**　弹体、飞散液滴和接触面泼痕均使用发射方材质。UV 对准角色贴图的身体色块，我方取青瓷身体白色，敌方取炭墨色。Shader 负责表面颜色与光照，命中动画由 `BattleImpactSplash` 驱动网格形态键。
- **命中网格**　液滴和泼痕分别导出，以接触点为原点，本地 +Y 沿表面外法线，方向性网格的 +Z 指向沿表面甩出的方向。每个网格内的形态键保持相同顶点顺序，导出法线，并让包围盒覆盖完整展开姿势。脚本按索引 0、1、2 播放，液滴依次为 `Crown → Spray → Disperse`，泼痕依次为 `Crown → Spray → Settle`。

在 `Battle_Round_WaterDrop` 弹种配置中绑定下列 Mesh。表中资源名省略了共同的 `Battle_Model_` 前缀和 `.asset` 后缀。

| 字段 | 当前网格 | 接入要求 |
|---|---|---|
| `flight` | `ShotDrop` | 双方共用弹体，分别从 `white` 和 `black` 取材质 |
| `sprayVariants` / `stainVariants` | 液滴 `EnemyHitSpray`、`Fountain`，泼痕 `Pool`、`Fork` | 两组各绑定至少一个有效的向四周展开的网格，运行时分别随机抽取 |
| `fanSpray` / `streakStain` | `Fan` / `Swipe` | 分别绑定朝 +Z 展开的扇形液滴和沿 +Z 拉长的泼痕，入射越斜，选中概率越高 |

**水滴弹验收**　在 Map01 用双方水滴弹正射地面，再从左右斜射同一面墙。正射时液滴围绕接触点散开，斜射时液滴和泼痕应沿弹道在表面上的投影偏移，左右换向时效果也随之换向。命中敌人只播放完整液滴泼溅（约 0.35 秒），地面和墙面保留泼痕至收尽（约 0.54 秒）。连续交替命中敌人和地面，检查对象池复用后的颜色、方向和留痕是否对应本次命中。

## 验证

日常修改只运行覆盖本次改动及其直接受影响行为的测试。新增或更新的回归用例应能单独运行，并在同一次修改中接入对应的全量测试入口。接入时核对用例已被收录即可。全量测试和性能测试仅在用户明确要求时运行。

`dotnet run --project tools/loadout-tests -c Release` 直接编译游戏使用的核心源码。覆盖时间轴、并发上限、升级与背包、合成、四种单体弹和六种衍生。Unity 场景验证另覆盖落点、碰撞、拾取、黑弹换位、自爆、精英与 Boss、胜败和重开。

HUD 字体、预制体和 Map01 运行时接入分别使用 `tools/test.ps1 -Suite HudFonts`、`-Suite ArenaHud` 和 `-Suite ArenaHudPlay`。这三项已纳入 `-Suite All`。
