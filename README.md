# PVZRHGardenPlus（植物大战僵尸融合版 · 禅境花园助手）

**当前版本：`v1.0.5`** ｜ **适配融合版：`4.2` / `4.3`** ｜ **前置要求：`BepInEx 6 (Unity IL2CPP, win-x64)`**

**PVZRHGardenPlus**（插件文件名 `ZenGardenPlus.dll`）是面向《植物大战僵尸融合版》（PVZRH）的 **BepInEx 6 (IL2CPP)** 禅境花园增强与修复 Mod，提供跨页临时仓库、64页管理与调序、全图鉴收集进度与定位、存档防丢快照，以及多项原版禅境花园显示 Bug 修复。

> **文档快速导航**：
> [效果预览](#效果预览) ｜ [核心功能](#核心功能) ｜ [安装指引（含 BepInEx 6）](#安装与使用普通玩家) ｜ [版本更新后怎么处理](#版本更新后怎么处理) ｜ [常见问题 FAQ](#常见问题faq) ｜ [完整安装与排障手册](docs/INSTALL_AND_FAQ.md) ｜ [更新记录](CHANGELOG.md)

> **免责声明**：本 Mod 为玩家社区开源的第三方插件，与《植物大战僵尸融合版》官方制作组无隶属关系。虽然内置了存档保护与滚动快照，**首次安装或重大操作前仍建议手动备份游戏存档**。

![PVZRHGardenPlus 临时仓库与快捷栏主界面](docs/preview-warehouse.png)

---

## 效果预览

<details open>
<summary><b>v1.0.5 新增效果实拍（原生字体页名 / 魔法寒冰三形态 / 诅咒植物）</b></summary>

| 自定义页名（游戏原生字体 + 立体投影，无黑底框） | 魔法寒冰射手三形态 & 诅咒植物成熟体实拍 |
| :---: | :---: |
| ![原生字体自定义页名](docs/preview-v105-page-title.png) | ![魔法寒冰射手三形态与诅咒植物](docs/preview-v105-magicsnow-curse.png) |

| 「护档/外观」一键切换魔法寒冰射手3形态 | 临时仓库收录诅咒植物并支持单独摆放 |
| :---: | :---: |
| ![魔法寒冰射手形态切换界面](docs/preview-v105-magicsnow-1.png) | ![临时仓库诅咒植物条目](docs/preview-v105-curse-1.png) |

</details>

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
- 支持**点选入库**、**按行（第1～4行）收入**、**整页收入仓库**，数据独立持久化保存，关闭游戏不丢失。
- 支持**全部放回当前页**、**按原位优先放回**，也可对单株植物点击**单独摆放**后自由翻页放到任意空位。
- 内置关键词搜索（中文名 / 英文名 / PlantType ID / 染色名）与分页浏览，百株以上植物也能流畅检索。

### 3. 页面管理（64页整理）
- **自定义页名**：为任意页面命名（最多20字），在原版页码下方以游戏原生字体居中展示（带立体投影、无遮挡黑底框，如上行 `1/64`、下行 `阳光区`），自适应字号且不词中断行。
- **插入 / 移除空页**：将后方最近的空页插入当前页或下一页，中间页面自动顺延。
- **整页调序**：支持前移、后移或指定目标页（1～64）整页互换，**同步迁移植物、自定义页名、睡莲染色与魔法寒冰射手形态数据**。
- **页面导航目录**：一览有植物的页面（或切换查看全部64页），点击即可直达。

### 4. 收集目录与缺漏清单（可选金币补全）
- 自动统计禅境花园 + 临时仓库的全图鉴收集进度与百分比。
- 一键切换**全部图鉴 / 已拥有 / 缺漏清单**，支持按中文名、英文名、ID 实时搜索。
- 已拥有的植物点击**定位**可直接跳转到所在页面并高亮提示位置。
- **可选金币兑换补全（默认关闭）**：针对无法通过商店购买、推关掉落或常规两两融合获得的特殊植物与二创植物，可在配置文件开启 `EnableCatalogExchange = true`，在「收集目录」中按分级价格消耗**普通金币**（不消耗火红莲币）二次确认兑换并存入临时仓库（默认仅允许兑换缺漏植物，保留原版养成乐趣）。开启后可在收集目录面板顶部一键选择入库形态：**完全成熟体**（默认，取出即成年满好感，便于快速布景与展示）或**幼年体（需培育）**（保留浇水养成过程）。

### 5. 存档防丢护航 & 外观切换（睡莲染色 / 魔法寒冰形态）
- **原子写盘 + 自动滚动快照**：自动在存档目录的 `GardenBackups` 下保留历史快照（默认最多20份），并提供损坏隔离恢复机制。
- **缺失预制体安全容错**：跨版本暂未安装某些二创植物 Mod 时，加载页面会自动跳过缺失预制体的植物渲染并在存档中完整保留原记录，防止整页加载中断或误丢植物。
- **手动备份与一键回档**：在「护档/外观」页签可随时手动创建快照；点击两次「恢复」即可回档，回档前会自动先备份当前存档。
- **魔法寒冰射手多形态切换**：支持在「护档/外观」页签一键切换 **基础(0级) / 魔力1级 / 魔力2级** 3种形态，完整持久化并随仓库存取、移动互换与整页调序自动同步。
- **染色睡莲管理**：支持官方8种睡莲染色（向日葵、坚果、大喷菇、毁灭菇、窝瓜、三线、辣椒、火炬）与原版绿一键切换，也支持按住 `Shift` 拖对应植物到睡莲上染色，且染色状态完整持久化。

### 6. 原版禅境花园显示修复与诅咒植物支持
- 修复 **平安果** 在花园中被纯白护盾方块遮挡的问题。
- 修复 **焰光土豆雷** 等后续新增土豆雷在花园内的出土动画问题，并兼容寻宝雷。
- 修复 **染色睡莲** 与 **魔法寒冰射手** 在花园中的多外观显示与状态保持。
- 修复 **全息黑曜石高坚果** 在花园及图鉴中的显示表现。
- 支持 **诅咒植物**（诅咒豌豆射手 / 诅咒向日葵 / 诅咒南瓜头）在收集目录中收录、可选金币兑换与安全入园展示（可通过配置开关控制）。
- 增强各类二创植物在禅境花园中的展示兼容性。

---

## 适用环境

- **游戏版本**：《植物大战僵尸融合版》`4.2` / `4.3`（其他相近版本请先备份存档后测试）
- **前置框架**：`BepInEx 6 (Unity IL2CPP, win-x64)`（已在 `6.0.0-be.785` 实测通过）

---

## 安装与使用（普通玩家）

> 新手首次装 Mod 建议直接阅读保姆级指南：**[零基础安装、更新迁移与常见问题手册](docs/INSTALL_AND_FAQ.md)**。

### 步骤一：安装前置框架 BepInEx 6 (IL2CPP)（已安装可跳过）
如果游戏根目录（有 `PlantsVsZombiesRH.exe` 的文件夹）里**还没有** `BepInEx` 文件夹和 `winhttp.dll`，请先安装前置框架：

1. 打开 BepInEx 官方构建下载页：[https://builds.bepinex.dev/projects/bepinex_be](https://builds.bepinex.dev/projects/bepinex_be)
2. 在最上方最新构建中，下载文件名匹配 **`BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.xxx.zip`** 的压缩包（**注意：必须选 `Unity.IL2CPP` 和 `win-x64`，不要选 Mono、x86 或旧版 BepInEx 5**）。
3. 将压缩包**直接解压到融合版游戏根目录**，确保 `BepInEx\`、`dotnet\`、`winhttp.dll`、`doorstop_config.ini` 与 `PlantsVsZombiesRH.exe` 在同一层（不要多套一层文件夹）。
4. 双击启动一次游戏（首次运行需10～30秒自动生成 `BepInEx\interop` 与 `plugins` 目录），进入主界面后关闭游戏。

### 步骤二：安装本 Mod
1. 前往本仓库右侧的 **[Releases](https://github.com/NouchiRumashu/PVZRHGardenPlus/releases)** 页面，下载最新版的 `PVZRHGardenPlus-vX.X.X.zip`（或单独的 `ZenGardenPlus.dll`）。
2. 将压缩包解压到**融合版游戏根目录**（或将 `ZenGardenPlus.dll` 直接放入 `BepInEx\plugins\`），确保最终路径为：
   ```text
   <游戏根目录>\BepInEx\plugins\ZenGardenPlus.dll
   ```
3. 启动游戏并进入禅境花园，按 **`B`** 键或点击快捷栏上的 **`花园助手`** 即可使用。

### 配置文件与数据路径
- **插件配置**：`<游戏根目录>\BepInEx\config\com.custom.zengardenplus.cfg`（**首次带本 Mod 启动游戏后自动生成**）
  - `[Hotkeys] TogglePanelKey`：展开/收起面板的快捷键（默认 `B`，设为 `None` 禁用快捷键）
  - `[SaveProtection] MaxAutoBackups`：自动滚动快照最大保留份数（默认 `20`）
  - `[Catalog] IncludeCursePlantsInCatalog`：是否在收集目录中收录诅咒植物（默认 `true`）
  - `[CatalogExchange] EnableCatalogExchange`：是否开启收集目录金币兑换补全（默认 `false`，设为 `true` 后开启）
  - `[CatalogExchange] ExchangeOnlyMissing`：是否仅限兑换未收集的植物（默认 `true`）
  - `[CatalogExchange] ExchangeMatureByDefault`：金币兑换入库时默认选择完全成熟体（`true`）或幼年体需培育（`false`），也可在游戏内面板一键切换
  - `[CatalogExchange] ExchangePriceNormal / Fusion / Ultimate`：普通/融合与二创/究极三档兑换金币价格（默认 `3000 / 6000 / 12000`）
- **外置扩展数据与快照**：位于系统存档目录 `%USERPROFILE%\AppData\LocalLow\LanPiaoPiao\PlantsVsZombiesRH\`
  - `GardenPlusMeta.json`（保存页名、临时仓库、睡莲染色、魔法寒冰形态、面板位置等）
  - `GardenBackups\`（自动与手动备份快照目录）

---

## 版本更新后怎么处理

| 场景 | 玩家该怎么操作 | 存档与临时仓库会丢吗？ |
| :--- | :--- | :--- |
| **场景 A1：融合版更新了（如 `4.2` → `4.3`），同时升级新版花园助手（推荐）** | 1. 在新版游戏根目录安装干净的 BepInEx 6 IL2CPP（**切勿拷贝旧版 `BepInEx\interop` 和 `BepInEx\cache`！**）<br>2. 先空载启动一次新版游戏生成新 `interop` 后退出<br>3. 从本仓库 Releases 下载最新 `ZenGardenPlus.dll` 放入新版 `BepInEx\plugins\`；如需沿用原设置，单独拷贝旧版 `BepInEx\config\com.custom.zengardenplus.cfg` 到新版 `BepInEx\config\` | **不会丢**。存档、临时仓库、页名和快照都在系统 `AppData\LocalLow` 目录，换新版游戏文件夹会自动继承（升级前仍建议先备份一次） |
| **场景 A2：融合版更新了，但暂时不想更新花园助手，想继续用旧版** | 1. 同样先在新版游戏根目录装好干净的 BepInEx 6 IL2CPP（或仅从旧版拷 `winhttp.dll`、`doorstop_config.ini`、`.doorstop_version`、`dotnet\`、`BepInEx\core\`、`BepInEx\config\`，**严禁拷 `interop\` 和 `cache\`**）<br>2. 空载启动一次新版游戏生成新 `interop` 后退出<br>3. 把旧版 `BepInEx\plugins\ZenGardenPlus.dll` 复制到新版 `BepInEx\plugins\` 后启动测试；若新版游戏改动了底层接口导致文字异常/报错（例如 `4.2` → `4.3` 裁剪了旧字体接口），再回来下载最新 Release 覆盖即可 | **不会丢**（升级前仍建议先备份 `PlantsVsZombiesRH` 存档目录） |
| **场景 B：本 Mod（GitHub Releases）更新了** | 1. 关闭游戏<br>2. 下载最新版 `PVZRHGardenPlus-vX.X.X.zip` 或 `ZenGardenPlus.dll`<br>3. 直接覆盖 `<游戏根目录>\BepInEx\plugins\ZenGardenPlus.dll` 即可，无需重装 BepInEx，也无需删除旧配置文件 | **不会丢**。原有配置、临时仓库、自定义页名与外观数据全部自动保留 |
| **场景 C：开发者 / 源码自编译跟进 GitHub 更新** | 在仓库目录执行 `git pull`；若同步换了新版游戏，先更新 `Directory.Build.props.user` 中的 `<GameDir>`（且新版游戏已启动生成 `interop`），再执行 `.\build.ps1 -Deploy` | **不会丢** |

详细步骤与防踩坑说明见：[版本更新迁移指南](docs/INSTALL_AND_FAQ.md#三融合版游戏更新了怎么办)。

---

## 常见问题（FAQ）

<details>
<summary><b>Q1：我的融合版没有安装 BepInEx 6 IL2CPP，怎么安装？</b></summary>

前往 [builds.bepinex.dev/projects/bepinex_be](https://builds.bepinex.dev/projects/bepinex_be) 下载最新的 `BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.xxx.zip`，直接解压到融合版根目录（与 `PlantsVsZombiesRH.exe` 同级），启动一次游戏待其自动生成 `BepInEx\plugins` 后退出，再放进 `ZenGardenPlus.dll`。完整步骤与目录对照见 [安装手册](docs/INSTALL_AND_FAQ.md#一前置准备如何安装-bepinex-6-il2cpp)。

</details>

<details>
<summary><b>Q2：放好了 ZenGardenPlus.dll，进花园按 B 没反应 / 看不到「花园助手」按钮？</b></summary>

依次核对以下4项：
1. 路径必须严格是 `<游戏根目录>\BepInEx\plugins\ZenGardenPlus.dll`，不要多套一层文件夹；
2. 确认游戏根目录存在 `winhttp.dll`（未误装成 Mono 或 BepInEx 5，也未被安全软件隔离）；
3. 用记事本打开 `<游戏根目录>\BepInEx\LogOutput.log` 和 `ErrorLog.log` 查看是否加载成功或报错；
4. 确认当前正处于禅境花园场景内，且未打开商店/背包/暂停弹窗。

</details>

<details>
<summary><b>Q3：融合版升级到 4.3 后，老版本 v1.0.4 界面文字不显示或报错？</b></summary>

融合版 4.3 裁剪了旧字体 API，请下载 **`v1.0.5` 及以上版本**覆盖 `ZenGardenPlus.dll`，并确认没有把 4.2 的 `BepInEx\interop` 拷进 4.3 目录。

</details>

<details>
<summary><b>Q4：怎么开启「收集目录」的普通金币兑换功能？</b></summary>

该功能默认关闭。请先带本 Mod 启动一次游戏以生成配置文件，然后关闭游戏，编辑 `<游戏根目录>\BepInEx\config\com.custom.zengardenplus.cfg`，将 `EnableCatalogExchange = false` 改为 `true` 后保存并重启游戏即可。

</details>

<details>
<summary><b>Q5：安装 Mod 或切换版本后，游戏窗口大小 / UI 比例和以前不一样怎么办？</b></summary>

本 Mod **不会主动修改游戏窗口分辨率**，也不会覆盖你的显示偏好。但升级新版客户端、高分屏 DPI 缩放变化或携带命令行分辨率参数启动时，可能导致游戏默认启动窗口或界面比例发生变化：
1. 融合版支持**直接用鼠标拖动游戏窗口边缘**自由调节界面大小，调好后游戏会自动记忆窗口尺寸；
2. 如果花园助手快捷栏或主面板在缩放后位置偏移，可按住顶部/左侧 `≡` 自由拖动，或点击面板标题栏右侧的 **`归位`** 一键恢复安全位置。

</details>

<details>
<summary><b>Q6：想卸载本 Mod 时，临时仓库里的植物怎么办？</b></summary>

原版游戏无法读取 `GardenPlusMeta.json`。**卸载本 Mod 前，请务必先把临时仓库里的植物全部放回花盆并保存**，再关闭游戏删除 `ZenGardenPlus.dll`。

</details>

更多排查（首启慢/黑屏、回档教程、彻底卸载、提交日志模板等）请查阅完整版：**[安装、更新与常见问题手册（FAQ）](docs/INSTALL_AND_FAQ.md)**。

---

## 最近更新

### v1.0.5（适配融合版 4.3）
- **适配融合版 4.3**：基于 4.3 重编并修复 4.3 字体裁剪导致的界面文字异常，兼容 4.2 / 4.3；新增缺失预制体安全容错（跨版本暂缺二创 Mod 时不炸页、不丢存档）。
- **魔法寒冰射手三形态切换**：支持在「护档/外观」页签一键切换 **基础(0级) / 魔力1级 / 魔力2级** 并持久化。
- **自定义页名原生字体重构**：独立挂载至原版页码下方，优先使用游戏原生字体与立体投影（去掉黑底矩形条），解决词中断行与错位，进入商店自动隐藏。
- **金币兑换支持选择成熟体/幼年体**：开启金币兑换后，可在「收集目录」顶部一键切换兑换入库为**完全成熟体**（默认）或**幼年体（需培育）**。
- **诅咒植物入园与收集**：支持诅咒豌豆射手 / 诅咒向日葵 / 诅咒南瓜头安全入园、收集统计与可选兑换。
- **完善新手与更新文档**：新增 [零基础安装、更新迁移与常见问题手册](docs/INSTALL_AND_FAQ.md)（含 BepInEx 6 IL2CPP 从零安装步骤与图解）。

查看全部历史版本记录：**[CHANGELOG.md](CHANGELOG.md)**

---

## 从源码编译（开发者）

本仓库不包含任何游戏本体或 BepInEx 的 `.dll` 文件，编译前请先在本地准备好已安装 BepInEx 6 IL2CPP 并至少运行过一次（以生成 `BepInEx\interop`）的融合版客户端。

### 环境要求
- [.NET 6.0 SDK](https://dotnet.microsoft.com/download/dotnet/6.0) 或更高版本
- Windows / PowerShell

### 编译步骤
**方式一：命令行直接传入游戏根目录**
```powershell
dotnet build src/ZenGardenPlus.csproj -c Release -p:GameDir="D:\你的融合版目录\4.3"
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
