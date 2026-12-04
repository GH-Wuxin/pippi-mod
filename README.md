# Pippi Mod · Beta 0.9.0

Pippi 是一名偶然路过尖塔、想让大家试试 osu! 的音游少女。

## Beta 0.9.0

Pippi 接下了推广 osu!lazer 的差事。路过商店和休息处时，你可以听听她和商人聊得怎么样。

这一版调整了 Hard Rock 的生命与力量成长、白车下的怪物和恐惧支配，并重做了白车 ppy 的四个阶段。联机增加了快速演出，OOPARTS 的减益和 300 的手牌标记也有调整。修复了获得 Lazer 或 osu! 时融合可能中断奖励领取的问题。

## 游玩

在游戏的 Beta 分支中启用 Pippi 和 BaseLib。可以直接从 Steam 创意工坊订阅。[Pippi](https://steamcommunity.com/sharedfiles/filedetails/?id=3842414269) · [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127)

[查看已发布版本](https://github.com/GH-Wuxin/pippi-mod/releases) · [查看更新日志](https://steamcommunity.com/sharedfiles/filedetails/changelog/3842414269)

新开局默认使用 Light。可以在模组设置里切换，联机由房主选择，新局会把规则写进存档，升级前开的局沿用普通规则。

- Light 每场战斗首次达到或超过 200 BPM，立即获得 1 点能量。
- Light 的 **miss** 可以消耗另一张手牌换 1 点能量，**Z X Z** 每回合首次手动按攻击、技能、攻击的顺序出牌获得 2 点能量，**Galaxy Collapse** 从下一回合开始增加 1 点能量和 1 张抽牌。
- 手动安装时，将发行压缩包中的整个 `Pippi` 文件夹解压到游戏的 `mods` 目录，并启用 BaseLib 3.4.8 或更高版本。

### 普通规则

- **BPM** 的峰值每跨 25 点交替获得敏捷或力量。在 200／300 档出牌会为下一张牌提供减费／免费，300 档每次抽牌多抽一张。
- 每有 10 **Combo**，对敌伤害提高 1%，基础倍率最高 ×2。200 Combo 时每回合首次达标出牌获得 1 能量。首次达到 1000 Combo 解锁 FC，本场额外 ×3 伤害、能量上限 +2，并在解锁时获得 30 格挡。
- 战斗评级会奖励 **pp**，可在商店抵付金币、在火堆追加行动，也可用于部分事件。

17 张谱面卡按打出的谱面切换歌曲，同一首曲子继续播放，歌曲放完或战斗结束时停止。

## 0.4 平衡改动

- **白蓝牌随战斗成长。**本战最高 BPM 决定成长档 `q`，明确标记的攻击与防牌使用该成长；降低当前 BPM 不会倒扣成长。成长格挡 `G = 已通关幕数 × 6 + q × 3`，每份原牌与复制品每个自己的回合共享一次，仅加在首段，不重复放大多段格挡。
- **缓解起手和坏手。**一／二／三幕基础抽牌为 5／6／7，首个自己回合获得 8／16／24 无加成格挡。
- **高 BPM 交替优惠。**上限 600。出牌按 200／300 档扣 15／35 BPM。每张牌轮流触发或消耗优惠，0 费牌也会消耗下一张牌的优惠。
- **受伤仍能继续构筑。**每轮首次敌方或状态来源实际失血损失 20% Combo，最多 120，并有最高 Combo 一半、最多 500 的受伤保底。主动支付 Combo 不受该保底保护，也不会因受伤被退款。
- **卡牌重放。**攻击增益、技能资源和能力逐次结算。手动出牌效果按实际手动出牌次数触发，一次性胜利奖励按原牌计。

[早期设计记录](docs/Balance-v0.4.md)保留了当时的卡牌与资源数值。当前效果以游戏内说明为准。

## 从源码构建

项目使用 C#，目标框架为 `.NET 9`。构建需要本机安装的《杀戮尖塔 2》Beta、支持该目标框架的 .NET SDK，以及带 C# 支持的 MegaDot 4.5.1.m.14 和对应导出模板。

在项目根目录创建 `Directory.Build.props`，把下面的示例路径换成本机的游戏目录和 MegaDot 控制台程序。

```xml
<Project>
  <PropertyGroup>
    <Sts2Path>PATH_TO_YOUR_STS2_INSTALL</Sts2Path>
    <GodotPath>PATH_TO_YOUR_MEGADOT_CONSOLE_EXE</GodotPath>
  </PropertyGroup>
</Project>
```

首次构建时，先用 MegaDot 打开 `project.godot` 并等待资源导入完成。关闭游戏后，在项目根目录运行以下命令。

```powershell
dotnet publish Pippi.csproj -c Debug
```

构建会把模组程序集、资源包和清单复制到游戏的 `mods/Pippi` 目录。玩法代码在 `PippiCode/`，游戏加载的场景、图片、音频和中英文文本在 `Pippi/`。

### 无游戏安装的编译检查

只检查 C# 和 API 兼容性时，可以使用固定版本的公开引用程序集，无需配置游戏或 MegaDot 路径：

```bash
dotnet build Pippi.csproj -p:UseReferenceAssemblies=true
dotnet run --project tests/Pippi.Balance.Tests/Pippi.Balance.Tests.csproj
```

引用模式使用 `Book.StS2.RefLib 0.113.1-beta`、`BaseLib 3.4.8` 和 `.NET 9`，跳过游戏目录检查、模组复制和 PCK 导出。它不提供可运行的游戏，也不验证 Harmony 运行时挂钩、Godot 界面、多人同步或实际胜率。回归程序直接测试生产代码中的 Combo、受伤保底、成长与出牌 BPM 消耗公式及边界；可游玩资源包仍须按上面的本机流程构建并完成实机检查。
