# 过载协议 · OVERLOAD PROTOCOL

**Windows x64　/　单人俯视角动作 Roguelite　/　Unity 2022.3.62f3c1**

[**下载 Windows 试玩包**](https://github.com/nanakotoki/OverloadProtocol/releases/download/m9/OverloadProtocol-M9-Win64.zip)　·　[操作说明](操作说明.txt)　·　[核心代码](Assets/Scripts/Core)　·　[自动化测试](Assets/Scripts/Tests/EditMode)

在弹幕间擦身充能，抓住敌群合围的瞬间释放过载脉冲。四个武器槽可以混搭十种武器。合并同名武器能提高火力，也可能让你失去刚刚激活的流派加成。

![四槽武器齐射、脉冲地雷与磁铁吸附的实机画面](Docs/Screenshots/Battle.png)

## 项目看点

| 设计问题 | 实现 |
| --- | --- |
| 如何让战斗可以批量复测？ | 纯 C# 战斗核心以 60 Hz 推进。Unity 玩家输入和固定种子的自动策略共用同一个模拟器。 |
| 弹幕密集时如何控制开销？ | 空间哈希筛选碰撞候选，预分配对象池复用实体。200 敌人和 300 颗弹幕的 600 帧压测中，核心步进及事件读取的当前线程托管分配为 0 B。 |
| 如何让升级反馈看得见？ | [十种武器的四阶外观](Docs/Screenshots/Weapons.png)和[十六件道具图标](Docs/Screenshots/Equipment.png)由程序绘制。攻击与触发事件驱动电弧、光束、粒子、音效和震屏。 |

## 六分钟试玩

1. 在 64 位 Windows 上将 ZIP **全部解压**到同一文件夹，双击 `OverloadProtocol.exe`。保留旁边的 DLL、`MonoBleedingEdge` 和 `OverloadProtocol_Data`。无需安装 Unity。初始窗口为 1280 × 720，可调整大小。
2. 在主菜单右上方选 **快速演示**，再点 **壁垒重装机 → 开始出击**。这台机体拥有 110 点初始生命，适合先熟悉冲刺和弹幕预警。想专心走位时，按 Esc 开启「满槽自动过载」。
3. 第一波沿敌群边缘移动，冲刺穿过薄弱处。擦弹和穿敌都能充能，能量满后可释放过载脉冲清弹。波间优先找带「可合成」提示的商品，点击已装备的武器可管理槽位。
4. 打完一局后，可用核心碎片升级科技。科技支持免费重置。想单独测试搭配，可在主菜单打开「训练配置」。

| 模式 | 时长 | 路线 |
| --- | --- | --- |
| 标准战役 | 约 12–15 分钟 | 默认选中，15 波依次穿过外环数据港、熔融能源井、核心主脑塔 |
| 快速演示 | 约 6 分钟 | 选取第 1、2、4、5、7、10、13、15 波，保留三个首领，敌人生命系数为 0.72 |
| 训练配置 | 自由练习 | 自选武器、阶数、常规波次及敌人，不结算战役奖励 |

## 操作

| 输入 | 作用 |
| --- | --- |
| WASD 或方向键 | 移动，武器自动开火 |
| 空格或左 Shift | 沿移动方向冲刺，静止时朝鼠标指向冲刺 |
| E 或鼠标右键 | 满能量时释放过载脉冲 |
| Esc | 战斗中暂停或继续，可调音效、音乐、震屏及自动过载 |
| 鼠标左键 | 选择模块和协议、购买、锁定、合成、出售，无需拖拽 |
| Tab / R / Q | 仅训练时使用，分别打开或关闭配置、重新开始、切换敌人 |
| 1 至 9、0 / T | 仅训练时使用，依次选择十种首槽武器，或切换首槽阶数 |

## 一局中的取舍

- **四个槽位，十种武器。** 两把同名同阶武器可合成下一阶，最高 T4。电弧、爆破、过载、光束按装备的武器标签计数，分别在两件和四件时触发羁绊。合成能让单把武器变强，也可能暂时少一个羁绊计数。
- **16 件战术道具。** 道具不占武器槽。玻璃大炮核心用生命上限换伤害，地雷包沿行进路线埋雷。点击商店最右侧的道具或暂停页的持有图标可查看效果和叠加上限。
- **20 个模块，6 种奇遇。** 看流派标签选择协同效果。例如，电弧可以延长连锁，爆破可以强化撞墙伤害。标准战役第 4、8、12 波后还要在奇遇终端选择一项交易。
- **三场首领战。** 破壁钻机会连续冲锋，双生棱镜用连线分割场地，核心监察官的三阶段战斗会逐步压缩走位空间。常规波有 8 种敌人和充能区、电网等场地机制。
- **战役之外。** 4 台机体、6 项科技和 12 项成就。实验体-09 可通过通关或支付 150 核心碎片解锁。放弃当前战役不发放本局碎片，局内战斗无法断点续玩。

| 模块选择 | 波间商店 |
| --- | --- |
| ![三选一与流派标签](Docs/Screenshots/Draft.png) | ![武器与道具混合商店](Docs/Screenshots/Shop.png) |

## 代码结构

```mermaid
flowchart TD
    JSON["Resources/Data · 11 份 JSON"] --> Loader["ConfigLoader"]
    Loader --> DB["GameDatabase"]
    DB --> Sim["Overload.Core · GameSimulation.Step · 60 Hz"]
    Input["UnityInputBridge · 键鼠"] --> Boot["GameBootstrap"]
    Boot -->|PlayerInput| Sim
    Tests["EditMode · 固定种子仿真与压测"] --> Sim
    Sim -->|战斗事件| Bus["CombatEventBus"]
    Bus --> FX["几何特效 · 音效 · 震屏"]
    Sim -->|状态| UI["实体渲染 · uGUI · 动态音乐"]
    Sim --> Ledger["AchievementEvaluator"]
    Ledger --> Save["SaveManager · 版本化 JSON"]
```

| 入口 | 实现 |
| --- | --- |
| [核心模拟](Assets/Scripts/Core/GameSimulation.cs) | 纯 C# 程序集禁用引擎引用。每步推进 1/60 秒，游戏和无画面仿真调用相同战斗逻辑。 |
| [碰撞与索敌](Assets/Scripts/Core/Math/SpatialHashGrid.cs) | 120 像素网格缩小邻域查询范围，敌人与弹幕使用池内索引。投射物、废料、特效及浮字复用预分配空间。 |
| [启动与表现](Assets/Scripts/Presentation/Bootstrap/GameBootstrap.cs) | 唯一场景 Main 仅保留主摄像机。启动时生成几何图形、uGUI、音效与动态音乐，视觉和听觉反馈由战斗事件驱动。 |
| [配置](Assets/Resources/Data) | 战役、机体、敌人、武器、道具、羁绊、模块、奇遇及科技由同一目录加载。 |
| [存档](Assets/Scripts/Presentation/Bootstrap/SaveManager.cs) | 校验 schemaVersion 及字段范围，无法兼容或损坏的文件先隔离为 .bak，再建立新档。 |

存档和运行日志位于 `%USERPROFILE%\AppData\LocalLow\DefaultCompany\OverloadProtocol\`，文件名分别为 `overload_save_v1.json` 与 `Player.log`。内嵌中文字体使用 [Noto Sans SC](Assets/Resources/Fonts/OFL.txt)，缺字时尝试系统微软雅黑。

## 平衡与性能

[平衡仿真](Assets/Scripts/Tests/EditMode/BalanceSimulationTests.cs) 用伏特原型机、零科技、T1 电弧武器起步，按标准战役规则运行到失败或通关。正式 400 局为 A 至 D 组各 100 局，E 组另补 100 局。各组使用相同的 1–100 号种子。终局均值包含失败局，T3 不计入已升阶的 T4。

| 组别 | 通关率 | 平均到达波次 | 平均 T3 | 平均 T4 |
| --- | ---: | ---: | ---: | ---: |
| A · 裸装全跳 | 0% | 2.37 | 0 | 0 |
| B · 电弧 | 84% | 13.53 | 1.95 | 0.98 |
| C · 爆破 | 81% | 13.16 | 1.70 | 1.00 |
| D · 过载 | 68% | 11.60 | 1.68 | 0.79 |
| E · 光束补测 | 85% | 13.54 | 1.61 | 1.04 |

**解读范围**　每组 100 局。标准策略优先购买和合成武器，满槽后用余款买道具。裸装组最远到第 3 波。换用 101–200 号种子，四个流派通关率依次为 87%、72%、74%、80%。另一组每 0.1 秒预测避险并连续刷新商店的测试中，四个流派均达到 100%，裸装组有 1 局进入第 6 波。结果对操作和消费策略敏感，不能直接推算真人胜率。

[持续压测](Assets/Scripts/Tests/EditMode/PerformanceStressTests.cs) 装备全部 16 种道具，预热 60 帧，再连续 600 帧保持每步开始时有 200 名敌人和 300 颗弹幕。M9 本机实测逻辑平均 **0.132 ms/帧**，P95 为 0.190 ms，计时段当前线程托管分配为 0 B。计时包含模拟步进与事件读取，排除补充实体、写文件和图形渲染。

## 从源码复现

克隆仓库后在 Unity Hub 添加项目根目录，打开 `Assets/Scenes/Main.unity`，点击 Play 即可体验。M9 版本在 EditMode 下通过了 99 项测试。

使用 Unity 2022.3.62f3c1 和 Windows Build Support。关闭同一工程的编辑器窗口，从项目根目录运行 PowerShell，按本机安装位置调整第一行。

```powershell
$editor = 'C:\Program Files\Unity 2022.3.62f3c1\Editor\Unity.exe'
New-Item -ItemType Directory -Path Logs/QA -Force | Out-Null
$root = (Get-Location).Path
function Invoke-OverloadUnity([string]$options) {
    $job = Start-Process -FilePath $editor -WindowStyle Hidden -Wait -PassThru -ArgumentList (
        "-batchmode -nographics -projectPath `"$root`" " + $options)
    if ($job.ExitCode -ne 0) { throw "Unity exit $($job.ExitCode)" }
}
Invoke-OverloadUnity '-runTests -testPlatform EditMode -assemblyNames Overload.Tests -testResults Logs/QA/EditMode.xml -logFile Logs/QA/Tests.log'
Invoke-OverloadUnity '-quit -executeMethod Overload.Editor.BuildScript.BuildRelease -logFile Logs/QA/Build.log'
```

[构建脚本](Assets/Editor/BuildScript.cs) 校验单场景和配置，生成 `Builds/Windows/OverloadProtocol.exe` 与根目录 ZIP。发布包只包含运行文件、字体许可和操作说明，测试日志和截图留在工程中。
