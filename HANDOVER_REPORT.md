# LFLibrary 全面交接技术报告

| 项目 | 内容 |
|---|---|
| 报告生成时间 | 2026-10-22 21:43 +08:00 |
| 仓库路径 | `E:\ADOFAI\ADOFAILEVELMOD` |
| 代码基线 | `0.8.7` |
| 最新发布包 | `dist\LFLibrary-0.8.7.zip` |
| 目标游戏 | A Dance of Fire and Ice `3.3.1` |
| 目标 UMM | `0.32.0+` |
| 报告性质 | 维护交接、现状审计、风险清单、验收指南 |
| 配套文档 | `README.md` |

> 本报告比 README 更详细，重点记录“为什么这样实现”“哪些已经验证”“哪些还没有验证”“下一位接手者最容易踩的坑”。报告中的事实均来自当前工作区源码、构建产物、游戏安装目录或日志；推断和待验证项会明确标出。

---

## 0. 先看这里

### 0.1 最重要的一件事

当前存在版本错位：

- 源码和 `Info.json`：`0.8.7`
- 最新 ZIP：`dist\LFLibrary-0.8.7.zip`
- 游戏实际安装目录：`0.8.6`
- 当前 `Player.log` 也显示加载 `0.8.6`

因此，任何针对 `0.8.7` 的问题复现，都必须先确认游戏实际加载的是 `0.8.7`，否则测试对象仍然是旧 DLL。

### 0.2 当前没有正在运行的游戏

报告生成时未检测到 `A Dance of Fire and Ice` 进程。因此可以安全构建，但不能据此宣称已经完成游戏内验收。

### 0.3 当前明确不能声称已完成的内容

1. `0.8.7` 的游戏内验收。
2. Disk Failure（ID `3371823581`）在 `0.8.7` 下的最终画面验证。
3. 所有语言下 `workshop.<ID>.description` 词条都存在。
4. 图标颜色开关、原版 `scrBlur` 输出在所有显卡/分辨率下的最终视觉效果。
5. 实际游玩时长功能；当前仍只有 `PlayCount`。
6. 删除详情区域独立图标；当前详情图标仍存在。

### 0.4 日志中的异常不要误判

当前 `Player.log` 有一段空引用异常，堆栈属于：

```text
CREPLAY.NotificationManager+<FadeOutText>d__10.MoveNext()
UnityEngine.Behaviour.set_enabled
```

这不是 `LFLibrary` 的堆栈。不要把它直接归因于本 Mod。

---

## 1. 阅读顺序和证据口径

建议按以下顺序阅读：

1. 本报告第 0～3 节：确认版本、环境和接手边界。
2. 第 4～7 节：理解源码和运行架构。
3. 第 8～9 节：理解最容易出问题的简介和图标流程。
4. 第 10～15 节：构建、测试、发布。
5. 第 16～18 节：当前运行证据、风险和历史。
6. 第 19～22 节：恢复工作、调试、验收、发布清单。

本报告使用以下标记：

- **事实**：已从源码、文件、构建产物或日志直接读取。
- **推断**：根据代码逻辑或平台行为得出，但未做运行时观察。
- **待验证**：必须启动游戏、切换场景或查看渲染结果才能确认。

---

## 2. 项目身份和目标

### 2.1 这是什么

LFLibrary 是一个 UnityModManager Mod，用独立 Canvas 替换 ADOFAI“自定义关卡 > 库”的浏览界面。

它不重新实现谱面加载器，而是从原版 `scnCLS` 读取已加载谱面索引，再把选择/进入关卡交回原版方法。

### 2.2 核心目标

- 保留原版谱面加载、DLC、存档和 Steam 相关行为。
- 提供更高效的搜索、筛选、排序、收藏和个人标签。
- 支持大量谱面下的虚拟化浏览。
- 支持主题、语言、图标颜色和简介显示。
- 升级 Mod 时不丢用户收藏和标签。

### 2.3 目标环境

- Windows。
- ADOFAI 3.3.1。
- UMM 0.32.0+。
- Unity Mono 运行时。
- C# 5 语法。
- .NET Framework 4.7.2。

项目使用 C# 5，不能直接使用字符串插值、模式匹配、局部函数、`nameof`、表达式体属性等较新语法。新代码应先看 `LFLibrary.csproj` 的 `LangVersion`。

---

## 3. 当前仓库状态快照

### 3.1 版本和环境

| 项 | 值 |
|---|---|
| `Info.json.Version` | `0.8.7` |
| `AssemblyName` | `LFLibrary.dll` |
| `EntryMethod` | `LFLibrary.Main.Load` |
| 最新 ZIP | `dist\LFLibrary-0.8.7.zip`，90759 字节 |
| 最新 ZIP SHA-256 | `1C296B1BCF762EE044C672385008F067946A9AD0BD77D2C0F5BDC961C3D067CE` |
| `build\LFLibrary\LFLibrary.dll` SHA-256 | `21C4C1155F6096E0A6852C096DDF8988CCA8D68DB6E2FE3DF41C2525CB89F7FC` |
| 当前已安装版本 | `0.8.6` |
| 已安装 DLL SHA-256 | `CC84A066AB84CE4D7E89D57D4570E86E651682A9BCF1042ABCEA72F39534D237` |
| 游戏进程 | 报告时未运行 |

### 3.2 已安装目录状态

```text
E:\Steam\Steam\steamapps\common\A Dance of Fire and Ice\Mods\LFLibrary
├─ Info.json                    0.8.6
├─ LFLibrary.dll                89600 字节，旧于当前 build DLL
├─ LFLibrary.dll.9243.cache     UMM 缓存文件
├─ LFLibrary.dll.9243.cache.pdb
├─ LFLibrary.pdb
├─ README.md                    24705 字节，与工作区 README 不同
└─ Settings.xml                 当前用户配置
```

已安装 `README.md` 和工作区 `README.md` 大小不同，进一步说明安装目录不是当前工作区快照。

### 3.3 当前用户设置快照

已安装 `Settings.xml` 当前值：

| 设置 | 值 |
|---|---|
| `AutoOpen` | `true` |
| `Grid` | `false` |
| `IconColors` | `true` |
| `Sort` | `3`（难度排序） |
| `Language` | `0`（跟随系统） |
| `ThemeHex` | `#9B8CFF` |
| `Levels` | 空 |

这些是用户环境状态，不是源码默认值。源码默认值是 `Grid = true`、`Sort = 0`、`ThemeHex = #61B7E8`。

### 3.4 当前日志状态

日志路径：

```text
C:\Users\<用户名>\AppData\LocalLow\7th Beat Games\A Dance of Fire and Ice\Player.log
```

当前日志事实：

- 第 107 行显示 `[LFLibrary] Version '0.8.6'. Loading.`
- `LFLibrary` 正常启用。
- 索引日志显示约 183 条谱面。
- 有简介文件核对日志。
- 有旧记录迁移失败警告：

```text
[LFLibrary] [Warning] 读取旧版用户记录失败：There is an error in XML document (2, 2).
```

该警告是 **待处理问题**。当前可见的两个 `Settings.xml` 都能被 PowerShell XML 解析器读取，因此失败原因尚未确定。可能是时序、旧候选文件、XML 反序列化类型不匹配或历史文件残留。它不会阻止 Mod 启用，但下一位维护者应复现并消除。

---

## 4. 仓库文件和代码规模

### 4.1 源码规模

| 文件 | 行数 | 大小 | 主要职责 |
|---|---:|---:|---|
| `src\LibraryUI.cs` | 1006 | 58833 | UI、输入、筛选、卡片、设置、简介、游玩 |
| `src\UIFactory.cs` | 386 | 20579 | 控件、主题、字体、状态色 |
| `src\LevelDescriptionReader.cs` | 186 | 9464 | 流式读取 `settings.levelDesc` |
| `src\LibraryModel.cs` | 155 | 8979 | 搜索、排序、路径安全、简介来源 |
| `src\GameBridge.cs` | 153 | 7997 | 游戏 API 和原版图标/本地化适配 |
| `src\Main.cs` | 142 | 6033 | UMM 入口和 Harmony 补丁 |
| `src\Localization.cs` | 101 | 11840 | 中英韩日文案 |
| `src\UserDataStore.cs` | 103 | 4362 | 用户数据 XML |
| `src\ColorTrackIcons.cs` | 85 | 3696 | 源图/配色图标缓存 |
| `src\PreviewImageCache.cs` | 80 | 3379 | 详情预览图缓存 |
| `src\MigrationStore.cs` | 46 | 1839 | 旧版设置迁移 |
| `src\DescriptionCache.cs` | 40 | 1749 | 简介后台任务缓存 |
| `src\Settings.cs` | 39 | 1119 | UMM 设置模型 |
| `src\GlassHighlight.cs` | 25 | 849 | 窗口高光装饰 |
| `src\WindowLayout.cs` | 23 | 889 | 逻辑布局尺寸 |

### 4.2 测试规模

| 文件 | 行数 | 用途 |
|---|---:|---|
| `tests\ModelTests.cs` | 95 | 模型、布局、简介来源 |
| `tests\SettingsTests.cs` | 80 | 设置 XML、主题、语言 |
| `tests\DescriptionTests.cs` | 76 | 文件读取、旧格式兼容 |
| `tests\run.ps1` | 约 30 | 编译并串行运行三组测试 |

### 4.3 构建产物和历史包

`dist` 当前包含：

- `LFLibrary-0.7.3.zip`
- `LFLibrary-0.8.0.zip`
- `LFLibrary-0.8.1.zip`
- `LFLibrary-0.8.2.zip`
- `LFLibrary-0.8.3.zip`
- `LFLibrary-0.8.4.zip`
- `LFLibrary-0.8.5.zip`
- `LFLibrary-0.8.6.zip`
- `LFLibrary-0.8.7.zip`

`backups` 中包含多轮源码快照和安装备份。项目没有 Git，因此这些目录是主要恢复依据。

---

## 5. 总体运行架构

```text
UMM
 └─ Main.Load
     ├─ 读取 Settings
     ├─ 读取/迁移 UserData
     ├─ GameBridge.Validate
     ├─ 注册 OnToggle / OnUpdate / OnGUI / OnSaveGUI / OnUnload
     └─ 启用时安装 Harmony 补丁

Unity 场景
 └─ scnCLS.instance
     └─ Main.Update 每约 0.4 秒检查
         └─ LibraryUI.Initialize
             ├─ UIFactory
             ├─ ColorTrackIcons
             ├─ PreviewImageCache
             ├─ DescriptionCache
             ├─ Build UI
             └─ Update / Layout / Query / Draw

游戏数据
 ├─ scnCLS.loadedLevels
 ├─ scnCLS.loadedLevelDirs
 ├─ scnCLS.loadedLevelTiles
 ├─ scnCLS.isWorkshopLevel
 ├─ scnCLS.loadedLevelIsDeleted
 └─ RDString 本地化表
```

核心原则：

1. 不接管原版谱面加载。
2. 不复制原版临时纹理到 Mod 生命周期。
3. 不把收藏和标签放回 Mod 安装目录。
4. 游戏私有 API 只集中在 `GameBridge`。
5. 没有运行时证据时，不宣称游戏内已验证。

---

## 6. 生命周期逐段说明

### 6.1 `Main.Load`

顺序：

1. 保存 `ModEntry`。
2. 根据 `Application.systemLanguage` 设置 `Localization.SystemLanguageCode`。
3. 读取 UMM `Settings`。
4. 加载 `LFLibraryUserData.xml`，同时读取旧版 `Settings.xml` 进行合并。
5. 如果旧 `Settings.Levels` 非空且独立数据保存成功，清空旧字段并保存。
6. 把 `Settings.Sort` 限制在 0～4。
7. 调用 `GameBridge.Validate()`。
8. 注册 UMM 生命周期。

如果 `GameBridge.Validate()` 失败，`Load` 返回 `false`，UMM 不会启用 Mod，原版界面保留。

### 6.2 `Main.Toggle`

启用时：

1. 查找旧 ID `LFlibrary` 和 `GlassLibrary`，避免同时启用两个版本。
2. 创建 Harmony 实例并 `PatchAll`。
3. 设置 `enabled = true`。

禁用时：

1. 关闭并销毁 `LibraryUI`。
2. 清除静态 `UI` 引用。
3. `UnpatchAll`。

### 6.3 `Main.Update`

每约 0.4 秒检查一次：

```text
if (!enabled || Time.unscaledTime < nextCheck) return;
var scene = scnCLS.instance;
if (!scene || UI) return;
UI = scene.gameObject.AddComponent<LibraryUI>();
UI.Initialize(scene);
```

创建失败时会销毁 UI 并把 `enabled` 设为 false，避免每帧重复报错。

### 6.4 `Main.Unload`

保存设置与用户数据，再调用 `Toggle(false)`。

### 6.5 `LibraryUI` 生命周期

- `Initialize`：创建 UI 工厂、图标缓存、预览缓存，构建界面。
- `Update`：检测场景、F8、索引刷新、布局、缓存 Tick、简介刷新、输入。
- `Close`：隐藏 Canvas，恢复原版界面，保存数据和用户数据。
- `OnDestroy`：释放图标缓存、预览缓存、简介缓存、协程、Canvas、EventSystem 和 UI 工厂。

`LibraryUI` 不是 `DontDestroyOnLoad`，不要把它改成常驻对象，否则场景退出后可能保留失效的 `scnCLS` 引用。

---

## 7. Harmony 补丁和输入隔离

### 7.1 `LibraryInputPatch`

补丁对象：`scnCLS.Update`

当 `Main.Blocking` 为 true 时，临时把 `optionsPanels.searchMode` 设为 true，阻止原版库导航输入；Postfix/Finalizer 恢复原值。

### 7.2 `OptionsInputPatch`

补丁对象：`OptionsPanelsCLS.LateUpdate`

新版库界面打开时跳过原版选项面板更新。

### 7.3 `PlanetInputPatch`

补丁对象：`scrPlayer.ValidInputWasTriggered`

新版库界面打开时返回 false，避免键盘/鼠标输入落到星球。

### 7.4 `PauseInputPatch`

补丁对象：`PauseMenu.Update`

新版库界面打开时暂停菜单不响应。

### 7.5 `LibraryRefreshPatch`

补丁对象：`scnCLS.CreateFloors`

原版重建楼层后调用 `Main.UI.MarkDirty()`，触发索引刷新。

### 7.6 `Main.Blocking`

```csharp
enabled && UI && (UI.IsOpen || Time.frameCount <= UI.InputCooldownFrame)
```

关闭界面后的下一帧仍拦截输入，防止关闭界面的点击/按键穿透到原版场景。

不要为了修一个输入问题直接把所有 Harmony 补丁扩大到全局，否则会影响原版谱面浏览和进入关卡。

---

## 8. UI 架构和控件细节

### 8.1 Canvas

- 主 UI Canvas：`LFLibrary.UI`，sorting order 200。
- 启动按钮 Canvas：`LFLibrary.Launcher`，sorting order 201。
- CanvasScaler 参考分辨率 `1440x900`。
- `ScreenMatchMode.Expand`。
- `pixelPerfect = true`。
- Canvas 是 ROOT Canvas，不挂在 `scnCLS` 世界坐标 Canvas 下。

### 8.2 主布局

`WindowLayout` 计算：

```text
Width = min(1280, canvasWidth - 96)
Height = min(800, canvasHeight - 96)
DetailWidth = 460
DetailHeight = Height - 132
BrowserWidth = Width - 248 - 460 - 40
ViewportHeight = Height - 312
DescriptionHeight = max(1, DetailHeight - 410 - 94)
```

主要区域：

- 左侧导航：来源筛选、设置、刷新、返回原版。
- 中部：标题、搜索、布局、排序、虚拟化列表。
- 右侧：详情、预览、说明、收藏、标签、文件夹、开始游玩。
- 设置层：主题、预设色、语言、图标颜色、完成。

### 8.3 卡片虚拟化

- `Card` 对象池随可见范围增长。
- `LibraryModel.VisibleRange` 按列数、行高和滚动位置计算区间。
- 网格行高 206；列表行高 88。
- 卡片换 Key 时才清空纹理，同一 Key 的重新绑定不清空图标。
- 每帧调用 `UpdateTexture`，没有完成纹理时保留当前显示，避免闪烁。

### 8.4 键盘和鼠标

- F8：开关界面。
- Esc：语言下拉 → 设置页 → 主界面逐层返回。
- Ctrl+F：聚焦搜索。
- ↑/↓：移动选择。
- Enter/小键盘 Enter：开始游玩。
- 双击卡片：开始游玩。
- 鼠标滚轮：列表和简介独立滚动。

### 8.5 主题角色

`ThemeRole.Kind` 当前有：

- `Button`
- `PrimaryButton`
- `Navigation`
- `Input`
- `Accent`
- `Surface`
- `Card`
- `Scrollbar`

新增控件时必须同时处理 `Graphic.color` 和 `Selectable.colors` 的：

- normal
- highlighted
- pressed
- selected
- disabled

### 8.6 已知 UI 不一致

**事实**：侧边栏提示文字仍是硬编码中文：

```text
F8 切换界面
Esc 返回原版
↑ ↓ 选择 · Enter 开始
收藏与标签保存在本地
```

虽然 `Localization` 中存在 `hint` 键，但界面没有使用它，切换语言后这段提示不会更新。

**事实**：F8 启动按钮文字 `打开 LFLibrary [F8]` 也是硬编码。

这是低优先级但明确可修的本地化缺口。

---

## 9. 谱面模型和查询管线

### 9.1 `LevelRecord`

关键字段：

```text
Key
Title
Artist
Author
Description
Directory
IconPath
PreviewPath
ParentFolder
IconColorHex
Tags
Difficulty
IsWorkshop
IsFolder
SeizureWarning
SearchText
Hash（当前未使用）
```

`SearchText` 在 `GameBridge.Snapshot` 中预先拼接并规范化，搜索时再与个人标签合并。

### 9.2 `GameBridge.Snapshot`

输入：

- `scnCLS.loadedLevels`
- `loadedLevelDirs`
- `isWorkshopLevel`
- `loadedLevelIsDeleted`

输出：

- 过滤掉已删除条目。
- 把标题、艺术家、谱师、简介转为显示文本。
- 通过 `SafeAssetPath` 生成图标和预览路径。
- 读取 `previewIconColor` 保存为 RGBA Hex。
- 读取 `level.seizureWarning`。

`directory` 可能是目录，也可能是单个 `.adofai` 文件；`LevelDescriptionReader.ResolveFile` 两种情况都处理。

### 9.3 查询

`LibraryModel.Query`：

1. 来源筛选。
2. 收藏筛选。
3. 搜索词按空白拆分。
4. 每个词都必须同时出现在 `SearchText + 用户标签` 中。
5. 按枚举排序。
6. 同值按 Key 做稳定次序。

搜索不区分大小写，但对中文没有额外分词。

### 9.4 路径安全

`LibraryModel.SafeAssetPath`：

- 拒绝绝对路径。
- 用 `Path.GetFullPath` 规范化。
- 最终路径必须位于谱面目录下。
- 拒绝目录穿越。

`LevelDescriptionReader.ResolveFile` 对绝对 Key 有例外，但只允许位于当前谱面目录内。不要移除这一限制。

---

## 10. 简介管线：当前最复杂的业务逻辑

### 10.1 简介来源优先级

```text
GameBridge.LocalizedDescription(key)
    ↓ 有值
显示本地化正文
    ↓ 无值
DescriptionCache + LevelDescriptionReader
    ↓ 有值
显示 settings.levelDesc
    ↓ 无值
有效索引简介
    ↓ 无值
正在读取 / 读取失败 / 暂无简介
```

对应代码：

- `GameBridge.LocalizedDescription`
- `LibraryUI.UpdateDescription`
- `LibraryModel.ChooseDescription`
- `DescriptionCache.Get`
- `LevelDescriptionReader.Read`

### 10.2 为什么不能只看 `levelDesc`

原版 `scnCLS.DisplayLevel` 的静态 IL 显示，它会查询：

```text
workshop.<谱面ID>.description
```

这是游戏本地化表词条，不是谱面文件字段。

Disk Failure（ID `3371823581`）：

- `main.adofai` 的 `settings.levelDesc` 只有一个空格。
- 原版截图中的中文正文来自本地化词条。
- 只读文件就会错误显示“暂无简介”。

### 10.3 为什么不能只用任意正则清 `<...>`

旧实现的 `Plain` 使用：

```csharp
new Regex("<[^>]*>")
```

会把普通正文 `<中文简介>` 或比较表达式 `1 < 2 > 0` 也删掉。

现在简介使用 `DescriptionText`，只删除已知 Unity/TMP 标签：

- `b`, `i`, `u`, `s`
- `color`, `alpha`, `size`, `font`, `material`
- `align`, `indent`, `margin`, `width`, `pos`
- `link`, `mark`, `style`, `noparse`, `uppercase`, `lowercase`
- `br`, `p`

`br`/`p` 转为换行，其他标签删除；BOM 和不可显示控制字符会过滤。

### 10.4 文件读取器

`LevelDescriptionReader` 不完全解析 JSON，而是流式查找：

1. 根对象。
2. 名为 `settings` 的属性。
3. `settings` 内的 `levelDesc`。

它不会解析后续 `actions` 大数组，所以不会因谱面动作数量巨大而分配整份对象。

兼容：

- UTF-8 BOM。
- `\n`、`\r`、`\t`、`\"`、`\uXXXX`。
- 旧谱面字符串中直接出现的 CR/LF/tab。
- 注释。
- 尾逗号。
- `null`。

不兼容或会报错：

- 非字符串、非 null 的 `levelDesc`。
- 未闭合字符串。
- 未闭合注释。
- 过深嵌套。
- 无效 JSON 值。

### 10.5 文件解析顺序

`ResolveFile` 顺序：

1. `directory` 本身是 `.adofai` 文件时直接使用。
2. 绝对 Key，且必须在目录内。
3. 相对 Key，若带 `.adofai` 且存在。
4. 无扩展名 Key，尝试追加 `.adofai`。
5. `main.adofai`。
6. 目录内唯一的 `.adofai`。
7. 多个候选时返回“Multiple level files; no exact match”。

多文件目录不会随机借用子谱面的简介。

### 10.6 缓存和异步

`DescriptionCache`：

- 以 `directory + "\n" + key` 为缓存键。
- 同一时间最多一个后台读取任务。
- 读取完成后缓存结果。
- 读取失败缓存 Error。
- `Clear()` 会在索引重建时清空缓存。

读取日志：

```text
简介文件核对：<目录>
<Key> / 文件=<实际路径> / 正文长度=<N>
```

日志键里含换行，因此会分成两行。下一位可以改为单行，但不要输出完整正文。

### 10.7 当前简介风险

1. **P0：0.8.7 尚未安装和游戏内验收。**
2. **P1：`RDString.GetWithCheck` 没有 try/catch。** 如果游戏更新签名或本地化表未初始化，可能抛异常并触发 `LibraryUI.Update` 的兜底关闭。
3. **P1：本地化结果依赖当前游戏语言资源。** 未加载对应语言时，会回退文件/索引，可能与其他语言显示不同。
4. **P2：文件夹条目没有排除简介读取。** `UpdateDescription` 对文件夹也可能走到 `DescriptionCache`，目录无法解析时会显示读取失败。
5. **P2：索引中的非空占位文字可能覆盖文件读取状态。** `ChooseDescription` 会保留有效索引文字，因此用户先看到索引占位，读取完成后才切换；逻辑可接受，但视觉上可能有闪烁。
6. **P2：旧记录迁移警告仍在当前日志出现，原因未确定。**

---

## 11. 图标管线：彩色、纯黑、灰色和开关

### 11.1 两条路径

| 设置 | 数据源 | 处理 |
|---|---|---|
| `IconColors = true` | `previewIcon` + `previewIconColor` | 原版 `scrBlur` 参数生成 RenderTexture |
| `IconColors = false` | `previewIcon` | 直接显示源图 |

`previewImage` 只用于详情预览，不用于卡片图标。

### 11.2 原版配色

`GameBridge.RenderTrackIcon`：

1. 取当前谱面的 `CustomLevelTile`。
2. 取原版 `tile.blur` 的 `tileTexture`、`tinting`、`blurSize`、`passes`。
3. 把源图缩放到最大边 128。
4. 通过 `Graphics.Blit` 写入临时 ARGB32 RenderTexture。
5. 创建临时 `RawImage + scrBlur` 处理器。
6. 设置 `baseTint = previewIconColor`、`blurTint = black`。
7. 调用 `processor.UpdateTexture()`。
8. 返回新建的 `destTexture`。
9. 销毁临时材质和处理器对象，恢复 `RenderTexture.active`。

这避免直接使用原版卡片的临时输出，也避免原版卡片选中/加载状态影响 Mod。

### 11.3 缓存和内存

`ColorTrackIcons`：

- 源图缓存容量 96，后台并发 2。
- 配色结果容量 96。
- 每帧最多处理一个待配色任务。
- 失败后记录日志并回退源图。
- `Dispose` 释放所有自建纹理。

`PreviewImageCache` 的详情预览默认容量 8、并发 1，和图标缓存独立。

### 11.4 已知视觉风险

1. `scrBlur` 使用原版 shader/材质，实际 GPU 输出未验收。
2. 输入缩放到 128 可能影响极细图标。
3. 某些图片本身是黑色轮廓，打开“图标颜色”后应依赖 `previewIconColor`。
4. 某些图片本身是彩色照片，打开配色后可能被整体染色，视觉效果需用户确认。
5. 关闭配色后才显示源图；打开后不再显示源图 RGB。
6. `ColorTrackIcons.Get` 在配色未完成时返回 null，卡片会保留上一次显示，通常能减少闪烁，但需要视觉验收。

---

## 12. 详情预览图

`PreviewImageCache`：

- 读取 `previewImage`。
- 文件大于 16 MB 时放弃。
- 后台读取字节。
- Unity 主线程用 `ImageConversion.LoadImage` 解码为 RGBA32。
- 最多缓存 8 张，超过时按最近使用时间淘汰。
- 设置 `Clamp` 和 `Bilinear`。
- `UI.SetPreview` 根据图片/框比例做 UV 裁剪，采用类似 `AspectFill` 的方式。
- 光敏感警告来自 `level.seizureWarning`。

预览图与图标不能混用：

- `IconPath` 来自 `previewIcon`。
- `PreviewPath` 来自 `previewImage`。

---

## 13. 主题和字体

### 13.1 主题色

默认：

```text
#61B7E8
```

保存位置：

```text
Mods\LFLibrary\Settings.xml -> ThemeHex
```

初始化：

```text
LibraryUI.Initialize
→ Settings.ParseThemeColor(Main.Settings.ThemeHex)
→ new UIFactory(...)
```

应用：

```text
LibraryUI.RefreshTheme
→ UIFactory.ApplyTheme(root)
→ UIFactory.ApplyTheme(launcher)
→ 卡片 ApplyThemeState
→ 导航选择状态
```

### 13.2 字体

`UIFactory` 优先创建：

- Microsoft YaHei UI
- Microsoft YaHei
- Segoe UI
- Arial

简介文本使用 `SetDescriptionText`：

1. 收集正文中的非空白字符。
2. 用 `Font.HasCharacter` 计算覆盖率。
3. 缺字时尝试微软雅黑、宋体、繁中日韩字体。
4. 调用 `RequestCharactersInTexture` 和 `SetAllDirty`。

Mod 拥有自己创建的字体，借用的原版字体不能销毁。

### 13.3 主题已知风险

1. 动态字体切换可能出现布局重排，需要游戏内观察。
2. 主界面提示文字和启动按钮仍硬编码，不随语言切换。
3. 新增控件如果没有 `ThemeRole`，会保留初始颜色。
4. `Selectable.colors` 的禁用色若不处理，容易再次出现旧蓝色。

---

## 14. 设置、用户数据和迁移

### 14.1 UMM 设置

`Settings` 默认值：

```csharp
AutoOpen = true
Grid = true
IconColors = true
Sort = 0
Language = 0
ThemeHex = "#61B7E8"
Levels = new List<LevelPreference>()
```

语言编码：

```text
0 = 跟随系统
1 = 简体中文
2 = English
3 = 한국어
4 = 日本語
```

### 14.2 LevelPreference

```csharp
Key
Favorite
Tags
LastPlayed
PlayCount
```

`PlayCount` 是进入游玩次数，不是游戏内累计时长。

### 14.3 独立用户数据

```text
Application.persistentDataPath\LFLibraryUserData.xml
```

字段：

```text
Levels[]
  Key
  Favorite
  Tags
  LastPlayed
  PlayCount
LastLevelKey
```

保存步骤：

1. 写入 `.tmp`。
2. 旧文件存在时 `File.Replace`。
3. `File.Replace` 失败时 `File.Copy(..., true)` 再删除临时文件。
4. 失败时尝试从临时文件复制。
5. 最坏情况记录警告，旧数据保留。

### 14.4 旧版迁移

读取候选：

```text
Mods\LFLibrary\Settings.xml
Mods\LFlibrary\Settings.xml
Mods\GlassLibrary\Settings.xml
```

迁移合并规则：

- 收藏：旧为 true 且新为 false 时写入 true。
- 标签：新为空时使用旧标签。
- 最近游玩：取更大的 ticks。
- 游玩次数：取更大的值。

### 14.5 数据风险

- `UserDataStore.Load` 的 XML 解析使用空 catch，损坏时不会记录原因。
- 当前日志中的“旧版用户记录读取失败”需要单独排查。
- 不要把用户数据当成发布包内容。
- 不要在升级时删除 `LFLibraryUserData.xml`。

---

## 15. 构建、测试、打包和安装

### 15.1 项目文件

`LFLibrary.csproj`：

- `net472`
- `LangVersion 5`
- `AssemblyName LFLibrary`
- `EnableDefaultCompileItems false`
- 编译 `src\*.cs`
- 引用 Managed 目录 DLL、UMM、Harmony
- 缺少 `Assembly-CSharp.dll` 时直接报错

### 15.2 `build.ps1`

步骤：

1. 解析 `-GamePath`、`GamePath.local.txt`、Steam 路径。
2. 验证 `Assembly-CSharp.dll`、`UnityEngine.UI.dll`、UMM、Harmony。
3. 确认 `csc.exe` 存在。
4. 安全清理 `build\LFLibrary`。
5. 编译全部源码。
6. 复制 `Info.json` 和 `README.md`。
7. 按 `Info.json.Version` 创建 ZIP。
8. `-Test` 运行测试。
9. `-Install` 备份旧 Mod、复制新 DLL/清单、迁移旧设置、归档旧 `GlassLibrary`。

### 15.3 构建命令

```powershell
.\build.ps1 -Test
.\build.ps1 -GamePath "E:\Steam\Steam\steamapps\common\A Dance of Fire and Ice" -Test
.\build.ps1 -GamePath "E:\Steam\Steam\steamapps\common\A Dance of Fire and Ice" -Test -Install
```

### 15.4 测试命令

```powershell
.\tests\run.ps1 -ManagedPath "E:\Steam\Steam\steamapps\common\A Dance of Fire and Ice\A Dance of Fire and Ice_Data\Managed"
```

### 15.5 测试覆盖

当前最近一次 0.8.7 构建结果：

```text
PASS: 67 checks; 10,000 item filter/sort ~20 ms
PASS: 43 settings/language checks (real Settings XML serializer)
PASS: 17 description file fallback checks
```

`ModelTests.cs`：

- Workshop/Local/Favorites 筛选。
- 收藏、标签、大小写无关搜索。
- 排序。
- 难度颜色。
- 虚拟化列数、可见范围、过期滚动。
- 路径安全。
- 5 种屏幕尺寸布局。
- 10,000 条数据。
- 简介来源优先级和 Disk Failure 场景。

`SettingsTests.cs`：

- 主题色保存/重读。
- 语言和视图设置。
- 旧 XML 缺省值。
- `IconColors` 默认开启、关闭、重读。
- 四语言图标颜色文案。

`DescriptionTests.cs`：

- BOM、Unicode、CR/LF/tab。
- 标签清理。
- 注释、尾逗号。
- 根 `settings.levelDesc`。
- 子谱面文件和无扩展名键。
- 目录外路径拒绝。
- 多文件目录不借用。

### 15.6 自动化无法覆盖的内容

- UMM 注入与 Harmony 补丁实际成功。
- `scnCLS` 私有字段在真实场景的类型和值。
- `RDString` 本地化表是否已加载。
- `scrBlur` 在当前 GPU 的最终像素。
- 真实鼠标拖动、卡片复用、字体渲染。
- 实际暂停、进入关卡、Steam、DLC。
- 真实游戏内时长。

### 15.7 测试环境隐患

`tests\run.ps1` 仍保留硬编码默认路径：

```text
E:\Steam\Steam\steamapps\common\A Dance of Fire and Ice\A Dance of Fire and Ice_Data\Managed
```

`build.ps1 -Test` 会显式传 `-ManagedPath`，但直接运行 `tests\run.ps1` 在换机器时可能失败。

---

## 16. 发布包和安装

### 16.1 当前发布包

`dist\LFLibrary-0.8.7.zip` 内容：

```text
LFLibrary/Info.json        232
LFLibrary/LFLibrary.dll    90112
LFLibrary/LFLibrary.pdb    140800
LFLibrary/README.md        19253
```

ZIP 内 `Info.json.Version` 已验证为 `0.8.7`。

### 16.2 安装注意事项

1. 游戏必须退出。
2. 先确认 UMM 只加载一个 LFLibrary。
3. 不要手动删除 `Mods\LFLibrary` 之外的备份。
4. 安装后查看 `Player.log` 的实际版本。
5. 不要只依赖 `dist` 文件名判断已安装版本。

### 16.3 当前安装与源码错位

| 项目 | 源码/工作区 | 游戏安装 |
|---|---|---|
| 版本 | 0.8.7 | 0.8.6 |
| DLL SHA-256 | `21C4...F7FC` | `CC84...D237` |
| README | 19253 | 24705 |

这解释了为什么可能出现“代码已经改了但游戏仍然表现旧问题”。

---

## 17. 当前运行证据

### 17.1 游戏日志

- 日志加载 `LFLibrary 0.8.6`。
- 谱面索引约 183 条。
- 界面 Canvas 以 1920x1080 创建。
- 简介文件读取正常发生。
- 有一个旧记录迁移警告。
- 有 CREPLAY 空引用异常，非 LFLibrary 堆栈。

### 17.2 不能从日志推出的结论

不能仅凭“日志没有报错”断言：

- 0.8.7 已安装。
- `RDString` 词条命中。
- 图标颜色正确。
- 字体渲染正确。
- 暂停和进入关卡正常。

### 17.3 需要下一次游戏内验证的最小场景

1. Disk Failure：`3371823581`。
2. 一个有 `levelDesc` 的中文谱面。
3. 一个无简介谱面。
4. 一个黑色轮廓图标谱面。
5. 一个照片式彩色图标谱面。
6. 一个网格模式下的长列表。
7. 主题切换后重启。
8. 语言切换后重启。

---

## 18. 版本轨迹和变更背景

根据当前 `dist`、备份和已完成的开发记录：

| 版本 | 主要变化 |
|---|---|
| 0.7.3 | 早期发布 |
| 0.8.0 | 进入 0.8 系列；具体变更未在现有交付文档中逐条记录 |
| 0.8.1 | 本报告开始接手时的既有功能基线 |
| 0.8.2 | 图标闪烁、主题遗漏、语言下拉菜单 |
| 0.8.3 | 中文字体、简介长文滚动、简介格式清理 |
| 0.8.4 | 源图图标、简介文件回退 |
| 0.8.5 | 图标颜色开关，默认开启 |
| 0.8.6 | 索引简介占位不阻止文件读取；子谱面路径 |
| 0.8.7 | 原版本地化 `workshop.<ID>.description` |

### 18.1 图标问题历史

1. 早期使用原版处理纹理，出现灰化和加载状态闪烁。
2. 改为直接显示源图后，黑色轮廓图变成纯黑。
3. 加入“图标颜色”开关，默认使用原版 `previewIconColor + scrBlur`。
4. 关闭时保留源图，满足用户偏好。

### 18.2 简介问题历史

1. 最初只显示索引 `data.description`。
2. 文件级 `settings.levelDesc` 只在索引为空时读取。
3. 中文简介仍可能空，归因到字体/编码。
4. 发现非空索引占位阻止文件读取。
5. 发现 Disk Failure 的 `levelDesc` 只有一个空格。
6. 通过静态 IL 发现原版先查 `workshop.<ID>.description`。
7. 0.8.7 加入原版本地化查询。

### 18.3 仍未完成的旧事项

- 删除详情图标。
- 实际游玩时长。
- 完整游戏内验收。
- 部分 UI 文案硬编码。

---

## 19. 已知问题、风险和技术债

### P0：阻塞验收

1. **源码 0.8.7 未安装到游戏。**
   - 证据：安装 Info 0.8.6，DLL 哈希不同，日志显示 0.8.6。
   - 行动：退出游戏后安装 0.8.7，确认 UMM 和日志。

2. **0.8.7 的简介本地化路径未游戏内验证。**
   - 证据：静态 IL + 单元来源测试，缺少运行画面。
   - 行动：打开 Disk Failure，检查日志和界面正文。

### P1：高概率影响体验

3. `RDString.GetWithCheck` 没有异常保护。
4. 文件夹可能进入简介文件读取并显示错误。
5. 侧边栏提示和 F8 启动按钮未本地化。
6. 旧记录迁移失败警告持续存在。
7. 图标配色在真实 GPU 下可能有色差或性能问题。
8. 主题/字体重启后的保存依赖 UMM 写文件时机。

### P2：可维护性

9. `LibraryUI.cs` 1000 多行，职责过宽。
10. `sourceButtons` 收集后未使用。
11. `LevelRecord.Hash` 当前未使用。
12. `GameBridge.SelectedKey` 当前未使用。
13. `WindowLayout.ActionTop` 只被测试引用。
14. `ReadLegacy` 的 XML 错误日志不够具体。
15. `UserDataStore.Load` 的空 catch 会隐藏损坏原因。
16. 简介日志键含换行，日志分成两行。
17. 测试脚本默认路径硬编码。
18. 项目没有 Git，只能靠备份目录。

### 19.1 不应做的事

- 不要用 `git reset` 假设存在版本控制。
- 不要删除 `backups`。
- 不要把 `GlassLibrary` 和 `LFLibrary` 同时安装。
- 不要把原版 `CustomLevelTile` 纹理保存到 Mod 生命周期。
- 不要在游戏运行时执行 `-Install`。
- 不要用通用 `<...>` 清理简介。
- 不要在未启动游戏时写“游戏内已验证”。
- 不要在 UI 刷新循环里写死主题色。

---

## 20. 下一步工作优先级

### 第一步：安装和验收 0.8.7

1. 退出游戏。
2. 执行：

```powershell
.\build.ps1 -GamePath "E:\Steam\Steam\steamapps\common\A Dance of Fire and Ice" -Test -Install
```

3. 启动游戏。
4. 确认日志版本为 0.8.7。
5. 打开 Disk Failure（`3371823581`）。
6. 确认日志出现本地化命中和正文长度 > 0。
7. 截图记录界面结果。

### 第二步：补齐 P1

1. 给 `GameBridge.LocalizedDescription` 加异常保护。
2. 文件夹不再读取文件简介。
3. 修复侧边栏提示和启动按钮本地化。
4. 复现并修复旧记录迁移警告。
5. 检查图标颜色在真实 GPU 下的表现。

### 第三步：完成剩余功能

1. 删除详情图标。
2. 实现游玩时长和暂停计时。
3. 补测试和本地化。

### 第四步：工程化

1. 引入 Git 或至少建立清晰的快照索引。
2. 拆分 `LibraryUI`。
3. 移除无用字段。
4. 改进日志格式。
5. 配置更通用的测试默认路径或明确要求传入参数。

---

## 21. 调试手册

### 21.1 Mod 没有出现在 UMM

- 检查 `Info.json` 的 ID、AssemblyName、EntryMethod。
- 检查 DLL 是否在 `Mods\LFLibrary\LFLibrary.dll`。
- 检查是否有旧 `GlassLibrary`。
- 检查 UMM 日志。

### 21.2 版本不对

- `Get-Content Info.json`。
- `Get-Content Mods\LFLibrary\Info.json`。
- 查看 ZIP 内清单。
- 查看 `Player.log` 的 `[LFLibrary] Version`。

### 21.3 谱面为空

- 检查 `GameBridge.Validate`。
- 检查 `scnCLS.loadedLevels` 是否为空。
- 检查游戏是否还在刷新。
- 检查 `loadedLevelDirs` 和 `loadedLevelTiles` 类型。

### 21.4 简介异常

- 先确认游戏版本和 Mod 版本。
- 查看本地化命中日志。
- 查看文件核对日志。
- 用具体谱面 ID 查 `main.adofai` 的 `levelDesc`。
- 检查对应 `workshop.<ID>.description` 是否存在。

### 21.5 图标异常

- 切换 IconColors 对比源图和配色。
- 查看 `图标配色失败` 日志。
- 检查 `previewIcon` 和 `previewIconColor`。
- 检查是否有黑色透明轮廓图。
- 检查是否发生资源释放或缓存淘汰。

### 21.6 主题异常

- 检查 `Settings.ThemeHex`。
- 检查新控件 `ThemeRole`。
- 检查 `UIFactory.ApplyTheme` 是否覆盖状态色。
- 检查重启后 `Initialize` 是否使用保存颜色。

### 21.7 输入异常

- 检查 `Main.Blocking`。
- 检查 Harmony 补丁是否启用。
- 检查关闭界面后的 `InputCooldownFrame`。
- 不要直接扩大补丁范围；先复现具体场景。

---

## 22. 发布和交接清单

### 22.1 发布前

- [ ] 版本号统一。
- [ ] 备份本轮源码。
- [ ] 跑 `build.ps1 -Test`。
- [ ] 检查测试总数和失败项。
- [ ] 检查 ZIP 内容和哈希。
- [ ] 确认游戏退出。
- [ ] 安装后检查日志版本。
- [ ] 完成最小游戏内验收。
- [ ] 发布说明只写已验证内容。

### 22.2 交接前

- [ ] 交接人已阅读本报告和 README。
- [ ] 已说明当前安装版本和源码版本差异。
- [ ] 已说明未完成事项。
- [ ] 已说明备份恢复方法。
- [ ] 已提供可复现的失败谱面 ID。
- [ ] 已提供最近一次测试输出。
- [ ] 已说明哪些是静态/自动化证据，哪些是游戏内证据。

---

## 23. 关键路径速查

```text
源码根目录
E:\ADOFAI\ADOFAILEVELMOD

配置
E:\ADOFAI\ADOFAILEVELMOD\Info.json

构建脚本
E:\ADOFAI\ADOFAILEVELMOD\build.ps1

主界面
E:\ADOFAI\ADOFAILEVELMOD\src\LibraryUI.cs

游戏适配
E:\ADOFAI\ADOFAILEVELMOD\src\GameBridge.cs

简介读取
E:\ADOFAI\ADOFAILEVELMOD\src\LevelDescriptionReader.cs

发布包
E:\ADOFAI\ADOFAILEVELMOD\dist\LFLibrary-0.8.7.zip

游戏安装
E:\Steam\Steam\steamapps\common\A Dance of Fire and Ice\Mods\LFLibrary

用户数据
C:\Users\<用户名>\AppData\LocalLow\7th Beat Games\A Dance of Fire and Ice\LFLibraryUserData.xml

日志
C:\Users\<用户名>\AppData\LocalLow\7th Beat Games\A Dance of Fire and Ice\Player.log
```

---

## 24. 结论

LFLibrary 当前已经具备完整的谱面浏览、主题、语言、图标颜色和简介回退能力，但项目仍处于“源码已推进、游戏内验收不足、安装版本落后”的状态。

下一位接手者最重要的任务不是继续新增功能，而是：

1. 安装 `0.8.7`。
2. 用 Disk Failure（`3371823581`）验证本地化简介。
3. 验证图标颜色开关在真实 GPU 下的效果。
4. 修复已知 P1 风险。
5. 再决定是否继续做详情图标清理和游玩时长。

在没有完成这些步骤前，不应把当前版本描述为“所有问题已解决”或“已完成游戏内验收”。
