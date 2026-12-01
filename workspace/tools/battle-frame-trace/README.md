# 第一张地图帧时间诊断

## 记录正在玩的那一局

在 Unity 中进入 Map01 的 Play 模式，选择 **Tools → Battle Diagnostics → Record current Play session (30 seconds)**，按平常的方式移动和射击。录制结束后继续游戏。日志在项目的 `workspace/Logs/BattleFrameTrace/<时间>/manual/`。编辑器录制会保留当时的画质、同步设置、相机和刷怪逻辑。

## 运行可重复的对照

在 Unity 选择 **Tools → Battle Diagnostics → Build diagnostic player (Windows)**，然后在项目根目录运行以下命令。需要 Python 3 分析 CSV。

```powershell
powershell -ExecutionPolicy Bypass -File workspace/tools/battle-frame-trace/run.ps1
```

脚本依次启动独立的有画面 Windows 播放器。默认使用 1920×1080，关闭垂直同步和帧数上限。第二遍按相反顺序运行。可通过 PowerShell 参数指定游戏分辨率、输出目录和重复次数。下面的命令只比较保留和关闭泼墨的差别。

```powershell
& ./workspace/tools/battle-frame-trace/run.ps1 -Modes @('full','noInk') -Repeats 2 -Width 1920 -Height 1080
```

每轮控制测试预热 3 秒，然后进行四场 4.5 秒的交战。玩家以固定方向左右移动，沿用地图的角色控制器、武器冷却、弹体碰撞、敌人 AI 和击杀结算。每场使用相同阵形的四只普通近战敌人。记录涵盖第一次创建资源。每个模式使用独立进程，系统和显卡驱动的磁盘缓存可能跨进程保留。

| 模式 | 用途 |
|---|---|
| `asIs` | 按当前游戏代码创建模型并交战，检验发布版实际走到的死亡阶段。 |
| `move` | 地图中只做相同的移动。 |
| `miss` | 刷出同样的敌人，按武器射速向空中开火，保留弹体和存活敌人的开销。 |
| `full` | 命中和击杀，完整播放身体爆散、泼墨和经验掉落。模型按正式游戏的配置创建 Animator，诊断与正式包使用相同的死亡动画路径。 |
| `noInk` | 在完整击杀基础上仅跳过泼墨生成。 |
| `noFragments` | 继续采样死亡动画，保留泼墨，关闭碎片网格的渲染。 |
| `noXP` | 只跳过经验晶体的掉落。 |
| `noDeathFx` | 保留命中和经验，死亡后直接回收模型，同时跳过爆散与泼墨。 |
| `live` | 保留 Map01 的自然刷怪与游玩节奏，自动移动并向最近目标发射真实子弹，记录 35 秒。 |

另可指定 `crowd` 和 `crowdMiss` 对比密集敌群。两者从第 400 秒的刷怪强度开始，逐帧补入 48 个普通敌人，并继续自然刷怪。压力测试期间玩家免伤，前者自动瞄准，后者向空中开火。这两组是密集交战测试，单独统计。

可追加 `-HideHud` 临时隐藏 HUD，或用 `-GraphicsAPI D3D11`、`-GraphicsAPI D3D12` 指定本次播放器使用的图形接口。

自动化对照通过编译符号 `BATTLE_FRAME_TRACE` 加入诊断构建。普通玩家构建沿用项目的原始模型配置。

## 读日志

`frames.csv` 每行对应一次 Update 开始到下一次 Update 开始的墙钟时间。游戏逻辑和视觉事件归入发生的那一帧。采样期使用预分配内存，所有 CSV 在结束后写入。

- `wall_ms` 为该帧耗时，`fps` 为其倒数。300、400、100 FPS 分别约为 3.33、2.50、10.00 毫秒。
- `cycle=-1` 为预热。每个事件的 `_n` 是当帧调用次数，`_ms` 是主线程上该事件的累计耗时。Death 包含掉落，InkBuild 包含落点、网格、渲染器建立和首次变形。这些嵌套计时不能相加。
- `alive`、`dying` 是帧初数量，`kills` 是帧末累计击杀。`main_alloc_B` 为当前线程分配字节数，计数器未通过启动自检时写 -1。`gc0` 为运行时报告的回收次数变化。
- `engine.csv` 保存引擎主线程、渲染线程、等待显示及 GPU 时间。Unity 会延迟返回这些数据；`observed_at_frame` 是读取结果的帧号。支持 Windows QPC 对时的日志可按引擎帧起点匹配游戏事件。计数器无数据时保留空结果。
- `run.txt` 记录环境、分辨率、同步设置、计时器和完成状态。独立播放器还有 `player.log`，可核对动画是否实际执行。

可以重新分析一次运行或整个目录。

```powershell
python workspace/tools/battle-frame-trace/analyze.py workspace/Logs/BattleFrameTrace/<时间>
```

`summary.csv` 按模式和事件给出平均 FPS、帧时间中位数、P95、P99 和超过 10 毫秒的比例。平均 FPS 按总帧数除以总时间计算。`events.csv` 是各代码段的耗时。`checks.csv` 核对击杀、泼墨与缺失 Animator 日志条数。`slowest.csv` 保留每组最慢的 20 帧。`engine-summary.csv` 单独统计引擎耗时。`windows.csv` 给出每组连续 250 毫秒和 1 秒窗口的最低平均 FPS，便于区分一次尖峰与持续低帧。密集模式同时计时存活敌人 AI、移动、姿势采样、弹体更新和草地绘制提交。地面绘制提交的 CPU 计时不含 GPU 执行时间。同一个慢帧可以包含多种事件，仅凭时间重合无法判定因果。

## 追查主线程长帧

在 Unity 选择 **Tools → Battle Diagnostics → Build CPU profiler player (Windows)**。用下面的命令启动密集交战，程序从第 3 秒起保存约 8 秒的 Unity Profiler 原始记录。

```powershell
$out = Join-Path (Get-Location) ("workspace/Logs/BattleFrameTrace/profile-" + (Get-Date -Format yyyyMMdd-HHmmssfff))
& ./workspace/Logs/BattleFrameTrace/ProfilerPlayer/BattleFrame.exe -battleTrace crowd -traceDir "$out" -traceProfile -screen-fullscreen 0 -screen-width 1280 -screen-height 720
```

在 Profiler 中打开 `main-thread.raw` 可以展开调用树。选择 **Tools → Battle Diagnostics → Export slow CPU samples from raw capture** 可导出长于 8 毫秒的主线程帧，以及其中耗时至少 0.30 毫秒的采样项。CSV 中的 `game_frame` 是游戏逻辑帧号。Update 前发生的呈现等待会体现在上一个 Update 到本次 Update 的墙钟间隔中，核对时应同时看相邻两行。Profiler 采集会增加开销，比较常规 FPS 时使用普通诊断播放器的数据。
