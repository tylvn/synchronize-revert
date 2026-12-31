# 同步回调 · Synchronize Revert

[English](README.md) | 简体中文

《杀戮尖塔 2》故障机器人罕见技能牌 **「同步」(Synchronize)** 的回调模组。本模组**直接在原卡牌上修改**，不会生成新卡牌、不会禁用旧卡牌、不会改动卡牌 ID，因此存档、图鉴、统计与社区数据均可正常识别。玩家可以在模组设置中自由切换想要的历史回调版本，且切换后立即生效。

## 可选回调版本

| 设置值 | 对应版本 | 基础效果 | 升级效果 | 备注 |
| --- | --- | --- | --- | --- |
| `V0_110`（默认） | v0.110.0 Beta / 抢先体验初版 | 每有一种不同的充能球，本回合获得 **2** 点集中 | 每有一种不同的充能球，本回合获得 **3** 点集中 | 不消耗；即 v0.111.0 削弱前的版本 |
| `V0_104` | v0.104.0–v0.109.x Beta / v0.111.1 前主线 | 每有一种不同的充能球，本回合获得 **2** 点集中。**消耗** | 每有一种不同的充能球，本回合获得 **2** 点集中（升级移除消耗） | 升级只移除消耗，不增加数值 |
| `Vanilla` | v0.111.1+（当前游戏原版） | 每有一种不同的充能球，本回合获得 **1** 点集中 | 每有一种不同的充能球，本回合获得 **2** 点集中 | 不消耗；用于随时切回原版对比 |

所有 17 种游戏语言的卡面描述都通过原版动态变量 `{CalculationExtra:diff()}` 与关键词系统自动更新，无需覆盖任何本地化卡牌文本，也不会与其他本地化模组抢资源。

## 安装

- **Steam 创意工坊**：订阅「Synchronize Revert (同步回调)」后启用即可。
- **手动安装**：将 `SynchronizeRevert.dll`、`SynchronizeRevert.json`、`SynchronizeRevert.pck` 放入：
  `C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\SynchronizeRevert\`

最低游戏版本：`v0.115.0`。

## 设置方法

### 方式一：游戏内模组设置（已安装 BaseLib 时）

在主菜单 / 设置 → Mod Config 中找到 **Synchronize Revert**，通过 **「回调版本 / Callback version」** 下拉框选择版本即可。无需重启游戏，切换后立即生效。

### 方式二：配置文件（无框架依赖时）

编辑 `%AppData%\SlayTheSpire2\mod_configs\SynchronizeRevert.cfg`：

```json
{
  "CallbackVersion": "V0_110"
}
```

可选值：`V0_110`、`V0_104`、`Vanilla`（也兼容 `0` / `1` / `2` 以及 `v0.110`、`v0.104`、`Exhaust` 等写法）。保存后模组会自动检测文件变更并应用。

> 本模组**不强制依赖 BaseLib**：BaseLib 存在时自动注册设置菜单，不存在时照样独立运行并读取同一份配置文件。

## 兼容性设计

- **零框架依赖**：仅使用游戏自带的 `sts2.dll` 与 `0Harmony.dll`；BaseLib 集成通过运行时反射 + Reflection.Emit 实现，没有硬依赖。
- **不碰遗物系统**：完全不 patch 任何遗物模型、统计字段或存档结构，与 **StatTheRelics、RelicLedger、RelicTracker、StatsTheSpire** 等遗物数据统计类模组互不干扰。
- **独立 Harmony ID**：使用 `com.tylvn.sts2.SynchronizeRevert`，不与其他模组共享 Harmony 命名空间。
- **多层守卫**：在 `CanonicalVars`、`DynamicVars`、`OnUpgrade`、`UpgradeInternal`、`OnPlay`、`CanonicalKeywords`、`GetKeywordsWithSources` 共 7 层进行幂等校正；即使存档载入、升级或别的模组修改了动态变量，也能稳定恢复到所选版本。
- **保留他人改动**：修改 `CalculationExtra.BaseValue` 时保留附魔/钩子的增量；仅在 `V0_104` 回调版本下管理 `Exhaust` 关键词，绝不移除其他模组赋予的关键词。
- **不新增卡牌 ID**：原卡牌 ID、稀有度、耗能、类型与插画全部保持原样；已获得的「同步」会自动按所选版本生效。

## 从源码构建

需要 .NET 9 SDK 与本机《杀戮尖塔 2》安装目录：

```bash
dotnet build src/SynchronizeRevert/SynchronizeRevert.csproj -c Release -o release
python build/pack_pck.py
python build/make_images.py
```

将 `release/` 内的 `SynchronizeRevert.dll`、`.json`、`.pck` 复制到游戏的 `mods/SynchronizeRevert/` 目录即可。

## 许可

MIT License，详见 [LICENSE](LICENSE)。
