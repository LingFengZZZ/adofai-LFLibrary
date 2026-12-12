# LFLibrary 维护交接文档

本文面向下一位负责维护、修复或发布 LFLibrary 的开发者。请先阅读“当前状态”和“接手前检查”，再修改源码。本文记录的是仓库当前实现和已知边界，不把推测写成运行结果。

## 1. 项目概览

LFLibrary 是面向 **A Dance of Fire and Ice 3.3.1** 的 UnityModManager（UMM）Mod，用来替换“自定义关卡 > 库”的谱面浏览界面。

目标是保留原版谱面加载、选择和进入关卡流程，同时提供搜索、来源筛选、排序、收藏、个人标签、网格/转盘布局、谱面预览、简介、图标、文件夹、开始游玩、主题色和中英日韩界面语言。

项目已纳入 Git，远端为 `https://github.com/LingFengZZZ/adofai-LFLibrary`（默认分支 `main`）。入库内容为 `src/`、`tests/`、`assets/`、`dist/` 发布包与本文档；`build/`、`backups/`、`GamePath.local.txt` 由 `.gitignore` 排除。`backups/` 是有意保留的历史快照，不能用清理命令删除。

## 2. 当前版本和环境

| 项目 | 当前值 |
|---|---|
| Mod ID | `LFLibrary` |
| 当前版本 | `0.12.2` |
| 清单文件 | `Info.json` |
| 目标游戏 | A Dance of Fire and Ice `3.4.0`（3.3.1 的 API 全部保留） |
| 目标 UMM | `0.32.0` 或更高 |
| 平台 | Windows |
| C# | LangVersion `5` |
| 目标框架 | .NET Framework `4.7.2` |
| 编译器 | `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe` |
| 最新构建包 | `dist\LFLibrary-0.12.2.zip` |

`Info.json` 的关键配置：

```json
{
  "Id": "LFLibrary",
  "DisplayName": "LFLibrary",
  "Author": "LFLibrary",
  "Version": "0.12.2",
  "ManagerVersion": "0.32.0",
  "GameVersion": "3.4.0",
  "AssemblyName": "LFLibrary.dll",
  "EntryMethod": "LFLibrary.Main.Load"
}
```

## 2.1 水晶参考界面（0.12.x）

- 0.12.2 支持长谱名最多两行，并按实际字体宽度省略超长文字。谱师、曲师各占一行，优先在完整姓名边界省略，概要可滚动查看完整谱名与署名。

- 0.12.1 将谱面卡左侧的菱形改为单个真实谱面图标，右侧依次显示谱名、谱师和曲师。网格与概要沿用同一组件，难度仍可筛选并在概要中查看。
- 搜索、筛选、设置、概要、操作按钮和滑条统一采用冰白面、斜切边与冷蓝叠层，光敏警告保留红色。
- 主界面按 2048 × 1152 参考画幅绘制。四张谱面卡沿原有错位布局排列，滚轮和上下键仍平滑浏览整个结果集。
- 顶部「搜索与筛选」可切换分类、网格和排序并调整难度区间。Ctrl+F 可直接打开并聚焦搜索，右下「概要」包含当前谱面的预览、简介、统计、标签与收藏。
- 16:9 下铺满屏幕，其他画幅等比居中。首次升级默认展示参考图四卡视图，此后记住用户选择，原有收藏、标签与统计数据继续加载。

## 2.2 开放式转盘（0.11.x）

0.11.2 统一了设置、搜索和网格的视觉。设置居中显示，主题色板和语言菜单仍从原控件下方展开。搜索与筛选按钮、网格卡片和收藏按钮共用浅色斜切玻璃面，网格选中态沿用主题色。

0.11.1 的布局变更如下。

- 转盘卡片沿原有弧线排列，中央箭头伸入页面留白。设置和刷新使用中央图标，分类移到搜索框上方，返回入口移到顶栏。
- 「开始游玩」与「概要」采用两端收尖的六边形。键盘选择、滚轮阻尼和网格切换沿用转盘版交互。

## 2.3 水晶界面（0.10.0）

- 左侧谱面列表采用浅色切角卡片和菱形难度徽章。右侧用参考图中的水晶插画展示当前谱面，底部提供「开始游玩」和「概要」。卡片显示实际谱面和游戏难度。
- 「概要」中可滚动查看简介、查看数据记录、编辑标签、收藏谱面和打开所在文件夹。
- 背景选项继续控制界面的浅色底图，右侧水晶插画独立显示。

## 2.4 转盘选曲（0.11.0）

- 谱面卡沿垂直转盘排列，中心槽向右外凸、上下两端收向左侧；当前项固定停在中线。
- 滚轮步进以临界阻尼动画吸附到中央，连续滚动会合并目标步数。键盘上下键也沿用同一转盘运动和吸附逻辑。
- 点击非中央卡片会滚动到中心；中央项稳定后才更新预览与试玩目标。网格模式保留为可切换的浏览方式。

## 2.5 0.9.x 变更

- 滚轮灵敏度提高：谱面列表 42 → 96（约一格滚动一张卡片），简介区域 28 → 64（约三行）。
- 通关准度改为记录并显示 **X 精准度**（`scrMistakesManager.percentXAcc`），面板标签同步为“最佳X准度（mod）”；因 X 精准度与旧普通准度不可比，用户数据版本升到 3 并清空旧的 BestAccuracy。
- 简介诊断：选中谱面时记录“本地化/文件/索引”三条来源的长度与错误状态，用于定位长简介显示为空的问题。
- 加固死亡路径：统计用 Harmony 钩子全部 try/catch（异常绝不中断游戏死亡流程）；用户数据改为离开游戏场景后才写盘并复用 XmlSerializer；`Blocking` 增加场景校验，避免残留 UI 吞掉游戏输入；死亡/通关统计写日志便于定位。
- 兼容 ADOFAI 3.4.0：进入关卡不再强依赖该谱面已创建 CustomLevelTile（缺失时直接写 `levelToSelect` 再调 `EnterLevel`），并新增进入流程日志（tile/levels 数量、levelToSelect、EnterLevel 调用）。
- 修复统计口径：最佳准度按游戏原值（1.0 = 100%）乘以 100 显示，此前少乘导致 1.06% 这类错误；最佳判定改为通关时的判定档位（宽判 / 标判 / 严判，取最严一次），旧记录中的判定值自动清零。
- 磨砂补全：设置/统计弹窗的全屏遮罩、详情预览框也改为磨砂；至此所有面板、按钮、卡片、输入框、下拉均为玻璃质感（癫痫警告条保持红色警示）。
- 控件改为玻璃拟态：冷白 10% 填充 + 1px 浅色描边，选中项用主题色着色；分隔线同步改浅色，不再是深灰底块。
- 控件底色改为蓝灰半透明（Surface 透明度 0.45、输入框 0.50），不再是一块中性灰；选中项仍按主题色着色。
- 背景模糊度下调：预模糊宽度 96 → 192（约减半），磨砂更通透。
- 新增磨砂玻璃界面：内置两张背景（山景 / 抽象），面板用“圆角遮罩 + 预模糊背景副本 + 半透明填充”实现磨砂；设置页可循环切换背景或关闭为纯色。
- 磨砂覆盖补齐：顶栏、卡片、按钮、输入框改为半透明，语言下拉也加磨砂层；此前只有内容区/侧栏/详情/设置卡片有磨砂。
- 圆角加大：圆角半径约 4.5 → 10（1px 抗锯齿，九宫格边距 6 → 12），面板与按钮更圆滑。
- 谱面详情新增“数据记录”按钮与面板：游玩次数、通关次数、死亡次数、最少死亡、最佳准度、最佳判定；游玩次数同时显示在按钮外与按钮内。
- 统计优先读取游戏默认存档（`CustomWorld_<hash>_Attempts/_MinDeaths`，与 `scnCLS.DisplayLevel` 同一套 `Persistence` 接口）；通关/死亡/准度/判定由 mod 记录，无记录显示“mod未记录”。
- 主题配色改为下拉面板：色轮（色相/饱和度）+ 明度 + R/G/B 滑条 + 30 色板，互相同步，点击预设不再关闭面板。
- 新增难度区间双端点滑块，轨道使用难度配色渐变，筛选值保存在 `Settings.xml`。
- 设置页“图标颜色”下方新增两张对比截图（左关、右开），作为嵌入资源打包进 DLL。
- 预览图改为完整等比显示：预览框按图片比例自适应，整张图完整填满相框，不裁剪、不拉伸。
- 光敏感癫痫警告移到“打开所在文件夹”下方，深红底、红色描边、加粗并缓慢脉动。
- 分类筛选按钮移除图标，改为纯文字。
- 修复：收藏后列表滚回顶部；光敏感警告被硬编码文本覆盖；`LocalizedDescription` 缺少异常保护；文件夹仍读取谱面文件简介；难度滑块 10–10 重叠后无法调整；颜色下拉点击后被遮罩关闭。
- 修复：旧版设置迁移一直失败——`LegacySettings` 原为 internal 类中的嵌套类型，XmlSerializer 动态程序集无法访问其构造函数，现提升为顶层公共类。
- `build.ps1` 增加 UTF-8 BOM 并改用正斜杠 ZIP 条目，Windows PowerShell 5.1 可直接执行且产物符合 ZIP 规范。

## 3. 接手前检查

开始修改前先确认：

1. 当前工作目录是 `E:\ADOFAI\ADOFAILEVELMOD`，或使用你自己的绝对路径替换本文示例。
2. `Info.json`、`README.md` 和源码版本是否一致。
3. 是否有未记录的用户修改。仓库已有 Git 历史，`git status` 应干净；本地 `backups/` 仍未入库，清理快照前先确认提交确实推送到了远端。
4. 游戏是否正在运行。运行时不要执行 `-Install`，否则旧 DLL 可能被占用。
5. 游戏依赖是否存在：`Assembly-CSharp.dll`、`UnityEngine.UI.dll`、`UnityModManager\UnityModManager.dll` 和 `UnityModManager\0Harmony.dll`。
6. 修改前是否创建了新的 `backups\before-功能名-时间戳` 快照。

推荐复制本次会修改的源码、测试、构建脚本、`Info.json` 和 `README.md` 到新备份目录。不要删除历史备份。

## 4. 已实现功能

### 4.1 界面和输入

- UMM 入口为 `LFLibrary.Main.Load`。
- F8 打开/关闭 LFLibrary；Esc 按设置页、语言菜单、主界面的层级返回。
- 右上角按钮返回原版界面。
- UMM 面板提供自动打开新版界面和手动打开/返回按钮。
- 使用独立 ROOT Canvas，不使用 `DontDestroyOnLoad`。
- `LibraryUI` 挂在当前 `scnCLS` 场景对象上，场景退出时释放自身资源。
- 独立 `EventSystem` 由 `LibraryUI.OnDestroy` 销毁。

### 4.2 谱面浏览

- 从原版 `scnCLS.loadedLevels` 获取已加载谱面。
- 来源筛选：全部、创意工坊、本地谱面、收藏。
- 搜索标题、艺术家、谱师、个人标签。
- 排序标题、艺术家、谱师、难度、最近游玩。
- 网格/列表布局。
- 虚拟化卡片，只创建当前可见区域附近的 UI。
- 卡片支持选择、双击开始游玩和收藏。
- 文件夹可以进入浏览范围，但不会作为普通谱面进入游戏。

### 4.3 主题和语言

- 设置页输入 HEX 主题色，另有四个预设色。
- 主题覆盖按钮、导航、滚动条、输入框、焦点线、选择指示条、卡片和强调文字。
- 主题保存在 UMM `Settings.xml`，重启后重新创建 `UIFactory`。
- 支持跟随系统、简体中文、English、한국어、日本語。
- 语言选择是下拉菜单，支持当前项标记、点击外部关闭和 Esc 关闭。

### 4.4 图标和预览图

图标和详情预览是两条独立路径：

- `previewIcon`：列表、网格和详情中的谱面图标。
- `previewImage`：详情区域的预览图片。

设置页的“图标颜色”由 `Settings.IconColors` 控制，默认值为 `true`：

- 打开：`GameBridge.RenderTrackIcon` 使用谱面的 `previewIconColor`，并借用原版 `scrBlur` 的处理参数生成独立输出。
- 关闭：`ColorTrackIcons` 直接显示 `previewIcon` 源文件样式。
- 两种结果分开缓存，切换开关不会修改源图片。
- Mod 只销毁自己创建的 `Texture2D`、`RenderTexture` 和临时材质。
- 每帧最多处理一个图标配色任务，避免滚动时一次性创建大量 RenderTexture。

原版图标处理的静态检查结论：`CustomLevelTile.ProcessIconTexture` 会调用 `scrBlur.UpdateTexture`。相关 Evidence：

```text
ev_56aa068e88c6f1058adb12135e4067ac6552e924abc6c468c9a2eb7ea828242b
```

这是静态分析证据，不代表已经完成游戏内画面验收。

### 4.5 简介显示

简介来源优先级如下：

1. 原版本地化词条：`workshop.<谱面Key>.description`。
2. 谱面文件的 `settings.levelDesc`。
3. 原版索引中的有效简介。
4. 读取中、读取失败或确实没有简介的提示。

这是处理中文简介问题时最重要的约定。

Disk Failure 谱面（ID `3371823581`）是已知案例：其 `main.adofai` 的 `settings.levelDesc` 只有一个空格，但原版截图中的中文来自 `workshop.3371823581.description`。因此只读取 `levelDesc` 会错误显示“暂无简介”。

`GameBridge.LocalizedDescription` 调用游戏的 `RDString.GetWithCheck` 查询已加载本地化表，不访问 Steam 网页、不发起网络请求、不临时切换游戏语言。

文件回退由 `DescriptionCache` 和 `LevelDescriptionReader` 负责：

- 后台读取文件，避免阻塞 Unity 主线程。
- 只读取根对象的 `settings.levelDesc`，不解析巨大的 `actions` 数组。
- 兼容 UTF-8 BOM、Unicode 转义、旧谱面中的实际 CR/LF/tab、注释和尾逗号。
- 支持 `main.adofai`、唯一 `.adofai` 文件、无扩展名子谱面键和索引目录内的绝对文件键。
- 目录外路径会被拒绝。
- 文件有正文时优先于索引占位文字，例如“暂无简介”。
- 日志只记录 Key、文件路径和正文长度，不记录完整简介正文。

简介使用独立 `ScrollRect`，长简介可滚动，切换谱面后回到顶部。`UIFactory.SetDescriptionText` 会按实际字符覆盖选择字体，中文、韩文、日文和混排文本不依赖当前界面语言。

## 5. 源码结构

```text
E:\ADOFAI\ADOFAILEVELMOD\
├─ src\
│  ├─ Main.cs                    UMM 入口、启停、Harmony 补丁
│  ├─ LibraryUI.cs               主界面、设置页、卡片和游玩行为
│  ├─ LibraryModel.cs            搜索、排序、路径安全和简介来源选择
│  ├─ GameBridge.cs              ADOFAI 私有 API、本地化和原版图标适配
│  ├─ ColorTrackIcons.cs         源图/原版配色图标切换和缓存
│  ├─ PreviewImageCache.cs       previewImage 异步读取和纹理缓存
│  ├─ DescriptionCache.cs        简介异步读取缓存
│  ├─ LevelDescriptionReader.cs  settings.levelDesc 流式读取器
│  ├─ UIFactory.cs               控件创建、主题和字体处理
│  ├─ Localization.cs            中英韩日文案
│  ├─ Settings.cs                UMM 设置
│  ├─ UserDataStore.cs           独立用户数据和原子保存
│  ├─ MigrationStore.cs          旧版设置迁移
│  ├─ ReferenceLayout.cs          参考画幅与谱面槽位计算
│  └─ GlassHighlight.cs           高光装饰
├─ tests\
│  ├─ ModelTests.cs              逻辑、布局和简介来源测试
│  ├─ SettingsTests.cs           设置 XML、主题和语言测试
│  ├─ DescriptionTests.cs        文件简介回退测试
│  └─ run.ps1                    编译并运行测试
├─ build.ps1                     编译、测试、打包、安装
├─ LFLibrary.csproj              Visual Studio/MSBuild 项目配置
├─ Info.json                     UMM 清单和版本来源
├─ README.md                     本交接文档
├─ build\                       临时编译输出
├─ dist\                        发布 ZIP
└─ backups\                     历史快照和安装备份
```

### 5.1 `Main.cs`

负责读取设置、迁移旧数据、验证游戏 API、创建 `LibraryUI`、注册 UMM 生命周期和 Harmony 补丁。

输入补丁只在新版库界面打开时阻止原版库导航、暂停菜单和星球输入。不要扩大拦截范围；刷新、预览、Steam 回调和真正进入游戏必须继续由原版处理。

### 5.2 `LibraryUI.cs`

负责 UI 创建、布局、索引刷新、筛选排序、虚拟化卡片、选择、收藏、简介、图标、主题、设置和游玩。

新增控件时应通过 `UIFactory` 创建，并确保：

- 添加正确的 `ThemeRole`。
- `Selectable.colors` 的普通、悬停、按下、选中和禁用状态随主题刷新。
- 新文字进入 `Localization.Text`，至少补齐中英韩日。
- 不在刷新循环中写死主题色。

### 5.3 `GameBridge.cs`

这是游戏私有 API 的唯一适配层。当前依赖 `scnCLS.category`、`loadedLevelDirs`、`loadedLevelTiles`、`isWorkshopLevel`、`loadedLevelIsDeleted`、`levelToSelect`，以及 `loadedLevels` 和原版 `SelectLevel`/`EnterLevel`。

关键方法：

- `Validate`：检查私有 API 是否仍存在。
- `Snapshot`：生成 `LevelRecord`。
- `TrackTile`：取得原版 `CustomLevelTile`。
- `LocalizedDescription`：查询 `workshop.<key>.description`。
- `RenderTrackIcon`：使用原版 `scrBlur` 参数生成独立彩色图标。
- `Select` / `Play`：继续走原版选择和进入关卡流程。

游戏更新后如果出现谱面为空、简介异常、图标配色失败或无法进入关卡，先检查这里，不要把反射代码散落到 `LibraryUI`。

### 5.4 `LibraryModel.cs`

不依赖 Unity 场景的逻辑包括：

- `Query`：来源筛选、搜索、排序。
- `Plain` / `Normalize`：普通文本清理和搜索规范化。
- `DescriptionText`：简介专用格式清理，不能用任意 `<...>` 正则替代。
- `IsDescriptionPlaceholder` / `ChooseDescription`：简介来源优先级。
- `SafeAssetPath`：拒绝绝对路径和目录穿越。
- `Columns` / `VisibleRange`：虚拟化布局计算。

### 5.5 `ColorTrackIcons.cs` 和 `PreviewImageCache.cs`

`PreviewImageCache` 负责后台文件读取、Unity 主线程解码、容量限制和纹理释放。`ColorTrackIcons` 使用源图缓存和配色缓存两套缓存，当前各自容量为 96。

不要把原版 `CustomLevelTile.image`、`blur.destTexture` 或原版材质直接存入 Mod 生命周期。它们由游戏拥有，场景刷新时可能被替换或销毁。

### 5.6 `Settings.cs`、`UserDataStore.cs` 和 `MigrationStore.cs`

- `Settings.cs`：自动打开、布局、图标颜色、语言、主题色和旧版 `Levels`。
- `UserDataStore.cs`：收藏、标签、最近游玩和游玩次数。
- `MigrationStore.cs`：从当前 Mod、旧 `LFlibrary` 和旧 `GlassLibrary` 读取旧版设置。

## 6. 数据文件位置和兼容性

### 6.1 UMM 设置

UMM 设置由 `UnityModManager.ModSettings.Save` 保存，通常在 Mod 目录的 `Settings.xml` 中。`Settings.IconColors` 默认值为 `true`；旧 XML 没有该字段时会保留类字段初始值，因此旧用户默认启用原版图标配色。

### 6.2 独立用户数据

运行时路径：

```text
Application.persistentDataPath\LFLibraryUserData.xml
```

Windows 通常是：

```text
C:\Users\<用户名>\AppData\LocalLow\7th Beat Games\A Dance of Fire and Ice\LFLibraryUserData.xml
```

主要字段：`Levels[].Key`、`Favorite`、`Tags`、`LastPlayed`、`PlayCount` 和 `LastLevelKey`。

保存流程使用 `.tmp` 临时文件，优先 `File.Replace`，失败后回退到覆盖复制。不要把收藏和标签放回 Mod 目录。

### 6.3 旧版迁移

启动时依次尝试当前 Mod 目录、同级 `LFlibrary` 目录和同级 `GlassLibrary` 目录的 `Settings.xml`。迁移成功后写入独立用户数据，再清空当前设置中的旧 `Levels`。

## 7. 构建和安装

### 7.1 游戏目录发现

`build.ps1` 按以下顺序查找游戏目录：命令行 `-GamePath`、根目录 `GamePath.local.txt`、常见 Steam 路径和 `libraryfolders.vdf`。

推荐创建未提交的 `GamePath.local.txt`：

```text
E:\Steam\Steam\steamapps\common\A Dance of Fire and Ice
```

### 7.2 编译、测试和打包

```powershell
.\build.ps1 -Test
```

脚本会检查依赖、编译 `src\*.cs`、复制清单和 README、生成 `dist\LFLibrary-<版本>.zip`，然后执行测试。

指定游戏目录：

```powershell
.\build.ps1 -GamePath "E:\Steam\Steam\steamapps\common\A Dance of Fire and Ice" -Test
```

### 7.3 安装

必须先退出游戏：

```powershell
.\build.ps1 -GamePath "E:\Steam\Steam\steamapps\common\A Dance of Fire and Ice" -Test -Install
```

安装会备份已有 `Mods\LFLibrary`，复制新的 DLL 和清单，必要时迁移旧 `GlassLibrary\Settings.xml`，并归档旧 `Mods\GlassLibrary` 以避免 UMM 重复加载。

### 7.4 发布包内容

顶层目录必须是 `LFLibrary`：

```text
LFLibrary\Info.json
LFLibrary\LFLibrary.dll
LFLibrary\LFLibrary.pdb
LFLibrary\README.md
```

版本号、ZIP 文件名和 ZIP 内清单版本必须一致。

## 8. 测试

直接运行：

```powershell
.\tests\run.ps1 -ManagedPath "E:\Steam\Steam\steamapps\common\A Dance of Fire and Ice\A Dance of Fire and Ice_Data\Managed"
```

最近一次 0.8.7 构建通过 67 项模型/来源选择检查、43 项设置/语言检查和 17 项简介文件回退检查，共 127 项。

`ModelTests.cs` 覆盖搜索、筛选、排序、路径安全、简介来源优先级、难度颜色、虚拟化范围、布局边界和 10,000 条谱面排序。

`SettingsTests.cs` 覆盖主题色、语言、网格设置、旧 XML 缺省值、`IconColors` 默认开启和两种状态的保存/重读。

`DescriptionTests.cs` 覆盖 UTF-8 BOM、中文/日韩混排、Unicode 转义、格式标签、旧换行、注释、尾逗号、`settings.levelDesc`、子谱面路径、目录外路径和多文件目录。

自动化测试不能证明 UMM 注入、原版本地化表是否已加载、Unity/GPU 最终渲染、真实字体、暂停状态、Steam/DLC 和实际进入关卡行为。

## 9. 游戏内验收

1. 退出 ADOFAI。
2. 用 UMM 安装 `dist\LFLibrary-0.8.7.zip`。
3. 确认 UMM 只有一个 `LFLibrary` 条目，并在 `Player.log` 中确认版本号。
4. 进入“自定义关卡 > 库”，按 F8 打开。
5. 检查搜索、筛选、排序、收藏、标签、文件夹和开始游玩。
6. 修改主题色，检查按钮、滚动条、输入框焦点线和 F8 启动按钮。
7. 切换“图标颜色”，检查黑色轮廓图和照片式彩色图的两种效果。
8. 检查纯中文、混排、长简介和空简介。
9. 检查 Disk Failure（ID `3371823581`），确认简介日志出现 `workshop.3371823581.description` 命中。
10. 修改语言后关闭并重新打开设置。
11. 退出并重新启动游戏，确认主题、语言、图标颜色、收藏和标签保留。

## 10. 日志和故障排查

日志通常位于：

```text
C:\Users\<用户名>\AppData\LocalLow\7th Beat Games\A Dance of Fire and Ice\Player.log
```

### Mod 没有加载或版本过旧

检查 `Info.json` 的入口字段、安装路径、DLL 名称、UMM 重复条目和日志中的实际版本。不要只看 `dist` 文件名；还要检查游戏 `Mods\LFLibrary\Info.json`。

### 简介仍显示“暂无简介”

先确认加载版本，再检查：

```text
简介来源=原版本地化 / 词条=workshop.<ID>.description / 正文长度=...
```

对于 Disk Failure，必须确认 ID 为 `3371823581`，且原版本地化表已加载。没有本地化命中时，再检查：

```text
简介文件核对：<目录> / 文件=<实际路径> / 正文长度=...
```

`levelDesc` 为空不代表原版没有简介。

### 游戏更新后谱面为空

先检查 `GameBridge.Validate`、`scnCLS.category`、`loadedLevelDirs`、`loadedLevelTiles`、`loadedLevelIsDeleted`、`loadedLevels` 和 `GenericDataCLS` 字段。不要只修改 UI 的空列表提示。

### 图标变灰、纯黑或不显示

关闭“图标颜色”应显示源图，打开应使用 `previewIconColor` 和原版 `scrBlur` 参数。日志中的“图标配色失败”表示会回退到源图。不要缓存或销毁原版卡片的临时 RenderTexture。

### 主题重启后恢复蓝色

检查 `Settings.ThemeHex` 保存、`LibraryUI.Initialize` 创建 `UIFactory` 的参数、新控件 `ThemeRole` 和 `Selectable.colors` 全状态刷新。

### 鼠标拖动或图标加载闪烁

检查同一 Key 的卡片 `Bind` 是否清空已显示纹理，检查 `ColorTrackIcons.Tick` 是否在主线程运行，以及是否重复启动读取任务或每帧重置失败状态。

## 11. 当前未完成事项

不要在发布说明中把以下内容写成已完成：

1. 删除详情区域独立 `detailIcon`：当前仍存在详情图标。
2. 实际游戏内游玩时长：当前只保存 `PlayCount`，没有 `PlayTimeSeconds`。
3. 真实游戏内全量验收：自动化检查通过不代表所有 Unity、GPU、字体、暂停、Steam 行为已验收。
4. 所有语言资源的本地化词条覆盖：当前按运行时 `RDString.GetWithCheck` 查询，结果取决于游戏当前加载的语言资源。

## 12. 后续开发建议

### 删除详情图标

只删除 `LibraryUI` 中详情区域的 `detailIcon` 字段、创建、布局和应用调用。不要删除 `ColorTrackIcons` 或卡片 `Card.icon`。

### 实现游玩时长

建议新增：

```csharp
public long PlayTimeSeconds;
```

在 `Main` 中从 `LibraryUI.Play` 设置待追踪 Key；进入 `scnGame.instance` 且 `ADOBase.controller.gameworld == true` 后累计；暂停、加载、菜单、编辑器和库界面不计时；离开游戏场景或退出 Mod 时保存。

### 游戏 API 更新

先更新 `GameBridge.Validate`，再检查 `Snapshot`、`Select`、`Play`、`RDString.GetWithCheck`、`CustomLevelTile` 和 `scrBlur`。然后运行自动化测试并做真实游戏验收。

## 13. 发布前清单

- [ ] 源码、`Info.json`、README 版本一致。
- [ ] 创建本轮修改前的 `backups\before-...` 快照。
- [ ] `build.ps1 -Test` 通过。
- [ ] ZIP 名称、内部清单版本一致。
- [ ] ZIP 内存在 DLL、清单、PDB 和 README。
- [ ] 没有把 `GamePath.local.txt`、用户数据或游戏目录文件打进发布包。
- [ ] 游戏退出后才执行 `-Install`。
- [ ] UMM 没有重复旧 Mod 条目。
- [ ] 已检查日志中的实际加载版本。
- [ ] 已区分自动化测试和游戏内验收结果。
- [ ] 发布说明没有声称未完成事项已完成。

## 14. 用户安装说明

1. 退出 ADOFAI。
2. 将 `dist\LFLibrary-<版本>.zip` 拖入 UMM 安装，或使用构建脚本的 `-Install`。
3. 启用 `LFLibrary`。
4. 进入“自定义关卡 > 库”。
5. 按 F8 打开新版界面。

升级不会删除：

```text
Application.persistentDataPath\LFLibraryUserData.xml
```

当前 0.8.7 仍显示游玩次数；游玩时长功能需要后续版本实现。
