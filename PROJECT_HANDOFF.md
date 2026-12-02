# EVOTURE — COMP4122 项目交接文档

> 给下一位接手的 agent / 新会话读。最后更新：2026-12-02 04:00（main `97f3f9d`）
> 目标：继续完成 A 的部分（战斗/技能/Boss/整合/报告/PPT），并配合 B、C 合并。

---

## 0. 一句话现状

Unity 2022.3.62f3c1 单场景原型，**战斗核心 + B 的流程/商店（含重抽）/暂停菜单/存档 + C 的主菜单/地图/商店/进化 UI + 沙漠场景美术/角色动画已全部合并进 main**，可直接 Play 完整一轮：主菜单 → 地图 → 战斗 → 商店 → Boss → 进化 → 结算 → 回主菜单。
剩余：武器/技能系统（3 武器 + 3 进化）、Boss 行为扩展、音效、报告与 PPT、预告片。

---

## 1. 路径与链接

| 项 | 值 |
|---|---|
| 本地工程 | `C:\Users\15302\Downloads\game design\COMP4122_GroupProject-main` |
| GitHub | https://github.com/RyanYiRun/COMP4122_GroupProject-main （public） |
| 当前 main | `97f3f9d Enlarge the shop and evolution panels by 20 percent` |
| Release v0.2 | https://github.com/RyanYiRun/COMP4122_GroupProject-main/releases/tag/v0.2 |
| exe 资源 | `COMP4122_Windows_v2.zip`（29.3 MB） |
| Unity 编辑器 | `D:\Unity\Editor\2022.3.62f3c1\Editor\Unity.exe` |
| Claude Code CLI | `C:\Users\15302\AppData\Roaming\npm\claude.cmd` |
| MCP for Unity | 包 `com.coplaydev.unity-mcp` 10.3.0，HTTP `127.0.0.1:8080/mcp` |
| Brotato 教程转录 | `C:\Users\15302\Desktop\brotato教程`（第 1–8 期 + power up card） |
| 工作区 | `C:\Users\15302\Documents\deepseek-harness\default-workspace`（截图、构建日志、deliverables） |

协作账号：`0oPerryo0`（B）、`TommyLuk0814`（C）已被加为 collaborator，可直接 push。

---

## 2. 分工（已定，不要改）

| 人 | 负责 |
|---|---|
| **A**（本会话） | 接口契约、主场景、战斗核心（移动/自动攻击/敌人/刷怪/金币）、Boss、整合打包、报告统稿、PPT |
| **B** | 运行状态机、节点地图、商店经济、进化数据、存档（`Assets/Scripts/Flow/`） |
| **C** | HUD、商店/进化 UI、地图 UI、美术、音效、预告片（`Assets/Scripts/UI/`、`Assets/Art/`、`Assets/Audio/`、`Assets/Prefabs/UI/`） |

协作规则：A 只写 `Assets/Scripts/Combat/` 与主场景；B 写 `Assets/Scripts/Flow/`；C 写 UI/美术/音频。
场景文件冲突最难合，谁要改场景先沟通；`.meta` 文件必须提交，不能删。

---

## 3. 当前能玩什么

流程：临时 IMGUI 地图选点 → 节点战斗（3 波）→ 商店（可点击购买）→ Boss → 进化（C 面板）→ 下一幕；含存档/解锁。

- 玩家：WASD、边界钳制、100 血、受击 0.5s 无敌帧、死亡冻结（`Time.timeScale = 0`）
- 魔杖：自动锁最近敌人，2 伤害 / 0.35s，池化投射物，击退
- 敌人：Grunt 3 血（红）/ Runner 1 血（橙）/ Brute 8 血（紫，Wave 2 起），每波 +33%，加权刷怪
- 刷怪：第一波间隔 0.95s，每波 -0.12s；从屏幕边缘外生成；对象池 240/300
- 金币：击杀掉落、磁吸拾取、`CoinWallet`；HUD 实时显示
- 软碰撞：敌人互相挤开 + 玩家撞怪有阻力（`EnemySeparation`）
- HUD：`RunHudSource` 聚合血/金币/波次，通过 C 的 `IRunHudEventSource` 绑定

---

## 4. 工程结构

```
Assets/
├─ Scenes/SampleScene.unity          A：主场景
├─ Scripts/
│  ├─ Combat/                        A：战斗与整合
│  │  ├─ PlayerController.cs         移动/边界/被推
│  │  ├─ PlayerHealth.cs             血量/无敌/死亡事件
│  │  ├─ Enemy.cs + EnemyStats       追击/接触伤害/击退/受击闪白
│  │  ├─ EnemySeparation.cs          软碰撞（敌人-敌人、敌人-玩家）
│  │  ├─ ComponentPool.cs            定容组件池（禁止运行时 Instantiate/Destroy）
│  │  ├─ AutoWeapon.cs               自动索敌/多弹/属性公开
│  │  ├─ Projectile.cs               池化投射物/距离命中
│  │  ├─ Coin.cs / CoinWallet.cs     掉落/磁吸/钱包
│  │  ├─ WaveDirector.cs             波次/刷怪/敌人表/金币/外部驱动钩子
│  │  ├─ RunHudSource.cs             IRunHudEventSource 实现
│  │  ├─ HudBinder.cs                绑定 C 的 HudPresenter
│  │  ├─ RunDeathHandler.cs          死亡冻结
│  │  └─ UiEventSystemBootstrap.cs   运行时修 EventSystem/按钮 Raycast（C 修好 prefab 后可删）
│  ├─ Flow/                          B：流程/数据
│  │  ├─ RunFlowController.cs        状态机/商店/进化/事件
│  │  ├─ NodeMap.cs                  分支地图生成
│  │  ├─ ShopEconomy.cs              商店刷新/价格/校验
│  │  ├─ FlowData.cs                 商品/进化/事件/成就数据
│  │  ├─ MetaSave.cs                 跨局存档
│  │  ├─ PlayerStats.cs              属性 modifier
│  │  ├─ RunMapContracts.cs          地图 UI 契约
│  │  └─ RunOverGui.cs               临时 IMGUI 结算界面
│  └─ UI/                            C：HUD/商店/进化面板
├─ Sprites/Combat/                   A：占位贴图（玩家/敌人/投射物/金币）
├─ Prefabs/Combat/                   A：Player/Enemy/Projectile/Coin prefab
├─ Prefabs/UI/                       C：Hud/Shop/Evolution prefab
├─ Art/、Audio/                      Kenney CC0 素材（C 负责替换/使用）
└─ TextMesh Pro/
```

`Assets/Scripts/Combat/Editor/CombatSceneSetup.cs`：菜单 `Tools > Combat > Build Prototype Scene`，可重建占位贴图、4 个 prefab、主场景。**会重置 Systems 上的战斗组件，运行前确认 B 的 RunFlow 对象还在场景里。**

---

## 5. 关键实现决策

### 5.1 战斗
- **不用 Rigidbody2D/Collider2D**：敌人 Transform 追击，平方距离判定；投射物也是距离命中。
- **对象池**：`ComponentPool<T>` 预热 + 固定容量，只做 `SetActive`，运行时不 Instantiate/Destroy。
- **敌人注册表**：`Enemy.Active` 静态列表，供武器索敌、投射物命中、分离系统使用。
- **数值**：`EnemyStats` 是普通 C# 类（非 ScriptableObject），避免三人合并资产冲突；刷怪表 `enemyTypes` 带 `minWave`/`spawnWeight`。
- **每波血量**：`WaveDirector` 里 `waveScale = 1 + (CurrentWave-1)*0.33`，再乘 B 传入的 `enemyHealthScale`。
- **HUD 契约**：A 实现 `IRunHudEventSource`（`RunHudSource`），发布完整 `HudSnapshot`；`HudBinder` 调 C 的 `HudPresenter.Bind`，并关掉 `UiPrefabPreviewHarness.previewOnPlay`。
- **死亡冻结**：`RunDeathHandler` 订阅 `PlayerHealth.Died` → 关输入 + `Time.timeScale = 0`；B 开新局时恢复。

### 5.2 流程（B）
- `RunFlowController` 实现 `IRunFlowUiEvents/IRunFlowUiCommands/IRunMapEvents/IRunMapCommands`；地图→节点→商店→地图→Boss→进化→下一幕，3 幕 × 6 行。
- 对 A 的钩子：`WaveDirector.ExternallyDriven/StartWave/SpawnExtra/ClearField/WaveEnded`、`Enemy.Spawn(healthScale)`、`Coin.CollectNow`、`AutoWeapon` 属性、`PlayerHealth.DamageTakenMultiplier/SetMaximumHealth`、`PlayerController.MoveSpeed`。
- 存档：`evoture_meta.json`（`Application.persistentDataPath`），原子写入，坏档 `.bak`。

### 5.3 UI 修复（重要）
C 的 UI prefab 有两个问题，导致商店/进化按钮点不动：
1. **所有 Graphic 的 `m_RaycastTarget` 都是 0**（38 个）；
2. **Hud/Shop/Evolution 三个 prefab 各自带一个 EventSystem + StandaloneInputModule**，场景里同时有 3 个。

A 的兜底：`UiEventSystemBootstrap`（挂在 Systems）在 Play 时禁用所有 prefab EventSystem、只保留一个运行时创建的，并重新打开每个 Button 的 `targetGraphic.raycastTarget`。日志：
```
[UI] Disabled 3 prefab EventSystem(s); keeping one runtime EventSystem.
[UI] Re-enabled raycastTarget on 6 button graphic(s).
```
**C 修好 prefab 后可以删除这个兜底。**

---

## 6. 用 Claude + MCP 操作 Unity 的工作流（重点）

原则：**代码/文件自己写；Unity 编辑器内部状态（场景、GameObject、组件、prefab、Console、构建）交给 Claude Code + MCP。**

### 6.1 环境
- Unity 必须处于打开状态（编辑器进程内跑 MCP 桥）。
- 桥监听 `127.0.0.1:8080/mcp`；检查：`netstat -ano | findstr ":8080"`。
- 在工程目录下执行 `claude mcp list`，应看到 `UnityMCP ... ✓ Connected`。
- 桥没起来：Unity 里 `Ctrl+Shift+M` 打开 MCP 窗口 → Start Server（这是人工步骤）。
- Claude 的模型是 DeepSeek（CC Switch 配置），但 MCP 工具可用。

### 6.2 标准调用
```powershell
cd "C:\Users\15302\Downloads\game design\COMP4122_GroupProject-main"
$prompt = @'
按顺序执行，不要修改代码或场景：
1) 调用 refresh_unity 刷新并等待编译，然后用 read_console 读 error，有错误原样返回并停止。
2) 用 execute_menu_item 执行菜单 Tools/Flow/Run Self-Check。
3) 等待 3 秒，read_console 读最近 50 条日志，原样返回。
4) 用简短中文回答结果。
'@
$out = claude -p $prompt --allowedTools "mcp__UnityMCP__*" --output-format json 2>&1
$json = ($out | Where-Object { $_ -match '^\{' } | Select-Object -Last 1) | ConvertFrom-Json
Write-Output $json.result
```

要点：
- **cwd 必须是工程目录**，否则 Claude 看不到 `UnityMCP`。
- `--allowedTools "mcp__UnityMCP__*"` 预授权；非交互模式没有弹窗。
- `--output-format json`，取最后一行 JSON 的 `result`；`is_error`/`permission_denials` 也检查。
- **提示词里尽量别用双引号**：PowerShell/cmd 传参时会把内容截断，Claude 只收到半句。用中文/无反引号写法。
- 菜单路径要写完整（如 `Tools/Flow/Run Self-Check`），Claude 有时会自行截断，提示里强调“完整、不要截断”。

### 6.3 常用任务模板
- 看 Console：`read_console`（`action=get`，`types=[error|warning|all]`，`count`）。
- 强制刷新/编译：`refresh_unity`。
- 执行菜单：`execute_menu_item`（`menu_path`）。
- 跑 C#：`execute_code`（`action=execute`，`code`，**代码必须 `return` 一个值**，否则报 `not all code paths return a value`）。
- Play/Stop：`manage_editor`（`action=play|stop|pause`）。
- 场景层级：`manage_scene`（`action=get_hierarchy`）。
- 组件/prefab：`manage_components`、`manage_prefabs`、`manage_gameobject`。
- 构建：`manage_build` 或 `BuildPipeline.BuildPlayer`（见 6.5）。

### 6.4 Play 模式的坑（重要）
进入 Play 会触发域重载，**MCP session 经常断**（`Unity session not ready / ping not answered`），Claude 的 Play 任务会挂住。

**2026-12-02 实测有效的做法（推荐先试这个）**：
1. 确保 `MCPForUnity.AutoStartOnLoad` 是 true（一次性的：往 EditorPrefs 写一次即可，之后每次域重载桥接都会自己重启）。检查方式：看 `HKCU\Software\Unity Technologies\Unity Editor 5.x` 下有没有 `MCPForUnity.AutoStartOnLoad_h*`。
2. Play 之后**先等 45 秒**再发第一条 `execute_code`，因为桥接进程（uv/python 的 `mcp-for-unity.exe`）要重新拉起；之后每 10 秒探一次会话，最多 5 次。这一轮完整跑通了「进 Play → 开局 → 选节点 → 生成 Boss → 打开商店 → 截图 → 退出」。
3. 如果桥接进程卡死（8080 还 LISTENING 但 `instance_count: 0`），杀掉占 8080 的 `python.exe`（`mcp-for-unity.exe`），再重启 Unity；Unity 起来后激活一下窗口，桥接会自己启动（日志会出现 `Server ready` / `Session connected`）。

其他兜底：
- 挂住后：`job_kill` 掉 Claude 进程，重启 Unity（杀进程再 `-projectPath` 启动）。
- 临时加 `Assets/Editor/McpBootstrap.cs`（`[InitializeOnLoad]`，里面 `EditorPrefs.SetBool("MCPForUnity.AutoStartOnLoad", true)`），重启 Unity 让它跑，用完删除。
- **不想碰 MCP 时**：用 batchmode + `-executeMethod` 跑协程自测（见 6.4.1），完全不经过编辑器 UI。
- 更稳的验证：直接看 `%LOCALAPPDATA%\Unity\Editor\Editor.log` 或构建后的 `Player.log`。

#### 6.4.1 batchmode 协程自测（不依赖 MCP）
1. 写一个 runtime 协程脚本（临时放在 `Assets/Scripts/Combat/`），`Start()` 里做断言，每条打印 `[VERIFY] PASS/FAIL`，最后 `EditorApplication.Exit(failures == 0 ? 0 : 1)`（用 `#if UNITY_EDITOR` 包住）。
2. 写一个 editor 入口（临时 `Assets/Editor/XxxEntry.cs`）：`Run()` 写 `SessionState` 标记 + `EditorApplication.isPlaying = true`；用 `[InitializeOnLoadMethod]` 在**每次域重载后**重新订阅 `playModeStateChanged`，进入 Play 后再创建协程对象（域重载会清掉静态委托，这是关键坑）。
3. 跑：`Unity.exe -batchmode -projectPath <proj> -executeMethod XxxEntry.Run -logFile <log>`（**不要加 `-quit`**，由脚本自己 Exit），然后 `Select-String "\[VERIFY\]"` 看结果。
4. 用完删除两个临时文件。测试程序集（asmdef）引用不到 `Assembly-CSharp`，所以不要走 Unity Test Framework 那条路。

### 6.5 构建 exe（batchmode，推荐）
1. 写临时 `Assets/Editor/BuildWindows.cs`：
```csharp
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class BuildWindows {
  public static void Build() {
    var options = new BuildPlayerOptions {
      scenes = new[] { "Assets/Scenes/SampleScene.unity" },
      locationPathName = "Builds/Windows/COMP4122.exe",
      target = BuildTarget.StandaloneWindows64
    };
    var report = BuildPipeline.BuildPlayer(options);
    Debug.Log($"[Build] result={report.summary.result} size={report.summary.totalSize}");
  }
}
```
2. **关掉 Unity**（先 `Ctrl+S` 保存场景），然后：
```powershell
$unity = 'D:\Unity\Editor\2022.3.62f3c1\Editor\Unity.exe'
$proj = 'C:\Users\15302\Downloads\game design\COMP4122_GroupProject-main'
$log = 'C:\Users\15302\Documents\deepseek-harness\default-workspace\unity_build.log'
$argline = '-batchmode -nographics -quit -projectPath "' + $proj + '" -executeMethod BuildWindows.Build -logFile "' + $log + '"'
$p = Start-Process -FilePath $unity -ArgumentList $argline -PassThru -Wait
"EXIT=" + $p.ExitCode
```
3. 看日志 `[Build] result=Succeeded`；**exe 启动器时间戳可能不变，但 `COMP4122_Data/level0` 会是新时间**，以 Data 为准。
4. 删除 `BuildWindows.cs` 和 `.meta`，重新打开 Unity。

### 6.6 截图/验证
- 编辑器 Play 内截图：`ScreenCapture.CaptureScreenshot("Screenshots/xxx.png")`（execute_code）。
- 独立 exe 截图：工作区 `capture_printwindow.py`（PrintWindow，DPI-aware，能抓被遮挡的窗口）；`capture_full.py` 截全屏。
- 玩家移动量化：`measure_player.py`（按蓝色像素算质心）。

---

## 7. 已知问题与下一步

| 优先级 | 事项 | 负责人 |
|---|---|---|
| 高 | 武器/技能系统：三把武器都做了（魔杖 + 环绕刀刃 + 冲击波），还缺 3 条"改机制"的进化（穿透 / 4 刀 / 二次共振） | A |
| 高 | Boss 行为扩展：现在只有追击 + 接触伤害 + 世界空间血条，缺阶段/远程/召唤 | A |
| 中 | 音效 3–5 个（受击/击杀/拾取/按钮）：C 说来不及，可能需要 A 从 Kenney CC0 包里补 | A |
| 中 | 商店刷新权重/保底：每店 4 件纯随机，满血还刷纯回血；改为加权（伤害/攻速/生命/减伤高）、每店至少 1 个进攻属性、满血过滤纯回血 | B |
| 中 | 主菜单 Upgrade / Codex / Settings 三个按钮可点但无反应；Settings 至少要有 Esc 退出 + 音量 | C |
| 低 | 报告（ACM 3–5 页）+ PPT（15 分钟） | A |
| 低 | 预告片 1–2 分钟（12/2 22:00） | C |
| 低 | 出最终包前删掉场景里残留的 `Projectiles/Projectile(Clone)`（运行时对象被保存进了场景） | A |

**技能设计建议（A 可执行）**：魔杖（穿透进化）、环绕刀刃（4 刀进化）、冲击波（二次共振进化）；进化改机制不改纯数值。

已完成（2026-12-02）：B 的暂停菜单/商店重抽、C 的主菜单/地图/商店/进化 UI、沙漠场景美术、角色/敌人/Boss 精灵与 Idle/Walk 动画、Boss 血条、程序化挤压动画、Boss 血量与受击反馈、按行递增的关卡时长。

---

## 8. 常见坑

1. **PowerShell 5.1**：`Invoke-WebRequest` 没有 `-SkipHttpErrorCheck`，用 try/catch 读 `$_.Exception.Response`；GitHub API 中文要用 UTF-8 字节（`[Text.Encoding]::UTF8.GetBytes($json)`），否则变 `??`。
2. `Compress-Archive` 在本机缺程序集，打 zip 用 `tar -a -c -f out.zip *`。
3. 文件工具要求“先读后写”；如果文件被 PowerShell 改过，需要重新 read 再 edit。
4. `.meta` 必须提交；`Library/`、`Builds/`、`Screenshots/` 已 gitignore。
5. 不要动 C 的 `Assets/Scripts/UI/` 代码和 `Assets/Art`、`Assets/Audio`；不要改 B 的 Flow 逻辑（除非协调）。
6. 场景冲突：A 的 `SampleScene` 是共享文件，改动前先 `git pull`，改完立即提交。
7. MCP 在 Play 模式容易断，见 6.4。
8. GitHub 凭据缓存在 Git Credential Manager，当前账号 `RyanYiRun`；旧账号 `1530212852-stack` 的仓库已弃用。

---

## 9. 关键文件索引

- 战斗：`Assets/Scripts/Combat/PlayerController.cs`、`PlayerHealth.cs`、`Enemy.cs`、`EnemySeparation.cs`、`ComponentPool.cs`、`AutoWeapon.cs`、`Projectile.cs`、`Coin.cs`、`WaveDirector.cs`、`RunHudSource.cs`、`HudBinder.cs`、`RunDeathHandler.cs`、`UiEventSystemBootstrap.cs`
- 流程：`Assets/Scripts/Flow/RunFlowController.cs`、`NodeMap.cs`、`ShopEconomy.cs`、`FlowData.cs`、`MetaSave.cs`、`RunMapContracts.cs`、`RunOverGui.cs`
- UI：`Assets/Scripts/UI/RunUiContracts.cs`、`HudPresenter.cs`、`ShopPanelPresenter.cs`、`EvolutionPanelPresenter.cs`
- 场景/预制体：`Assets/Scenes/SampleScene.unity`、`Assets/Prefabs/Combat/*`、`Assets/Prefabs/UI/*`
- 工具：`Assets/Scripts/Combat/Editor/CombatSceneSetup.cs`
- 文档：`README.md`、`CHANGELOG.md`、本文件

---

## 10. 新会话开场建议

```
读 PROJECT_HANDOFF.md 和 README.md，先只读：
1) 确认 Unity 2022.3.62f3c1 已打开、8080 在监听、claude mcp list 里 UnityMCP 已连接；
2) git pull，确认 main 干净；
3) 用 Claude 跑 Tools > Flow > Run Self-Check 并读 Console；
4) 再开始改动，一次一个可验证的小步。
Unity 内部操作交给 Claude（cwd 必须是工程目录，--allowedTools "mcp__UnityMCP__*"），
Play 模式会断 MCP，验证尽量短或看 Editor.log/Player.log。
```

---

## 11. 交接检查清单

- [ ] Unity 打开的是 `COMP4122_GroupProject-main`，场景 `SampleScene`
- [ ] `netstat` 有 8080；`claude mcp list` 显示 UnityMCP Connected
- [ ] `git status` 干净，main 与 origin 同步（`97f3f9d`）
- [ ] `Tools > Flow > Run Self-Check` 通过
- [ ] v0.2 Release 可下载，exe 能启动到路线地图

---

## 12. 2026-12-02 夜间改动（A，main `f639559` + `97f3f9d`）

一夜之间合并了 B 的 PR #4（Esc 暂停菜单 + 设置 + 本局统计）、PR #5（商店重抽接真逻辑）和 C 的 PR #6（沙漠场景、角色/敌人/Boss 精灵与 Idle/Walk 动画、UI 打磨），修了 C 报的"打 Boss 不掉血"，并补了程序化动画。

**Boss 不掉血的真实原因**（不是命中判定坏了）：
- `BossStats.maxHealth = 1000`，`SpawnExtra` 再乘以幕的敌人血量系数（第一幕 0.5）→ 实际 500 血；
- 基础魔杖 2 伤害 / 0.35s ≈ 5.7 DPS → 第一幕 Boss 要打 88 秒、第三幕约 190 秒；
- 世界空间血条只有两三个世界单位宽，每发只掉不到 1 像素 → 看起来"完全不掉血"。
- 修复：`RunFlowController.BossStats()` 改成按幕给有效血量 260 / 400 / 540（第一幕约 46 秒基础输出），并把血条在受击 0.08s 内闪白，配合原有的受击闪红。

**新增程序化动画** `Assets/Scripts/Combat/CharacterBob.cs`：
- 按教程第一期的挤压/拉伸思路：静止时呼吸（±3%），移动时上下弹动（±9%），由 transform 位移驱动，不碰 Animator 的精灵帧；
- 由 `PlayerController.Awake` / `Enemy.Awake` 在运行时挂上（`TryGetComponent` 保证不重复），所以 `Tools > Combat > Build Prototype Scene` 重建 prefab 也不会丢；
- Boss 保持静止姿态（世界空间血条是它的子物体，跟着挤压会变形）。

**关卡时长**：`WaveDirector` 从固定 60s 改成 `firstWaveDuration=30` + `waveDurationGrowth=15`（封顶 120s）→ 第 1–6 行分别是 30/45/60/75/90/105 秒；场景里也写了这三个值，方便调。

**UI 尺寸**：商店和进化面板的 CanvasScaler 参考分辨率 1920×1080 → 1600×900（整体放大 20%），布局未动。

**验证方式**（MCP 进 Play 会断，见 6.4）：batchmode + 协程自测跑了 16 项全过——波次 30/45/60/75/90/105、封顶 120、Boss 出生 260 血、投射物命中 260→258→256、CharacterBob 缩放幅度 0.020、第一幕 Boss 预算 260 血 ≈ 46 秒；另外通过 MCP 进 Play 实机截图确认了战斗、Boss 血条和商店面板。

**第二武器：环绕刀刃**（`Assets/Scripts/Combat/OrbitalBlades.cs`）
- 2 片刀刃绕玩家旋转（半径 1.15、200°/s），接触伤害 1 点、每个敌人 0.8s 冷却、击退 2；
- 刀刃挂在**独立的根物体**上，不跟着角色走（否则 CharacterBob 的挤压会把轨道和刀身压变形）；
- 第 1 幕锁定，`RunFlowController.StartAct` 在 `Act >= 2` 时解锁——这样已经调好的第一幕 Boss 手感不受影响，第二幕开始多一层输出；
- 贴图是运行时程序生成的白色菱形（PPU 设成 20，1 单位 = 1 世界单位），C 之后可以直接换成正式美术；
- 批测 6 项全过：默认锁定 / 锁定时不掉血 / 解锁后掉血 / 玩家冻结时停止 / 波次回归。

**第三武器：冲击波**（`Assets/Scripts/Combat/ShockwaveWeapon.cs`）
- 每 3.5 秒从玩家脚下扩散一圈冲击波（半径到 3.6、速度 9 单位/秒），经过的敌人受 3 点伤害 + 5 点击退；
- 只有一个复用的环形物体，每轮脉冲清空命中去重表，运行时不产生任何 Instantiate/Destroy；
- 第 3 幕解锁（`RunFlowController.StartAct` 里 `Act >= 3`），第 1、2 幕的数值不受影响；
- 环形贴图同样程序生成（PPU 64 → 1 单位直径），批测 5 项全过；实机截图确认橙色环渲染正常。

> 注意：环绕刀刃和冲击波已经在第 13 节里**取消自动挂载**（A 反馈"第二层第三层不要自动给的武器"），两个类文件仍保留，以后可以接到商店或进化上。

---

## 13. 2026-12-02 白天改动（A，main `2df68d8`）

**数值：按"打几发"重排**（这是本轮最重要的一条，群里调数值请以这里为准）
- 魔杖：伤害 2、间隔 **0.4s**（`AutoWeapon.fireInterval`，prefab 与代码默认值同改）、射程不变；
- 普通怪 grunt 4 血 → 第一幕第 1 波 **1 发**、第 2–4 波 **2 发**、第 5 波起 **3 发**；
- runner 1.9 血 → 前 4 波 **1 发**、第 5 波起 **2 发**；
- 敌人血量 = 原型血量 × 幕系数（第一幕 0.5）× 波次系数（1 + 0.33×(波-1)），所以上面的发数只在第一幕成立，后面幕会更肉；
- 刷怪：基础间隔 1.8s，一次按种类成群出（普通 2 / runner 3 / 精英 1），并随波次从 1 只涨到该上限；
- 波次时长 30 / +10 / 封顶 60（`firstWaveDuration`、`waveDurationGrowth`、`maxWaveDuration`）；
- 商店去掉了唯一的回血道具，价格改成按价值排序（Heart Charm +20 上限 70、Iron Skin 60、Twin Rune 90 等），扇形散布 12° → 7°。

**Boss 技能**（`Assets/Scripts/Combat/BossController.cs`）
- 跳砸：地面先出脉动的红色圆盘预警 0.7s，Boss 跳向落点，落地冲击环半径 2.6 扩散，经过玩家扣 10；
- 冲锋：压扁 + 红闪前摇，高速冲撞，命中 12；
- 由于场地小，最终改成**固定交替**使用，不再按距离挑；
- 冲锋路上会把普通小怪推开，且 `EnemySeparation` 跳过 Boss（Boss 位移优先级最高）；
- 技能中途死亡时红圈/冲击环由 `Enemy.OnDisable` 收起（之前会留在场上）。

**精英：西瓜虫**（`ChargeSkill.cs` + `pillbug_*.png`）
- 造型用外部 AI 生成的 4 姿势图，处理流程：抠掉画上去的棋盘格背景 → 去 JPEG 噪点 → 每帧缩进 24×24（左右居中、脚底对齐）→ 外圈补 1px 白色贴纸边 → 调色板量化到 6 色；导入 24 PPU / Point；
- 走路：2 帧循环 + `CharacterBob` 挤压（`EnemyStats.walkBounce = 0.18`，普通怪 0.09）；
- 冲锋：首次 0.5s 起手，冷却 1.5s + 随机 0~0.8s；蓄力 0.8s 内走完 4 个姿势（走 A → 走 B → 半蜷 → 全蜷），冲撞 16 单位/秒 × 0.45s = **7.2 单位**，命中 10；
- 精英关三只分别从**四个角里的三个**生成（每次随机空一个角），给 **80 金币**开局赏金。

**地图保底**（`NodeMap.NormalizeTypes`）
- 每幕至少 1 个精英、至少 1 个事件；精英最多 2 个/幕、最多 1 个/行；
- 用 2000 次随机生成验证：0 张缺精英、0 张缺事件。

**场景清理**
- 删掉了场景里 64 个被 Play 会话存进去的 `Projectile(Clone)`（会跟着场景加载、也会打进包）。删完核对：Tilemap 瓦片数 240 未变、对象数 87→22 正好等于删除量。

**验证方式更新**：不用再反复开关 Unity。直接用 Unity 自带的 Roslyn 离线编译 `Assets/Scripts` 就能查语法错误：

```powershell
dotnet "D:\Unity\Editor\2022.3.62f3c1\Editor\Data\DotNetSdkRoslyn\csc.dll" `
  -nologo -nostdlib -target:library -unsafe -out:$env:TEMP\check.dll `
  -r:"<Unity 安装>\Editor\Data\MonoBleedingEdge\lib\mono\4.7.1-api\mscorlib.dll" ... `
  (Get-ChildItem Assets\Scripts -Recurse -Filter *.cs | ? { $_.FullName -notmatch "\\Editor\\" })
```

`NodeMap.cs` 这类纯逻辑文件还可以单独编成 exe 跑批量验证（见第 13 节地图保底）。
