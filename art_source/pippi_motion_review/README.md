# Pippi 的出牌演出

游戏读的是 `Pippi/scenes/creature_visuals/performer` 里的骨骼和编排。当前目录有 `.gdignore`，负责从同一套脚本录制样片、复核动作、整理离线目录。所有生成物都写到项目旁的 `_pippi_performance_157`。样片不随游戏打包。

## 修改一张牌

1. 从游戏里的牌 ID 去掉前缀，转成小写。用这个键在 `attacks.gd`、`skills.gd` 或 `powers.gd` 里找到编排。Light 有独立动作的牌在 `variations.gd`，未列出的牌沿用基础动作。
2. 以 `strike_pippi` 为例，前四项为 `58, 18, "target", "strike"`。动作按 58 帧编排，第 18 帧为接触点，目光追踪敌人，使用打击的动作节奏。编排按每秒 60 帧计。实战落点受实际命中、选牌等待和速度设置控制。
3. 后面的关键姿势写成 `[时间, 身体姿势, 持笔姿势]`。需要松开辅助手时再填第四项手型。姿势取自 `stances.gd` 和 `gestures.gd`。时间严格递增，首尾留给自动就位与收势，接触点必须有对应的姿势。多段攻击在第六项列后续落点，跟随游戏实际段数循环使用。
4. 优先用重心、步幅、握距、手型和节奏做出差别。主手保持握笔的动作无需另画笔。确实需要离手时，在 `flights.gd` 补上松手、悬空、回落、接住的时刻和轨迹。Overaim 使用 `pippi_tossed_stylus.gd` 的实际目标与弹跳路径。
5. 影响牌库或演示情景时，同步本目录的 `titles.json` 和 `example_deck.gd`。前者供浏览器显示，后者只为排练提供角色位置、目标和命中时点。实际出牌从 `PippiCardFolio.BeginPose` 进入，`PippiSignatureAttack` 将真实命中事件送到各自的角色。

## Auto 的数位板

角色的数位笔离手后，`pippi_auto_machine.gd` 用同一套局部坐标绘制板面并给出笔尖位置。身体进入保持姿势后，笔仍按经过时间运动。最外层 Auto 结束时，演出才进入接笔段。出牌通知按角色送到 `note_auto_card`，只改变数位板上的提示灯和笔迹。

`check auto` 同时创建五个队友角色，向使用 Auto 的角色连续发送攻击、格挡、技能、能力和道具请求。客户端测试名为 `normal-charts-performer-auto-live`、`light-charts-performer-auto-live`，另有 `-fast` 和 `-capture`。普通快速用例含第二张 Auto，用来检查嵌套出牌。

## 回归检查

在这个目录用 PowerShell 7.4 或更高版本运行脚本。默认使用同级工具目录内的 MegaDot 4.5.1，可通过 `-Engine` 指定本地引擎路径。首次运行或修改图片后执行 `setup`。之后每次检查都会复制最新脚本。脚本共用一个测试工程，按顺序运行。

```powershell
.\stage.ps1 setup
.\stage.ps1 check poses
.\stage.ps1 check gold
.\stage.ps1 check auto auto_mod
.\stage.ps1 check auto auto_mod 'light,plus,instant,30'
.\stage.ps1 check audit all brief
.\stage.ps1 check audit all 'light,plus,brief'
.\stage.ps1 check anatomy all final
.\stage.ps1 check anatomy all 'mobile,light,plus'
.\stage.ps1 check anatomy all 'instant,30'
.\stage.ps1 check joins all final
.\stage.ps1 check joins all 'light,instant,30'
.\stage.ps1 render wash
.\stage.ps1 render wash -Driver opengl3
.\stage.ps1 render sheet repeat_slider wide
.\stage.ps1 render sheet touch_device_mod 'hand,macro'
```

- `gold` 逐帧比较原先精修的 7 段动作所用的 43 根骨骼、眼睛与嘴部。它依赖保留在本机的 `pippi_motion_lab` 至 `pippi_motion_lab_v7`。单独检出项目而没有这些参考文件时，可运行其他检查。
- `audit` 检查动作能否进入、命中、归位。`anatomy` 检查握点、视线、控笔、键位和触控板，还能传 `pause`、`nohits`、`fast`、`120` 作为选项。`joins` 在不同阶段插入下一张牌，包含离手时中断。
- `wash` 以不同位置、朝向、缩放绘制 Hidden，比较前后侧实际亮度，并在解除时复核清屏。检查图和数据分别在 `shots` 与 `reports`。

## 性能和画面对照

在相同的引擎、显卡和驱动下复测。关闭其他渲染任务，先在修改前留底，保留同一测试目录，再改脚本、运行第二组。不要把第一次的 `original` 当作复测名称，它会重新建立参考图。

```powershell
.\stage.ps1 render throughput all before -Driver opengl3
.\stage.ps1 render pixels all original -Driver opengl3
.\stage.ps1 render pixels all 'original,light,plus' -Driver opengl3
.\stage.ps1 render throughput all final -Driver opengl3
.\stage.ps1 render refresh -Driver opengl3
.\stage.ps1 render pixels all final -Driver opengl3
.\stage.ps1 render pixels all 'final,light,plus' -Driver opengl3
```

`throughput` 只统计 1280×720 排练场。每组预热 75 帧，统计 360 帧，包括单人出牌、五人待机、一人出牌四人待机、五人齐出、五人齐出并附带特效。时间包含角色计算和渲染，独立于游戏战斗中的实际帧率。

`refresh` 在五个角色同屏时监听真实重绘，检查静止呼吸时保持上一帧的时长和关节位移，并在出牌、离手、收势和恢复单人时核对每帧都在更新。`pixels` 为每张牌取 9 个时刻对比原始像素，按每页最多 8 个角色记录变化。可附加 `macro` 做手部放大，或附加 `exact` 要求完全相同。报告保存在 `reports`，参考图与有变化的页面保存在 `tmp/pixels`。

## 重录样片

只修改一张牌时，可把 `all` 换成它的 ID。对选集和近景也有影响时，一并重录对应版本。完整目录需要下面这些取样。默认使用 `G:\Kdenlive\bin` 下的 FFmpeg 和 FFprobe，编码脚本可传 `-Tools`，剪辑脚本可设置 `PIPPI_VIDEO_TOOLS`。

```powershell
.\stage.ps1 render frames all
.\stage.ps1 render frames all 'light,special'
.\stage.ps1 render frames 'repeat_slider,combo,stream,combo_x2,bassdrop_freaks,touch_device_mod,the_big_black,operation_zenithfall,finger_switch' light
.\stage.ps1 render frames 'repeat_slider,stream,touch_device_mod,the_big_black' plus
.\stage.ps1 render frames the_big_black 'light,plus'
.\stage.ps1 render frames overaim 'light,solo'
.\stage.ps1 render frames idle
.\stage.ps1 render frames 'repeat_slider,overaim,miss' '120,detail'
.\encode.ps1
.\encode.ps1 -Check
.\gallery.ps1
node .\reels.cjs
node .\reels.cjs held
```

`reels.cjs held` 根据关键帧对齐 9 张握笔牌的样片，每组三张。只在两端补帧以便并排比较，动作中途的节奏保持不变。输出 `preview/held.mp4` 和 `preview/held.gif`。

打开 `preview/index.html` 可以搜索和筛选，按空格暂停，左右方向键逐帧，Z 切换全身、手部和眼神。切换手部或眼神时，画面跟随相应位置。离手牌可跳转到松手和接住的帧。

## 游戏客户端的测试

游戏端检查在 `tests/Pippi.Replay.Tests`，用项目的隔离环境执行。普通与 Light 各有以下几组。

- `charts-performer-registry` 核对真实模型 ID、OnPlay 进入点、两种升级状态与所属动作。共用 OnPlay 的谱面牌逐张核对。
- `charts-performer-live`、`charts-performer-fast` 和 `charts-motion-*` 用测试战斗检查手笔分离、落点、伤害段数、格挡和收势。
- `performer-party-2`、`performer-party-5` 需要本机多个隔离客户端和 TrialWire。逐客户端核对每位玩家的动作是否独立。
- `charts-performer-capture` 另需图形客户端、固定 60 帧和独立截图目录 `PIPPI_ACT4_FRAME_DIR`。将测试运行目录的短名称传给 `combat.ps1 -Run`，再运行 `gallery.ps1`。当两版录像和章节都齐全时，页面会启用实战对照按钮。

普通样片与录屏都静音。样片沿用游戏角色和骨骼，自己提供演示目标与背景。实战录像保留游戏本身的场地、界面、状态动画和出牌等待。
