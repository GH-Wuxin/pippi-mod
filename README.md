# Pippi Mod

Pippi 是一名偶然路过尖塔、想让大家试试 osu! 的音游少女。这个《杀戮尖塔 2》非官方角色 Mod 由 Wuxin 制作。

## 游玩

在游戏的 Beta 分支中启用 Pippi 和 BaseLib。可以直接从 Steam 创意工坊订阅。[Pippi](https://steamcommunity.com/sharedfiles/filedetails/?id=3842414269) · [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127)

- 累积 **BPM** 可以获得力量或敏捷，并在高 BPM 时降低卡牌费用。
- 每有 10 **Combo**，对敌伤害提高 1%，失去生命通常会断 Combo。
- 战斗评级会奖励 **pp**，可在商店抵付金币、在火堆追加行动，也可用于部分事件。

当前 `main` 包含本地试玩的分幕 Hard Rock 难度，以及 17 张谱面卡的音频改动。同一首曲子继续播放，换谱切歌，歌曲放完或战斗结束时停止。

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
