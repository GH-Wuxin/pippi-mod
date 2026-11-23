# Pippi Mod

Pippi 是一名偶然路过尖塔、想让大家试试 osu! 的音游少女。这个《杀戮尖塔 2》非官方角色 Mod 由 Wuxin 制作。

## 游玩

在游戏的 Beta 分支中启用 Pippi 和 BaseLib。可以直接从 Steam 创意工坊订阅。[Pippi](https://steamcommunity.com/sharedfiles/filedetails/?id=3842414269) · [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127)

- 累积 **BPM** 可获得交替的敏捷与力量，并在高 BPM 时享受有次数预算的减费、抽牌和格挡。
- 每有 10 **Combo**，对敌伤害提高 1%，基础倍率最高 ×2。首次达到 1000 Combo 后，本场永久获得额外 ×3 伤害、30 格挡及一次攻击／格挡技能检索；之后掉 Combo 不会失去该成就。
- 战斗评级会奖励 **pp**，可在商店抵付金币、在火堆追加行动，也可用于部分事件。

当前 `main` 为 **0.4.0-Beta 首轮平衡版本**；GitHub 源码版本不代表创意工坊已经同步发布。原有分幕 Hard Rock 敌人生命倍率和力量增长时序保持不变，My Love 保持原数值及逐段敏捷收益。17 张谱面卡的音频行为保留：同一首曲子继续播放，换谱切歌，歌曲放完或战斗结束时停止。

## 0.4 平衡改动

- **白蓝牌随战斗成长。**本战最高 BPM 决定成长档 `q`，明确标记的攻击与防牌使用该成长；降低当前 BPM 不会倒扣成长。成长格挡 `G = 已通关幕数 × 6 + q × 3`，每份原牌与复制品每个自己的回合共享一次，仅加在首段，不重复放大多段格挡。
- **缓解起手和坏手。**一／二／三幕基础抽牌为 5／6／7，首个自己回合获得 8／16／24 无加成格挡。每场可使用一次“重整”：将至多 3 张手牌放至抽牌堆底，其中至多 2 张状态牌可改为消耗，再进行等量基础抽牌。
- **高 BPM 保留强度，限制资源循环。**上限 450；200／300 档提供减费／免费，每个自己回合最多 8 次实际省费。300 档前 6 次手动出牌各获 8 无加成格挡，追加抽牌共用 3 张额度。出牌不再自然掉速，改在回合末自然衰减。
- **受伤仍能继续构筑。**每轮首次敌方或状态来源实际失血损失 20% Combo，最多 120，并有最高 Combo 一半、最多 500 的受伤保底。主动支付 Combo 不受该保底保护，也不会因受伤被退款。
- **回放保留有限爆发。**额外结算继续造成伤害、原生格挡和减益；抽牌、能量、回收等资源效果只在首次结算。临时改费只供下一次手动使用；自动队列固定快照并按原牌去重；关键消耗不能被去消耗附魔移除。

[完整实施规格与全部 93 张牌的数值表](docs/Balance-v0.4.md)包含普通／升级效果、pp 收益、资源规则和实机回归清单。Hard Rock 的构筑要求接近原版 A10 是调参目标，仍需真实战斗日志和多局试玩验证。

## 从源码构建

项目使用 C#，目标框架为 `.NET 9`。构建需要本机安装的《杀戮尖塔 2》Beta、支持该目标框架的 .NET SDK，以及带 C# 支持的 MegaDot 4.5.1.m.14 和对应导出模板。

在项目根目录创建 `Directory.Build.props`，把下面的示例路径换成本机的游戏目录和 MegaDot 控制台程序。

```xml
<Project>
  <PropertyGroup>
    <Sts2Path>D:/SteamLibrary/steamapps/common/Slay the Spire 2</Sts2Path>
    <GodotPath>D:/Tools/MegaDot/MegaDot_v4.5.1-stable_mono_win64_console.exe</GodotPath>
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

引用模式使用 `Book.StS2.RefLib 0.113.1-beta`、`BaseLib 3.4.8` 和 `.NET 9`，跳过游戏目录检查、模组复制和 PCK 导出。它不提供可运行的游戏，也不验证 Harmony 运行时挂钩、Godot 界面、多人同步或实际胜率。回归程序直接测试生产代码中的 Combo、受伤保底、成长与自然衰减公式及边界；可游玩资源包仍须按上面的本机流程构建并完成实机检查。
