# Research Project 2：双人合作解谜平台游戏（暂定名）

[English](README.md) | **中文**

**团队：** Jerry Xu & TongLin
**引擎：** Unity 6.3 LTS（`6000.3.29f1`），3D（URP），C#
**类别：** 去一个陌生的领域。这是我们第一款完整的 Unity 游戏。

> **声明：** 这是一个非商业的学生项目。游戏以致敬的方式设定在类似 Blender 的界面里，但与 Blender 基金会没有任何关联，也未获其认可。MEOW-MUNCH 是虚构品牌。详见 [NOTICE.md](NOTICE.md)。
>
> **当前版本：** 见 [Releases](../../releases) 和 [CHANGELOG.md](CHANGELOG.md)。**开发日志：** [docs/DEVLOG.md](docs/DEVLOG.md)。所有工作都在 `main` 分支上进行；每个版本都打了标签，可以随时恢复（见更新日志）。

## 当前方向
一款**3D、本地双人合作的解谜平台游戏**，采用**固定的高角度（接近等距）视角**。主要参考两部作品：

- ***Pode***：两个性质相反的角色**为彼此改造环境**（共生式合作）。每个房间都是一个独立的**箱庭（微缩场景）**，房间的布局本身就是完整的谜题。镜头在房间之间平滑过渡，**没有 UI 提示**，只靠视觉线索。
- ***River Tails: Stronger Together***：**固定的高角度跟随镜头**、**互补的角色特性与体型**，以及**水上/水下的双层空间**。一个角色怕水，另一个角色可以到水下触发机关。

我们研究的是这些游戏的设计方法，而不是照搬它们的内容。角色、关卡和故事都是我们自己的。

## 故事与世界观
**Polly**（女，工作室的建模师）和 **Rick**（男，绑定师兼动画师）正在用 **Blender** 为虚构的猫粮品牌 **MEOW-MUNCH** 制作一支电视广告。主角是一只黄琥珀色眼睛的深灰色小猫，灵感来自 *Flow* 里的猫。客户截止时间的前一晚，Blender 卡死，把两人吸进了文件里。要出去，他们必须从内部把这个未完成的镜头走完整条制作流程：**建模 → 绑定 → 动画 → 灯光 → 渲染**，每个阶段一关。最后一帧渲染完成时，它会变成回家的门。

故事里没有反派，只有**截止时间**。如果时间到了他们还没逃出去，文件就会不保存直接关闭，他们和里面的整个世界都会消失。解谜房间不计时，每一关最后都有一段要跑在清理之墙前面的"截止冲刺"。

在 Blender 里，**Polly** 变成了一个沉重的低多边形**网格**（实体、有影子、会沉进节点层、能挤出和推动方块）。**Rick** 变成了一副没有重量的**骨架**（跳得高、能画曲线、能驱动约束、没有影子、渲染里看不见）。没有骨架的网格动不了，没有网格的骨架看不见，所以每个房间都需要两个人。在结局里，他们会绑定成一个角色。

画面和 UI 参考 **Blender 默认深色主题**：灰色视口和红绿网格轴，Polly 是 Blender 橙 `#E87D0D`，Rick 是 Blender 蓝 `#265787`；标题画面是启动画面，选关是工作区标签，状态栏显示截止时钟，暂停是饼菜单。

完整设计（角色、配色与 UI、全局规则、截止时间、五个关卡、能力进度，以及和现有代码的对应关系）见 **[docs/GAME_DESIGN.zh-CN.md](docs/GAME_DESIGN.zh-CN.md)**。**正式版关卡设计**（序章、五个关卡各四个房间、尾声，以及每一关的风格概念）见 **[docs/LEVEL_DESIGN.zh-CN.md](docs/LEVEL_DESIGN.zh-CN.md)**。角色设定、三个外观版本和 MEOW-MUNCH 标志见 **[docs/CHARACTERS.zh-CN.md](docs/CHARACTERS.zh-CN.md)**，参考图片和署名见 [docs/references](docs/references/README.md)。

![MEOW-MUNCH](docs/art/meow-munch-logo.png)

## 可玩 Demo（3 关，灰盒，Blender 外观）
这个 Demo 是核心机制的灰盒，已经用 Blender 配色和 Polly、Rick 换了皮。之后会把这些房间重建成五个制作流程关卡。

| | **Polly**（P1，Blender 橙） | **Rick**（P2，Blender 蓝） |
|---|---|---|
| 身体 | 沉重的橙色网格，慢，只能小跳（约 0.9 米） | 轻盈的蓝色骨架，带一个控制圈，快，跳得高（约 2 米） |
| 节点液（青绿色水池） | 会下沉，可以在池底行走 | 不能碰（会回到房间的自动保存点） |
| 能力（互动键） | 橙色工具图标：挤出柱子、接通节点接口（升起桥、让节点液上涨） | 蓝色工具图标：沿墙画出一条曲线 |
| 其他 | 能移动方块（红/蓝移动操纵器），能压下重型压板 | 太轻，压不动重型压板 |

两个角色都能攀爬曲线。地上的工具图标**只有在能使用它的角色站在附近时才会亮起**，这是游戏里唯一的提示。黄色的节点连线表示每个开关控制什么。顶部标题栏是选关（工作区标签），底部状态栏显示自动保存和"Saved"提示。每个出口旁边都有占位的猫和一罐 MEOW-MUNCH。

| 关卡 | 房间 | 教会玩家什么 |
|---|---|---|
| 1. The Blockout（粗模） | 台阶 → 高台 | Rick 能跳上 Polly 跳不上的地方；Rick 画一条曲线让 Polly 爬上去；Polly 在 Rick 脚下挤出柱子。 |
| 2. Node Pools（节点池） | 水池 → 大池 | 节点层：Polly 沉进节点液，接通接口升起一座桥，从台阶爬上岸；然后让节点液上涨，漂浮的节点随之升起，让 Rick 过去。 |
| 3. Mesh and Armature（网格与骨架） | 浅滩 → 闸门 → 高台 | 综合运用：把方块推进池里当踏石，压住重型压板，画曲线翻过墙，再用柱子加曲线登上最后的高台。 |

每个房间都是一个箱庭，有自己的镜头构图，同时也是自动保存点。

### 操作
| | 移动 | 跳跃 | 互动 |
|---|---|---|---|
| Polly（P1） | WASD | 空格 | E |
| Rick（P2） | 方向键 | 右 Shift | 回车 |
| 手柄（按连接顺序对应玩家） | 左摇杆 / 十字键 | 下键（A / ×） | 左键（X / □） |

`R` 重开本关，`N` 跳到下一关，按住 `Tab` 显示操作说明。

### 运行
1. 用 Unity `6000.3.29f1` 打开项目。
2. 打开 `Assets/Game/Scenes/Level01_Blockout.unity` 并点击 Play。两个玩家都到达出口框后会自动进入下一关。
3. 修改机制后如果要重新生成关卡，使用菜单 **Co-op 3D → Build Demo Levels**。关卡由 `Assets/Game/Scripts/Editor/PuzzleLevelBuilder.cs` 中的代码生成，所以布局很容易调整，也方便在 diff 里审阅。

### 测试
`Assets/Game/Tests/PlayMode/DemoLevelTests.cs` 里是每个机制的 Play Mode 回归测试：每个角色的能力和限制、曲线、挤出的柱子、沉入节点液和回退、接口、节点液上涨和漂浮的节点、推方块、重型压板以及过关判定。推送代码前请在 **Window → General → Test Runner → PlayMode** 中运行。

### 项目结构
```
Assets/Game/
  Scripts/            Coop3D.Runtime 程序集
    Player/           PlayerController（两个角色、输入、攀爬、水、推动）
    Camera/           CoopCamera（每个房间的固定构图，平滑过渡）
    Level/            LevelManager（Blender 风格标题栏和状态栏）、Room、Goal、KillZone
    Mechanisms/       AbilitySpot、VineGrowth、Climbable、WaterVolume、Floater、
                      PushBlock、PressurePlate、PoweredMover、KinematicMover、Activatable
    Theme/            BlenderTheme（配色：Blender 界面色 + Polly 橙 / Rick 蓝）
    Editor/           PuzzleLevelBuilder（生成场景和材质）
  Tests/PlayMode/     DemoLevelTests
  Scenes/、Materials/ 由生成器创建
Assets/_Legacy/OutOfFrame2D/   最初的 2D 原型，留作参考
```

## 项目历史与回滚点
每个里程碑都有一个**版本标签**和对应的 **GitHub Release**。完整列表、每个版本的改动以及如何回滚，见 **[CHANGELOG.md](CHANGELOG.md)**。

| 版本 | 内容 |
|---|---|
| `v0.1.0` | 项目提案和空的 Unity 项目 |
| `v0.2.0` | 最初的 **"Out of Frame"** 2D 原型（完整提案在该版本的 README 中） |
| `v0.3.0` | 受 *Biped* 启发的 5 关灰盒 Demo（已被取代） |
| `v0.4.0` | 受 *Pode* / *River Tails* 启发的 3 关 Demo（Stone + Sprout） |
| `v0.5.0`–`v0.7.0` | 制作流程故事、Blender 设定、角色和 MEOW-MUNCH（设计文档） |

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
- 把 Demo 换皮成第 1 关（建模）和第 2 关（绑定），再制作动画、灯光和渲染关（开发顺序见设计文档第 7 节）。
- 决定还没确定的故事问题（设计文档第 8 节）。
- 用真正的模型（Maya/Blender）替换占位几何体，并加入动画。
- 请同学试玩这三关，调整跳跃高度、间距和节奏。
- 标题画面、选关、音效和独立打包版本。

## 暂定分工
- **Jerry：** 角色控制器、合作机制、关卡搭建、游戏流程。
- **TongLin：** 角色和环境美术、动画、UI。
- **一起：** 世界观和故事、关卡设计、试玩测试、音效、预告片。
