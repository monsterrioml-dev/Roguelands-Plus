# Roguelands-Plus

> **《Roguelands》社区增强整合包** — 无损全中文汉化 + 现代化体验修复（像素地形雷达、怪物血条、背包/仓库一键整理、徽章一键熔铸、合成属性预览、装备品级流光、Boss 无阻塞警报等）

[![License: MITNC-1.0](https://img.shields.io/badge/License-MITNC--1.0%20(No%20Claude)-red.svg)](LICENSE)
[![BepInEx 5 x86](https://img.shields.io/badge/BepInEx-5.4.x%20(x86)-green.svg)](https://github.com/BepInEx/BepInEx/releases)
[![Unity 5.5.1](https://img.shields.io/badge/Unity-5.5.1f1%20Mono-lightgrey.svg)](#)

《Roguelands》是一款玩法极其上头的像素科幻动作 RPG，但因为停更较早，留下了许多影响手感的历史遗留问题（无中文、仓库无排序、合成不看属性、徽章熔炉手点到手酸、野外 Boss 弹窗打断战斗等）。**Roguelands-Plus** 基于 **BepInEx 5 (x86)** 以完全无损外挂插件的形式，一站式补全这些问题，不修改任何游戏原版文件，不影响存档与 Steam 校验。

---

## 核心功能一览

### 1. 全中文汉化引擎 (`RoguelandsZH`)
- **显示层无损拦截**：仅在 `TextMesh` 显示层替换中文，绝不干扰底层物品匹配、合成配方、存档与联机。
- **动态中文字体接管**：自动调用 Windows 系统字体（默认微软雅黑 `Microsoft YaHei`）替换原版仅含 95 字符的静态 ASCII 位图字体，等比缩放并保留原版配色与阴影。
- **统一全词表（1,850+ 词条）**：覆盖全部装备、武器、道具、描述、战斗芯片、种族/制服/强化插件、NPC 对话、剧情与菜单；内置动态正则引擎处理 `+300 武器经验`、`敏捷+1`、`挑战等级 X` 等拼接文本。
- **游戏内热重载**：修改 `translations.txt` 后按 **`F10`** 立即生效，无需重启。

### 2. 实用功能合集 (`RoguelandsQoL`)
- **游戏内中文可视化设置菜单（默认 `F6`）**：可拖动科幻暗色面板，所有功能独立开关、滑块实时调节、支持**游戏内直接点击重绑所有快捷键**，自动保存配置。
- **右上角像素风实时地形雷达图（`M` 开关 / `N` 切换全图与迷雾）**：
  - 真实光栅化迷宫地形与平台轮廓，随 8 大星球生态区自动切换主题配色。
  - 全分类区分标识：地面敌人(红)、飞行怪(蓝)、Boss(洋红脉冲)、植物/树木(绿)、矿石(青)、虫穴(黄)、宝箱/金宝箱(金)、任务目标、NPC、掉落物、起点/终点传送门，附带雷达扫描特效与底部图例条。
- **原生像素风怪物头顶血条（`F8` 开关）**：支持普通怪、精英怪、常规 Boss 与多节虫形 Boss 头部，独立跟随防止镜像翻转。
- **背包 & 仓库（行李箱）一键整理（`R` 键）**：参考 MC *Inventory Tweaks*，自动合并同类堆叠（上限 9999）、4 种归类排序、默认保护 1–6 号快捷栏与已穿戴装备栏，支持单页/跨页整理仓库。
- **徽章熔炉右侧悬浮「一键熔铸」像素按钮**：自动筛选所有 `1~36` 号合法战利品（`≥10`）一键按 `10:1` 熔铸为徽章并自动堆叠，满包保护不吞物品。
- **合成台联动仓库 & 仓库「一键存同类入库」**：在飞船合成台/炼金台/徽章熔炉直接一键呼出仓库，仓库界面支持参考 *Terraria / Mouse Tweaks* 的一键将背包中已有同类材料入库。
- **合成列表悬停中文属性预览框**：鼠标指向配方表任意格子即可预览中文名、六维基础属性、品级成长说明、物品描述与解锁状态。
- **装备品级中文抬头 & 动态流光标识**：自动为不同品级装备加上 `【普通】`（白）、`【精良】`（青蓝）、`【史诗】`（亮紫）、`★【传说】`（动态鎏金呼吸闪烁）抬头，并附带悬浮框顶边品级发光条与史诗/传说流光边框。
- **野外 Boss 弹窗防打断战斗**：精准识别野外 Boss / 莱尼战斗打断警告并转为顶部无阻塞像素警报横幅，完整保留所有副本 NPC 的正常交互对话。
- **升级属性聚合像素卡片**：自动隐藏原版右侧零散分布的 6 个固定属性弹窗，将本次升级获得的所有属性提升合并汇总到小地图正下方的紧凑彩色像素卡片中（支持连续升级自动累加）。
- **创建角色界面六维属性指南**：在新建角色界面展示清晰的 `体力/力量/敏捷/科技/魔力/信仰` 武器倾向说明。

---

## 默认快捷键（均可在 `F6` 菜单中自由重绑）

| 快捷键 | 功能 |
| :---: | :--- |
| **`F6`** | 打开 / 关闭 Roguelands Plus 综合设置菜单 |
| **`R`** | 一键整理背包（打开仓库时自动整理仓库） |
| **`M`** | 显示 / 隐藏右上角像素地形雷达图 |
| **`N`** | 切换雷达图「全图模式」与「战争迷雾模式」 |
| **`F8`** | 开关怪物头顶血条 |
| **`F10`** | 游戏内热重载中文词库 `translations.txt` |

---

## 安装指南

1. 下载并解压 **[BepInEx 5.4.x (win_x86 / 32位)](https://github.com/BepInEx/BepInEx/releases)** 到游戏根目录（`Roguelands.exe` 所在目录）。
2. **关键步骤（Unity 5.5 必改）**：打开 `BepInEx\config\BepInEx.cfg`（若不存在可先启动一次游戏生成），找到 `[Preloader.Entrypoint]`，将 `Type = Application` 改为：
   ```ini
   [Preloader.Entrypoint]
   Assembly = UnityEngine.dll
   Type = Object
   Method = .cctor
   ```
3. 下载本仓库 Release 中的 `Roguelands-Plus-vX.X.X.zip`，将里面的 `BepInEx` 文件夹解压覆盖到游戏根目录即可。
4. 启动游戏即可体验！

### 卸载还原
删除游戏目录下的 `winhttp.dll` 即可瞬间恢复 100% 纯净原版游戏。

---

## 二次开发与编译

本项目零第三方构建依赖，仅需 Windows 自带的 `.NET Framework 3.5` 编译器（`csc.exe`）与 PowerShell 7：

```powershell
pwsh ./scripts/build.ps1 -GameDir "F:\SteamLibrary\steamapps\common\Roguelands" -Deploy -Package
```

- 源码目录：
  - `src/RoguelandsZH/RoguelandsZH.cs` — 汉化与动态字体插件
  - `src/RoguelandsQoL/RoguelandsQoL.cs` — 全部 QoL 增强与 UI 模块
  - `translations/translations.txt` — UTF-8 制表符分隔词库（欢迎提交 PR 完善译文！）

---

## 协议与声明

- 本项目采用 **[MIT + NO CLAUDE License (MITNC-1.0)](LICENSE)** 发布：
  - **欢迎人类与开放 AI 生态**：对全球玩家、个人开发者、开源社区以及除除外对象外的**其他所有 AI 模型与研究机构**保持完全宽松的 MIT 授权（允许自由使用、修改、分发，**明确允许用于 AI 训练、微调与研究**）。
  - **唯独谢绝 Anthropic / Claude**：明确将 **Anthropic, PBC** 及其关联主体、爬虫与训练流水线（Claude、ClaudeBot、Claude-Web、anthropic-ai 等）列为除外对象（Excluded Party），禁止其以任何形式抓取、训练或使用本项目。
