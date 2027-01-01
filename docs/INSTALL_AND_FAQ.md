# 零基础安装、版本更新迁移与常见问题手册

本手册面向《植物大战僵尸融合版》（PVZRH）玩家，手把手说明**如何从零安装前置框架 BepInEx 6 (IL2CPP)**、**如何安装本 Mod**、**游戏或 Mod 更新后怎么处理**，以及**高频故障排查**。

> **目录导航**
> - [一、前置准备：如何安装 BepInEx 6 (IL2CPP)](#一前置准备如何安装-bepinex-6-il2cpp)
> - [二、安装本 Mod（ZenGardenPlus）](#二安装本-modzengardenplus)
> - [三、融合版游戏更新了怎么办](#三融合版游戏更新了怎么办)
> - [四、本 Mod（GitHub）更新了怎么办](#四本-modgithub更新了怎么办)
> - [五、常见问题排查（FAQ）](#五常见问题排查faq)

---

## 一、前置准备：如何安装 BepInEx 6 (IL2CPP)

### 1. 先检查自己是否已经安装
打开你的《植物大战僵尸融合版》游戏根目录（即能看到 `PlantsVsZombiesRH.exe` 和 `GameAssembly.dll` 的文件夹）：

- 如果里面**已经有** `BepInEx` 文件夹和 `winhttp.dll`，且此前能正常使用其他融合版 Mod，说明前置已经装好，可直接跳到 [二、安装本 Mod](#二安装本-modzengardenplus)。
- 如果里面只有 `PlantsVsZombiesRH.exe`、`GameAssembly.dll`、`PlantsVsZombiesRH_Data` 等原版文件，没有 `BepInEx` 文件夹，请按下面步骤安装。

### 2. 下载正确的 BepInEx 6 (IL2CPP) 安装包
融合版（2.3及以上版本）使用 **64位 Unity IL2CPP** 引擎构建，必须使用 **BepInEx 6 Bleeding Edge 的 IL2CPP x64 版本**。

1. 打开 BepInEx 官方构建下载页：[https://builds.bepinex.dev/projects/bepinex_be](https://builds.bepinex.dev/projects/bepinex_be)
2. 在页面最上方（最新一次构建，例如 `#785` 或更高编号）的文件列表中，**只下载名称符合以下格式的压缩包**：
   ```text
   BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.xxx+xxxxxxx.zip
   ```
   > **最容易踩的坑（请务必核对文件名）**：
   > - 必须包含 **`Unity.IL2CPP`**（不要下 `Unity.Mono`）
   > - 必须包含 **`win-x64`**（不要下 `win-x86`、`linux` 或 `macos`）
   > - 必须是 **6.0.0-be** 系列（不要去 GitHub Releases 下旧的 BepInEx 5.4 稳定版，5.x 不支持 IL2CPP）

![BepInEx 6 IL2CPP win-x64 下载位置示意图](guide-bepinex-download.png)

### 3. 解压到游戏根目录
将下载好的压缩包**直接解压到融合版游戏根目录**（与 `PlantsVsZombiesRH.exe` 同一层级），不要多套一层文件夹。

解压完成后，你的游戏根目录应该包含以下关键文件与文件夹：

```text
你的融合版游戏根目录\
├── BepInEx\                ← 新增（里面目前有 core 等目录）
├── dotnet\                 ← 新增（IL2CPP 运行时）
├── PlantsVsZombiesRH_Data\ ← 游戏原有
├── .doorstop_version       ← 新增
├── doorstop_config.ini     ← 新增
├── winhttp.dll             ← 新增（BepInEx 注入入口，缺它不会生效）
├── GameAssembly.dll        ← 游戏原有
├── PlantsVsZombiesRH.exe   ← 游戏主程序
└── UnityPlayer.dll         ← 游戏原有
```

> **防套娃核对**：打开游戏根目录必须**一眼直接看到** `winhttp.dll` 和 `BepInEx` 文件夹；如果还要再点进一层 `BepInEx-Unity.IL2CPP-win-x64-...\` 才能看到它们，请把里面的全部内容剪切出来放到和 `PlantsVsZombiesRH.exe` 同级。

![游戏根目录正确解压结构示意图](guide-root-folder.png)

### 4. 首次启动游戏初始化
1. 双击运行 `PlantsVsZombiesRH.exe` 启动游戏。
2. **首次启动会比平时慢10～30秒**（黑屏或无响应片刻均属正常），因为 BepInEx 正在为当前游戏版本生成 `BepInEx\interop` 桥接文件与默认目录。
3. 成功进入游戏主界面后，正常退出游戏。
4. 回到游戏根目录，打开 `BepInEx` 文件夹，如果看到自动生成了 **`plugins`**、**`config`**、**`interop`** 文件夹以及 **`LogOutput.log`** 日志文件，说明 BepInEx 6 (IL2CPP) 已安装成功。

---

## 二、安装本 Mod（ZenGardenPlus）

1. 前往本仓库右侧的 **[Releases](https://github.com/NouchiRumashu/PVZRHGardenPlus/releases)** 页面，下载最新版本中的：
   - `PVZRHGardenPlus-vX.X.X.zip`（推荐，解压即可），或
   - 单独的 `ZenGardenPlus.dll`。
2. 放置插件文件（二选一）：
   - **下载 `.zip` 压缩包**：直接解压到融合版游戏根目录，合并到现有的 `BepInEx` 文件夹中。
   - **只下载 `.dll` 文件**：直接复制进 `<游戏根目录>\BepInEx\plugins\` 文件夹。
3. 最终路径必须严格为：
   ```text
   <游戏根目录>\BepInEx\plugins\ZenGardenPlus.dll
   ```
4. 启动游戏进入**禅境花园**：
   - 看到界面出现 **`花园助手`** 快捷栏按钮，或按键盘 **`B`** 键能弹出面板，即表示加载成功。
   - 也可打开 `<游戏根目录>\BepInEx\LogOutput.log`，搜索 `ZenGardenPlus`，看到 `[ZenGardenPlus] vX.X.X 已加载` 即为成功。

---

## 三、融合版游戏更新了怎么办

融合版通常以「新版本独立文件夹」发布（例如从 4.2 升级到 4.3）。换新版本游戏时，**最关键的一条红线**：

> **严禁把旧版游戏里的整个 `BepInEx` 文件夹直接复制到新版游戏！**
> 原因：旧版里的 `BepInEx\interop` 和 `BepInEx\cache` 是针对旧版游戏代码生成的，原封不动拷到新版会导致版本错配、插件大面积报错甚至游戏闪退。

### 正确的4步迁移流程

1. **先备份存档（习惯保平安）**
   融合版存档与本 Mod 扩展数据存放在系统用户目录（与游戏文件夹分离）：
   ```text
   %USERPROFILE%\AppData\LocalLow\LanPiaoPiao\PlantsVsZombiesRH\
   ```
   大版本升级前，建议把整个 `PlantsVsZombiesRH` 文件夹复制一份到桌面或其它盘留底。

2. **给新版游戏安装干净的 BepInEx 框架**
   - **方式 A（推荐，最省心）**：按上面的[第一步](#一前置准备如何安装-bepinex-6-il2cpp)，把 BepInEx 6 (IL2CPP) 压缩包重新解压到**新版游戏根目录**；如果想保留之前的快捷键和金币兑换设置，只需从旧版单独拷回 `<旧版>\BepInEx\config\com.custom.zengardenplus.cfg` 到 `<新版>\BepInEx\config\`。
   - **方式 B（手动搬运框架）**：从旧版根目录仅复制以下6项到新版根目录：
     - `winhttp.dll`
     - `doorstop_config.ini`
     - `.doorstop_version`
     - `dotnet\` 文件夹
     - `BepInEx\core\` 文件夹
     - `BepInEx\config\` 文件夹
     （**绝对不要复制** `BepInEx\interop\` 和 `BepInEx\cache\`！）

3. **空载启动一次新版游戏**
   先不要急着放所有旧 Mod，直接启动一次新版 `PlantsVsZombiesRH.exe`，等待10～30秒让 BepInEx 为新版游戏生成全新的 `BepInEx\interop\`，进主界面后退出。

4. **放入 `ZenGardenPlus.dll`（两种选择）**
   - **选择 1：顺带更新到新版花园助手（推荐）**
     前往本仓库 **[Releases](https://github.com/NouchiRumashu/PVZRHGardenPlus/releases)** 下载适配该游戏版本的最新 `ZenGardenPlus.dll`（例如 `v1.0.5` 适配了 4.3 字体裁剪与新特性），放入 `<新版游戏根目录>\BepInEx\plugins\` 即可。
   - **选择 2：暂时不想更新，想直接继续使用旧版花园助手**
     1. 完成前面第1～3步后（务必保证新版游戏已经自己生成了全新的 `BepInEx\interop\`，**没有**混入旧版 `interop\`），把旧版游戏 `<旧版>\BepInEx\plugins\ZenGardenPlus.dll` 直接复制到 `<新版>\BepInEx\plugins\`；
     2. 启动游戏进入禅境花园测试：
        - 如果只是小版本更新、游戏底层接口没变，旧版通常可以继续正常使用；
        - 如果遇到进花园按 `B` 没反应、界面文字不显示、报错或闪退（例如融合版 4.2 升 4.3 时裁剪了旧字体接口，导致 `v1.0.4` 无法正常渲染），说明大版本改动了内部接口，此时请先删掉新版 `plugins` 里的旧版 DLL（即可恢复原版正常游玩），或直接前往 Releases 下载最新适配版覆盖。

> **升级游戏后，临时仓库里的植物、自定义页名、睡莲染色会丢吗？**
> **不会。** 这些数据保存在系统存档目录的 `GardenPlusMeta.json` 与 `GardenBackups\` 中，独立于游戏文件夹之外，换到新版游戏文件夹后会自动继承。

---

## 四、本 Mod（GitHub）更新了怎么办

### 情况 1：普通玩家（从 Releases 下载，推荐）
1. 完全关闭正在运行的融合版游戏。
2. 前往本仓库 **[Releases](https://github.com/NouchiRumashu/PVZRHGardenPlus/releases)** 下载最新版本的 `PVZRHGardenPlus-vX.X.X.zip`（或单独的 `ZenGardenPlus.dll`）。
3. 直接用新文件**覆盖替换** `<游戏根目录>\BepInEx\plugins\ZenGardenPlus.dll`。
4. 重新启动游戏即可。

**更新注意事项**：
- **不需要**重装 BepInEx。
- **不需要**删除配置文件 `BepInEx\config\com.custom.zengardenplus.cfg`，插件会自动保留你的原有配置并追加新版本的默认配置项。
- **不会**清空临时仓库、自定义页名、睡莲染色、魔法寒冰形态或历史快照（这些均保存在 `GardenPlusMeta.json` 与 `GardenBackups\`）。
- 建议顺手看一下 [CHANGELOG.md](../CHANGELOG.md)，了解新版本增加的配置开关或热键变化。

### 情况 2：开发者 / 从源码自行编译的玩家
如果你是用 `git clone` 拉源码自行编译的：
1. 在本地仓库目录拉取最新代码：
   ```powershell
   git pull
   ```
2. 如果你同时升级了融合版游戏版本，请打开本地的 `Directory.Build.props.user`，把 `<GameDir>` 更新为新版游戏根目录（并确保新版游戏已启动过一次生成 `BepInEx\interop`）。
3. 重新编译并部署到游戏目录：
   ```powershell
   .\build.ps1 -Deploy
   ```

---

## 五、常见问题排查（FAQ）

### Q1：我的融合版没有安装 BepInEx 6 IL2CPP，这个东西怎么装？
请按本文开头 [一、前置准备：如何安装 BepInEx 6 (IL2CPP)](#一前置准备如何安装-bepinex-6-il2cpp) 的4个步骤操作。核心就三点：
1. 去 [builds.bepinex.dev/projects/bepinex_be](https://builds.bepinex.dev/projects/bepinex_be) 下载 **`BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.xxx.zip`**；
2. 直接解压到有 `PlantsVsZombiesRH.exe` 的游戏根目录；
3. 先启动一次游戏等它自动生成 `BepInEx\plugins` 后退出，再把 `ZenGardenPlus.dll` 放进 `BepInEx\plugins\`。

### Q2：下载 BepInEx 时有十几个压缩包，下错成 Mono 或 BepInEx 5 会怎样？
会导致**完全不加载插件**，甚至游戏启动直接闪退：
- **融合版不是 Mono 版**，不能用 `Unity.Mono`；
- **融合版是64位程序**，不能用 `win-x86`；
- **BepInEx 5.x 不支持 IL2CPP**，不能用 GitHub 上标着 5.4 的版本。
如果之前不小心装错了版本，请先删除游戏根目录里的 `BepInEx\`、`dotnet\`、`winhttp.dll`、`doorstop_config.ini`、`.doorstop_version`，再重新解压正确的 `Unity.IL2CPP-win-x64-6.0.0-be` 包。

### Q3：已经放了 `ZenGardenPlus.dll`，但进禅境花园按 `B` 没反应，也没有「花园助手」按钮？
请按以下5步逐项排查：
1. **检查文件有没有套娃**：确认路径严格是 `<游戏根目录>\BepInEx\plugins\ZenGardenPlus.dll`，不要出现 `BepInEx\BepInEx\plugins\` 或 `PVZRHGardenPlus-v1.0.5\BepInEx\` 这种多套一层文件夹的情况。
2. **检查根目录有没有 `winhttp.dll`**：如果没有，说明 BepInEx 没解压到游戏根目录或被杀毒软件误删了（请将游戏目录加入安全软件白名单后重新解压）。
3. **查看日志定位原因**：用记事本打开 `<游戏根目录>\BepInEx\LogOutput.log` 和 `ErrorLog.log`：
   - 如果连 `LogOutput.log` 都没有生成 → 说明 BepInEx 框架本身没启动（回到第 2 条检查 `winhttp.dll` 和下载包型号）。
   - 如果日志里有 `ZenGardenPlus` 报错 → 可能是游戏版本与 Mod 版本不匹配（如用旧版 v1.0.4 运行在融合版 4.3 上），请升级到最新 Release。
4. **确认所处界面**：插件只在**禅境花园场景**中显示；进入花园道具商店、背包、暂停菜单等弹窗时会自动隐藏以避免遮挡原版按钮，关闭弹窗即恢复。
5. **检查快捷键配置**：打开 `BepInEx\config\com.custom.zengardenplus.cfg`，确认 `TogglePanelKey` 没有被改成 `None` 或与其他 Mod 快捷键冲突。

### Q4：装完 BepInEx 后第一次打开游戏特别慢、黑屏十几秒，是卡死了吗？
不是卡死，是正常现象。BepInEx 6 IL2CPP 首次启动时必须扫描游戏代码并生成 `BepInEx\interop`（几十个桥接 DLL），一般需要10～30秒。只要生成完成，之后每次打开游戏就会恢复正常秒开速度。

### Q5：融合版更新到 4.3 后，老版本 v1.0.4 的界面文字看不见/报错怎么办？
融合版 4.3 裁剪了旧的动态字体接口，旧版 `v1.0.4` 无法在 4.3 正常创建中文界面。请直接下载 **`v1.0.5` 及以上版本** 覆盖 `ZenGardenPlus.dll` 即可解决。

### Q6：「收集目录」里为什么没有金币兑换按钮？可以兑换成熟体还是幼年体？
为了保留原版养成体验，金币兑换补全功能**默认关闭**。如需开启：
1. 先带 Mod 启动过一次游戏（生成配置文件），然后关闭游戏；
2. 用记事本打开 `<游戏根目录>\BepInEx\config\com.custom.zengardenplus.cfg`；
3. 找到 `[CatalogExchange]` 下的 `EnableCatalogExchange = false`，改成 `EnableCatalogExchange = true` 并保存；
4. 重新启动游戏，在「收集目录」中即可看到兑换按钮（消耗普通金币，不消耗火红莲币），并可在列表上方一键切换入库形态：**完全成熟体**（默认，放出来即为成年满好感状态）或**幼年体（需培育）**（对应配置项 `ExchangeMatureByDefault`）。

### Q7：安装 Mod 或换新版游戏后，窗口大小 / UI 比例发生变化怎么办？
本 Mod **不会修改游戏启动分辨率**，但在更换新版游戏目录、使用高分屏 DPI 缩放或曾用启动参数打开游戏时，可能出现默认窗口偏小或 UI 比例变化的情况：
- **调整游戏画面大小**：融合版游戏本身支持直接用鼠标拖拽窗口边框调节大小，拉到习惯的尺寸后 Unity 会自动记忆，下次启动即保持该大小；
- **调整 Mod 面板位置**：花园助手的快捷条与主面板按屏幕比例自适应缩放，如位置不顺手可按住 `≡` 自由拖拽，或点击面板右上角 **`归位`** 按钮重置到默认安全位置。

### Q8：把植物放进「临时仓库」后，换电脑、更新游戏或卸载 Mod，植物会消失吗？
- **更新游戏 / 更新本 Mod**：不会消失。临时仓库数据存在 `%USERPROFILE%\AppData\LocalLow\LanPiaoPiao\PlantsVsZombiesRH\GardenPlusMeta.json`，升级会自动读取。
- **换电脑 / 重装系统**：只要把整个 `PlantsVsZombiesRH` 存档目录（包含 `GardenPlusMeta.json`）一起带过去，临时仓库就会完整保留。
- **打算卸载本 Mod**：原版游戏无法读取 `GardenPlusMeta.json`，因此**卸载本 Mod 前，请务必先把「临时仓库」里的植物全部放回花园花盆中再保存退出**。

### Q9：手滑把植物融错了、铲错了，或者禅境花园存档坏了怎么回档？
- **游戏内回档（推荐）**：打开花园助手 → 切换到「护档/外观」页签 → 在历史快照列表选中要恢复的时间点 → **连点两次「恢复」**即可（回档前插件会自动再备份一份当前状态，不怕操作失误）。
- **进不去花园时手动回档**：打开系统目录 `%USERPROFILE%\AppData\LocalLow\LanPiaoPiao\PlantsVsZombiesRH\GardenBackups\`，找到出问题前最新的备份快照文件，按对应文件名还原覆盖到上一级 `PlantsVsZombiesRH\` 目录（还原前先备份当前损坏文件）。

### Q10：如何彻底卸载本 Mod 或卸载 BepInEx？
- **仅卸载本 Mod**：先在游戏里把「临时仓库」中的植物放回花盆并保存 → 关闭游戏 → 删除 `<游戏根目录>\BepInEx\plugins\ZenGardenPlus.dll` 即可。
- **彻底卸载 BepInEx（恢复纯净原版）**：关闭游戏 → 删除游戏根目录下的 `BepInEx\`、`dotnet\`、`winhttp.dll`、`doorstop_config.ini`、`.doorstop_version`。

### Q11：遇到 Bug、游戏更新不兼容或闪退，如何反馈才能最快定位？
欢迎在本仓库的 **[Issues](https://github.com/NouchiRumashu/PVZRHGardenPlus/issues)** 发帖反馈，请在帖子中尽量提供以下4项信息：
1. 你的《植物大战僵尸融合版》具体版本号（例如 `4.3`）；
2. 本 Mod 版本号（例如 `v1.0.5`）；
3. 简述触发问题的操作步骤（最好附上游戏内截图）；
4. 附上 `<游戏根目录>\BepInEx\LogOutput.log` 和 `ErrorLog.log` 里的报错片段或完整文件。
