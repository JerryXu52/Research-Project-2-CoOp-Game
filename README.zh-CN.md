# Research Project 2：双人合作解谜平台游戏（暂定名）

[English](README.md) | **中文**

**团队：** Jerry Xu & TongLin
**引擎：** Unity 6.3 LTS（`6000.3.29f1`），3D（URP），C#
**类别：** 去一个陌生的领域。这是我们第一款完整的 Unity 游戏。

> **声明：** 这是一个非商业的学生项目。游戏以致敬的方式设定在类似 Blender 的界面里，但与 Blender 基金会没有任何关联，也未获其认可。MEOW-MUNCH 是虚构品牌。详见 [NOTICE.md](NOTICE.md)。
>
> **当前版本：** 见 [Releases](../../releases) 和 [CHANGELOG.md](CHANGELOG.md)。**开发日志：** [docs/DEVLOG.md](docs/DEVLOG.md)。所有工作都在 `main` 分支上进行；每个版本都打了标签，可以随时恢复（见更新日志）。

## 试玩
在 [v0.33.1](../../releases/tag/v0.33.1) 下载最新的打包版本（之后的版本暂时只有源码）：`MEOW-MUNCH-…-mac.zip`（macOS，Apple 芯片和 Intel 均可）或 `MEOW-MUNCH-…-windows.zip`（Windows 10/11，64 位）。两人共用一个键盘，或使用手柄。安装包未做代码签名，第一次打开需要多点一步，见压缩包里的 READ-ME-FIRST.txt。

## 游戏简介
一款设定在 Blender 里的 **3D 本地双人合作解谜平台游戏**，使用共享的高角度镜头。

**Polly**（女，工作室的建模师）和 **Rick**（男，绑定师兼动画师）正在用 **Blender** 为虚构猫粮品牌 **MEOW-MUNCH** 制作一支电视广告，主角是一只黄琥珀色眼睛的深灰色小猫，灵感来自 *Flow* 里的猫。截止前一晚，Blender 卡死，把两人吸进了文件里。要出去，他们必须从内部把广告做完，一次一个部门：**建模 → 绑定 → 动画 → 灯光 → 渲染**。故事里没有反派，只有**截止时间**。默认情况下，错过截止时间会让 Blender "崩溃"：房间回到自动保存，客户再多给两分钟。**设置**里还有不限时的轻松模式，以及整个部门从头再来的赶工模式。

**核心逻辑：部门交接。**
- 谁负责这个部门，谁就拿着它的工具。工具就是 Blender 的模态操作：选中、用摇杆实时驱动，然后确认或取消。
- 操作时你原地不动，也不能操作自己脚下的物体。另一位美术师必须穿行在正在被制作的场景中。
- 每个房间完成部门**交付物**的一部分（幽灵模型显示目标）。只有交付物全部完成、两人都站上发布台，这一关才能**发布**。

| | **Polly**：网格（Blender 橙） | **Rick**：骨架（Blender 蓝） |
|---|---|---|
| 身体 | 重，跳约 1.25 米 | 轻，跳约 2.4 米 |
| 重量 | 能压下权重钉 | 太轻 |
| 光 | 会投下影子 | 没有影子 |
| 渲染 | 会出现在渲染里 | 永远不会被渲染 |

| # | 部门 | Polly 拿着 | Rick 拿着 | 交付物 | 房间 |
|---|---|---|---|---|---|
| 0 | **入门**（练习，无截止时间） | 移动 | 旋转 | 练习文件 | 移动 · 选中 · 交接 · 发布 |
| 1 | 建模 | 移动、缩放、挤出 | （穿越场景） | 猫的粗模 | 头 · 身体 · 尾巴 |
| 2 | 绑定 | （她的重量） | 旋转骨骼 / 控制器 | 猫的绑定 | 脊柱 · 腿 · 尾巴 |
| 3 | 动画 | 移动（摆姿势） | 插入关键帧 | 走路动作 | 两个关键帧 · 升降台与猫爪 · 接力 |
| 4 | 灯光 | 移动（滑动灯具） | 旋转（瞄准灯具） | 打好光的镜头 | 主光 · 曝光 · 三点布光 · 黄金时刻 · 高塔（终章） |
| 5 | 渲染 | 移动（推轨、裁剪、道具） | 旋转（摇镜头、裁剪旋钮） | 最后一帧 | 裁剪范围 · 视锥 · 最后一帧 |

- 完整设计：**[docs/GAME_DESIGN.zh-CN.md](docs/GAME_DESIGN.zh-CN.md)**。
- 每个房间及其解法：**[docs/LEVEL_DESIGN.zh-CN.md](docs/LEVEL_DESIGN.zh-CN.md)**。
- 角色、猫和 MEOW-MUNCH 标志：**[docs/CHARACTERS.zh-CN.md](docs/CHARACTERS.zh-CN.md)**。
- 参考图片和署名：[docs/references](docs/references/README.md)。
- 试玩记录与已知问题：**[docs/PLAYTEST.zh-CN.md](docs/PLAYTEST.zh-CN.md)**。
- 质量基准与迭代记录：**[docs/QUALITY.zh-CN.md](docs/QUALITY.zh-CN.md)**。
- 与商业合作游戏的对标评测，以及 v0.28 的改动：**[docs/BENCHMARK_REVIEW.zh-CN.md](docs/BENCHMARK_REVIEW.zh-CN.md)**。
- 制作人评审（反馈、沟通、目标、美术），以及 v0.29 的改动：**[docs/PRODUCER_REVIEW.zh-CN.md](docs/PRODUCER_REVIEW.zh-CN.md)**。

![MEOW-MUNCH](docs/art/meow-munch-logo.png)

### 操作
| | 移动 | 跳跃 / 取消 | 互动（选中、确认、使用） |
|---|---|---|---|
| Polly（P1） | WASD | 空格 | E |
| Rick（P2） | 方向键 | 右 Shift | 回车 |
| 手柄（按连接顺序对应玩家） | 左摇杆 / 十字键 | 下键（A / ×） | 左键（X / □） |

- **按住 Tab 或 F1**：操作卡（两人的按键和本部门的工具）。
- **按住 C**（手柄 **Y**）：查看整个房间。每个房间开始时镜头也会先带一下房间的目标。
- **H**（手柄 **LB**）：出现"提示已就绪"标记时查看下一条提示；否则 H 显示或隐藏房间提示。
- 每个房间左上角显示目标。提示要等你主动请求才显示（可在设置里改成自动）。可以使用的物体上方会浮现提示；按键没反应时，气泡会说明原因。
- **零食：** 每个房间都藏着一个金色的 MEOW-MUNCH 零食。碰到就能捡起；捡到零食会把小猫引去吃，让它一段时间不来捣乱。
- **击掌：** 两人并排站，同时按互动键。
- **标记：** Polly 按 **Q**，Rick 按 **/** 或**右 Ctrl**，手柄按 **RB**：把你面前的东西指给搭档看。
- **虚影变暖：** 部件越接近目标，虚影越暖，并提示"差一点!"。
- **客户评分：** 每次交付 1–3 个爪印（交付、按时、找齐本部门的零食）。
- **助手：** 没有工具的一方（建模：Rick；绑定：Polly；其他部门：谁有空谁来）按互动键把搭档"差一点"的部件**吸附到位**，并**修复**每个房间里的文件故障（每个 +10 秒）。
- **房间形状：** 每个房间都有自己的侧边区域：阳台、露台、下沉区、L 形平台、中间有洞的院子。
- **小猫**会跑来在部件上打盹（部件无法使用），或跳到人头上（走得慢、不能跳）。走到它旁边按互动键赶走它；猫在你头上时只能由搭档来赶。
- **Ctrl+Z**、**Backspace** 或手柄的 **View** 键：撤销到上一次自动保存。
- **R**：重新打开文件（重开当前部门）。
- **Shift+N**：跳过当前部门（调试用）。

### 运行
1. 用 Unity `6000.3.29f1` 打开项目。
2. 打开 `Assets/Pipeline/Scenes/00_Title.unity` 并点击 Play，然后选择**新游戏**（或**章节**）。发布一个部门后会淡入下一个部门；发布渲染部门即交付广告并回到标题。按 Esc 暂停。也可以直接打开任何一个部门场景。
3. 场景由代码生成。修改 `Assets/Pipeline/Scripts/Editor/Factory.cs` 或 `Kit.cs` 后，运行菜单 **Pipeline ▸ Build Departments**。

**可执行版本：** 用 **File ▸ Build Profiles ▸ Build** 打包到 `Builds/`（已被 git 忽略）。展示前可以用 `-smoke <文件夹>` 参数启动来检查：它会自动走遍每个场景，为每个场景和结局卡保存截图，把 `[Smoke]` 日志和错误写入 player log，然后退出。macOS：`"Builds/macOS/MEOW-MUNCH.app/Contents/MacOS/Out of Frame" -screen-fullscreen 0 -smoke ~/Desktop/smoke`。

### 测试
`Assets/Pipeline/Tests` 里有 129 个 Play Mode 测试：镜头（每个房间都能同时看到两人）、小猫、每个部门的工具和限制、每个房间的解法、必须保持不可能的捷径、撤销、截止时间模式、发布、入门关、引导系统、零食、击掌、房间开场镜头、对话、结局卡、标记、虚影反馈、客户评分、零食模型、装饰配色、提示阶梯、房间形状、故障和吸附，终章高塔，部件到位即锁定、不再显示半透明引导，八种语言，以及试玩问题的修复。推送代码前请在 **Window → General → Test Runner → PlayMode** 中运行。

### 项目结构
```
Assets/Pipeline/
  Scripts/                Pipeline.Runtime 程序集
    Core/                 Avatar、Motion、Stage、Room、ShotCamera、Hud、Palette
    Tools/                ToolBelt、Selectable、Grabbable、Scalable、Extrudable、Rotatable
    World/                Slot、Switch、Visibility、WeightPlate、Constraint、Powered、PublishPad、Void
    Animation/            Timeline、Animated、TimelineButton、KeyCheck
    Lighting/             StageLamp、LitSurface、ShadowSensor、LightTarget
    Rendering/            RenderCam、ClipWindow、FramedSurface、ReachZone、RenderShot
    Editor/               Kit、Factory（生成五个部门的场景）
  Tests/                  Pipeline.Tests（Play Mode）
  Scenes/、Materials/     由生成器创建
docs/                     设计、关卡设计、角色、参考资料、开发日志
```

## 项目历史与回滚点
每个里程碑都有一个**版本标签**和对应的 **GitHub Release**。完整列表、每个版本的改动以及如何回滚，见 **[CHANGELOG.md](CHANGELOG.md)**。

| 版本 | 内容 |
|---|---|
| `v0.1.0` | 项目提案和空的 Unity 项目 |
| `v0.2.0` | 最初的 **"Out of Frame"** 2D 原型（完整提案在该版本的 README 中） |
| `v0.3.0` | 受 *Biped* 启发的 5 关灰盒 Demo（已被取代） |
| `v0.4.0` | 受 *Pode* / *River Tails* 启发的 3 关 Demo（Stone + Sprout） |
| `v0.5.0`–`v0.9.0` | 制作流程故事、Blender 设定、角色、MEOW-MUNCH 和第一版关卡设计（文档；v0.8.0 给 Demo 换了皮） |
| `v0.10.0`–`v0.14.0` | **从零重建**，每个版本一个部门：核心 + 建模、绑定、动画、灯光、渲染 |
| `v0.16.0` | 入门教学关 + 游戏内引导（提示、浮动提示、反馈、操作卡） |
| `v0.17.0` | TongLin 的角色模型与动画；修复试玩问题 #1 的镜头（透视、始终框住两人、遮挡物透明） |
| `v0.18.0` | 封住脊柱捷径；镜头扫描测试证明每个房间都能同时看到两人 |
| `v0.19.0` | 试玩问题 #2：掉落后回到安全站立点；撤销会重新打开自动保存后完成的部件 |
| `v0.20.0` | 全部采用海报风格：重新配色、场景墨线描边、圆角深紫/珊瑚色界面 |
| `v0.34.0` | 真人试玩问题修复（TongLin）：按 T 花 0:30 显示本房间目标、入门关 3D 游标、部分房间放宽两人距离、时间轴按钮更易区分、灯光光束 |
| `v0.33.1` | 轻量测试版：macOS 压缩包 44 MB / Windows 35 MB，附在发布页（代码裁剪 + `link.xml`、LZ4HC 压缩） |
| `v0.33.0` | 八种语言（设置 → 语言）：简体/繁体中文、美式/英式英语、韩语、法语、阿拉伯语（从右到左）、意大利语；中日韩文字使用圆体；各语言界面大小一致；头顶按键指引只在入门关显示 |
| `v0.32.0` | 去掉半透明引导：目标不再显示；部件一到位就锁定，需要反复移动的部件不锁定 |
| `v0.31.0` | 高塔：灯光关的终章，一座 13 米高的圆形竖井，一层一层往上爬（箱子、坡道骨骼、螺旋排列的光照平台） |
| `v0.30.0` | 房间形状（阳台、露台、下沉区、L 形平台、中间有洞的院子）和助手的动作：吸附与修复故障 |
| `v0.29.0` | 制作人评审：提示阶梯、虚影冷暖反馈、标记、客户评分（1–3 个爪印）、柔和的场景装饰、Blender 零食模型 |
| `v0.28.0` | 对标评测：房间开场镜头和环视镜头、按需提示、截止时间模式（默认崩溃恢复）、Polly 和 Rick 的对话、21 个零食、击掌、展示你的广告画面和制作名单的结局卡 |
| `v0.27.0` | 空气墙：不能走下或跳出平台掉进虚空；修复灯光关卡门口下方的空洞 |
| `v0.26.0` | 小猫：会在部件上打盹、跳到人头上；按互动键赶走它（猫在你头上时只能由搭档来赶） |
| `v0.25.1` | 移除可移动平台顶部的方向指示条 |
| `v0.25.0` | 场景装饰：地面半调网点图案、平台底座、每个部门主题的漂浮道具 |
| `v0.24.0` | 标题画面、带解锁和最好成绩的章节选择、暂停菜单、保存进度和设置、淡入淡出转换 |
| `v0.23.0` | 声音与反馈：每个动作都有合成音效，每个部门一段循环音乐，粒子效果 |
| `v0.22.0` | 更难的谜题：每个部门新增一个复审房间（转身、扑击、循环、黄金时刻、转台）；质量基准文档 |
| `v0.21.0` | 够得着的距离按物体最近的部分计算（修复站在桥旁却提示"再靠近一点"）；被操作的物体变成橙色（Polly）/ 蓝色（Rick） |

查看旧版本：`git switch --detach v0.4.0`。从某个版本重新开始：`git switch -c <新分支> v0.4.0`。安全地把 `main` 退回到某个版本：`git revert --no-edit <版本>..HEAD`。

## Unity 版本（我们两人必须使用完全相同的版本）
我们都使用 **Unity 6.3 LTS，`6000.3.29f1`**（changeset `96d2fe17529c`）。用不同版本的编辑器打开项目可能会升级文件并导致合并冲突，所以请安装这个确切的版本。

| | 链接 |
|---|---|
| 发布页面（所有平台和模块） | https://unity.com/releases/editor/whats-new/6000.3.29f1 |
| **Windows：通过 Unity Hub 安装（推荐）** | [unityhub://6000.3.29f1/96d2fe17529c](unityhub://6000.3.29f1/96d2fe17529c) |
| Windows：独立编辑器安装包（约 4.2 GB） | https://download.unity3d.com/download_unity/96d2fe17529c/Windows64EditorInstaller/UnitySetup64-6000.3.29f1.exe |
| Unity Hub 下载 | https://unity.com/download |

**Windows 安装步骤：**
1. 从 https://unity.com/download 安装 Unity Hub 并登录。
2. 点击上面的 `unityhub://` 链接（或把它复制到浏览器地址栏）。Hub 会打开并安装 `6000.3.29f1`。GitHub 可能无法直接点击这个链接；如果这样，请打开发布页面并点击 **Install with Unity Hub**。
3. Hub 询问要添加哪些模块时，默认选项就够了。Windows 编辑器已经包含 Windows 打包支持。
4. 克隆这个仓库，在 Hub 中用 **Add → Add project from disk** 打开。

（Jerry 用的是 macOS。要在 Mac 上打包 Windows `.exe`，需要在 Hub 中添加 **Windows Build Support (Mono)** 模块。）

编辑器插件 **MCP for Unity**（用于让 Claude Code 操作编辑器）在 `Packages/manifest.json` 中锁定在固定的提交上，确保两台电脑使用相同版本。

## 下一步
详见 [docs/PRODUCER_REVIEW.zh-CN.md](docs/PRODUCER_REVIEW.zh-CN.md)。简要来说：
- 在展示会上找 3–5 组玩家试玩（建议用两个手柄），记录解谜时间、提示使用和评分。
- 无障碍（文字大小、按键重绑定）；对话配上"咿呀"声；给猫起名字。

## 暂定分工
- **Jerry：** 角色控制器、合作机制、关卡搭建、游戏流程。
- **TongLin：** 角色和环境美术、动画、UI。
- **一起：** 世界观和故事、关卡设计、试玩测试、音效、预告片。
