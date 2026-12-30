# PVZRHGardenPlus（植物大战僵尸融合版 · 禅境花园助手）

**PVZRHGardenPlus**（插件文件名 `ZenGardenPlus.dll`）是面向《植物大战僵尸融合版》（PVZRH）的 **BepInEx 6 (IL2CPP)** 禅境花园增强与修复 Mod，提供跨页临时仓库、64 页管理与调序、全图鉴收集进度与定位、存档防丢快照，以及多项原版禅境花园显示 Bug 修复。

> **免责声明**：本 Mod 为玩家社区开源的第三方插件，与《植物大战僵尸融合版》官方制作组无隶属关系。虽然内置了存档保护与滚动快照，**首次安装或重大操作前仍建议手动备份游戏存档**。

![PVZRHGardenPlus 临时仓库与快捷栏主界面](docs/preview-warehouse.png)

---

## 效果预览

<details open>
<summary><b>功能面板一览（点击折叠/展开）</b></summary>

| 页面管理（自定义页名 / 插空页 / 整页调序） | 收集目录与缺漏定位 |
| :---: | :---: |
| ![页面管理](docs/preview-pages.png) | ![收集目录](docs/preview-catalog.png) |

| 存档防丢快照 & 睡莲染色 | 可选普通金币兑换补全（默认关闭） |
| :---: | :---: |
| ![护档与睡莲染色](docs/preview-backup-lily.png) | ![金币兑换二次确认](docs/preview-exchange-confirm.png) |

![兑换后从临时仓库放至花园](docs/preview-exchange-placed.png)

</details>

<details open>
<summary><b>禅境花园原版显示修复对比实拍</b></summary>

| 新增土豆雷出土修复 | 平安果白块修复 | 全息黑曜石高坚果修复 |
| :---: | :---: | :---: |
| ![新增土豆雷出土修复](docs/preview-fixes-1.png) | ![平安果白块修复](docs/preview-fixes-2.png) | ![全息黑曜石修复](docs/preview-fixes-3.png) |

</details>

---

## 核心功能

### 1. 快捷操作与交互增强
- 进入禅境花园后，按快捷键 **`B`**（可在配置文件中自定义）或点击界面上的 **`花园助手`** 按钮即可展开/收起功能面板；按 `Esc` 可收起面板。
- **连续手套**：开启后使用手套摆放植物无需反复点选工具。
- **拖拽互换**：拖到已有植物的格子默认互换位置，避免误触融合；需要触发原版融合或睡莲染色时，**按住 `Shift` 再拖拽**即可。
- 顶部快捷栏与功能面板均支持自由拖动并自动记忆位置。

### 2. 临时仓库（跨页暂存托盘）
- 支持**点选入库**、**按行（第 1～4 行）收入**、**整页收入仓库**，数据独立持久化保存，关闭游戏不丢失。
- 支持**全部放回当前页**、**按原位优先放回**，也可对单株植物点击**单独摆放**后自由翻页放到任意空位。
- 内置关键词搜索（中文名 / 英文名 / PlantType ID / 染色名）与分页浏览，百株以上植物也能流畅检索。

### 3. 页面管理（64 页整理）
- **自定义页名**：为任意页面命名，并直接显示在游戏原版页码标题处（如 `1/64  阳光区`）。
- **插入 / 移除空页**：将后方最近的空页插入当前页或下一页，中间页面自动顺延。
- **整页调序**：支持前移、后移或指定目标页（1～64）整页互换，**同步迁移植物、自定义页名与睡莲染色数据**。
- **页面导航目录**：一览有植物的页面（或切换查看全部 64 页），点击即可直达。

### 4. 收集目录与缺漏清单（可选金币补全）
- 自动统计禅境花园 + 临时仓库的全图鉴收集进度与百分比。
- 一键切换**全部图鉴 / 已拥有 / 缺漏清单**，支持按中文名、英文名、ID 实时搜索。
- 已拥有的植物点击**定位**可直接跳转到所在页面并高亮提示位置。
- **可选金币兑换补全（默认关闭）**：针对无法通过商店购买、推关掉落或常规两两融合获得的特殊植物与二创植物，可在配置文件开启 `EnableCatalogExchange = true`，在「收集目录」中按分级价格消耗**普通金币**（不消耗火红莲币）二次确认兑换并存入临时仓库（默认仅允许兑换缺漏植物，保留原版养成乐趣）。

### 5. 存档防丢护航 & 睡莲染色
- **原子写盘 + 自动滚动快照**：自动在存档目录的 `GardenBackups` 下保留历史快照（默认最多 20 份），并提供损坏隔离恢复机制。
- **手动备份与一键回档**：在「护档/睡莲」页签可随时手动创建快照；点击两次「恢复」即可回档，回档前会自动先备份当前存档。
- **染色睡莲管理**：支持官方 8 种睡莲染色（向日葵、坚果、大喷菇、毁灭菇、窝瓜、三线、辣椒、火炬）与原版绿一键切换，也支持按住 `Shift` 拖对应植物到睡莲上染色，且染色状态完整持久化。

### 6. 原版禅境花园显示修复
- 修复 **平安果** 在花园中被纯白护盾方块遮挡的问题。
- 修复 **焰光土豆雷** 等后续新增土豆雷在花园内的出土动画问题，并兼容寻宝雷。
- 修复 **染色睡莲** 在花园中的显示与状态保持。
- 修复 **全息黑曜石高坚果** 在花园及图鉴中的显示表现。
- 增强各类二创植物在禅境花园中的展示兼容性。

---

## 适用环境

- **游戏版本**：《植物大战僵尸融合版》`4.2`（其他相近版本请自行备份存档后测试）
- **前置框架**：`BepInEx 6 (Unity IL2CPP)`

---

## 安装与使用（普通玩家）

1. 前往本仓库右侧的 **Releases** 页面，下载最新版的 `PVZRHGardenPlus-vX.X.X.zip`（或单独的 `ZenGardenPlus.dll`）。
2. 将压缩包直接解压到**融合版游戏根目录**（确保最终路径为 `<游戏根目录>\BepInEx\plugins\ZenGardenPlus.dll`）。
3. 启动游戏并进入禅境花园，按 **`B`** 键或点击快捷栏上的 **`花园助手`** 即可使用。

### 配置文件与数据路径
- **插件配置**：`<游戏根目录>\BepInEx\config\com.custom.zengardenplus.cfg`
  - `[Hotkeys] TogglePanelKey`：展开/收起面板的快捷键（默认 `B`，设为 `None` 禁用快捷键）
  - `[SaveProtection] MaxAutoBackups`：自动滚动快照最大保留份数（默认 `20`）
  - `[CatalogExchange] EnableCatalogExchange`：是否开启收集目录金币兑换补全（默认 `false`，设为 `true` 后开启）
  - `[CatalogExchange] ExchangeOnlyMissing`：是否仅限兑换未收集的植物（默认 `true`）
  - `[CatalogExchange] ExchangePriceNormal / Fusion / Ultimate`：普通/融合与二创/究极三档兑换金币价格（默认 `3000 / 6000 / 12000`）
- **外置扩展数据与快照**：位于游戏存档目录下
  - `GardenPlusMeta.json`（保存页名、临时仓库、睡莲染色、面板位置等）
  - `GardenBackups\`（自动与手动备份快照目录）

---

## 从源码编译（开发者）

本仓库不包含任何游戏本体或 BepInEx 的 `.dll` 文件，编译前请先在本地准备好已安装 BepInEx 6 IL2CPP 并至少运行过一次（以生成 `BepInEx\interop`）的融合版客户端。

### 环境要求
- [.NET 6.0 SDK](https://dotnet.microsoft.com/download/dotnet/6.0) 或更高版本
- Windows / PowerShell

### 编译步骤
**方式一：命令行直接传入游戏根目录**
```powershell
dotnet build src/ZenGardenPlus.csproj -c Release -p:GameDir="D:\你的融合版目录\4.2"
```

**方式二：使用本地私有配置 + 构建脚本**
1. 将根目录下的 `Directory.Build.props.user.example` 复制为 `Directory.Build.props.user`（已被 `.gitignore` 忽略，不会误提交）；
2. 把里面的 `<GameDir>` 改成你的融合版游戏根目录；
3. 运行脚本：
```powershell
# 仅编译
.\build.ps1

# 编译并自动复制到游戏 BepInEx\plugins 目录
.\build.ps1 -Deploy

# 编译并打包成可供 GitHub Releases 上传的压缩包（输出到 dist/）
.\build.ps1 -PackRelease
```

---

## 致谢

- 感谢《植物大战僵尸融合版》原制作组及社区创作者带来的精彩内容。
- 基于 [BepInEx](https://github.com/BepInEx/BepInEx) 与 [Harmony](https://github.com/pardeike/Harmony) 构建。

## 开源协议

本项目基于 [MIT License](LICENSE) 开源。
