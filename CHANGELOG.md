# Changelog

## v0.2 — 流程 + 商店 (2026-12-01)

### 新增
- 合并 B 的 Part B：流程状态机、分支节点地图、商店经济、进化树、跨局存档
- 地图选点（临时 IMGUI）→ 节点战斗（3 波）→ 商店 → Boss → 进化 → 下一幕
- 存档：`evoture_meta.json`（原子写入，坏档自动备份并重置）

### 战斗改动
- 敌人血量改为小数值：Grunt 3 / Runner 1 / Brute 8（紫色），每波 +33%
- 魔杖伤害 2、间隔 0.35s，商店属性升级开始有实际收益
- 第一波刷怪间隔 0.95s，每波 -0.12s（之前 0.38s 太快）

### 修复
- 商店/进化按钮点不动：场景缺少可用 EventSystem；UI prefab 的 38 个 Graphic 全部关闭了 Raycast Target；Hud/Shop/Evolution 各带一个 EventSystem
  - 运行时兜底：禁用重复 EventSystem，只保留一个；重新开启 6 个按钮的 Raycast Target
- 玩家死亡时冻结游戏（Time.timeScale = 0）

### 已知问题
- 商店刷新权重/保底未做（B）
- 地图 UI 仍是临时 IMGUI，正式版待 C
- 角色/敌人动画、音效未接（C）

## v0.1 — 战斗切片 (2026-11-30)

- WASD 移动、边界钳制、自动魔杖、3 种敌人、3 波刷怪、金币掉落/拾取
- HUD 通过 `IRunHudEventSource` 接真实数据；敌人/投射物/金币全部对象池
- 软碰撞/推挤、死亡冻结
