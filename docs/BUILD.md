# 构建 Pippi

只想游玩时，请使用 [发行附件](https://github.com/GH-Wuxin/pippi-mod/releases/tag/v1.0.1) 或[创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3842414269)。

玩法代码在 `PippiCode/`，游戏资源和简中、英文文本在 `Pippi/`。本目录中标明早期版本的设计记录保留了当时的数值。1.0.1 的规则见[项目首页](../README.md)和当前代码。

## 不向游戏安装 Mod 的检查

需要能编译和运行 `net9.0` 的 .NET SDK 和运行时。首次还原依赖需要访问 NuGet。在仓库根目录运行以下命令。

```powershell
dotnet build Pippi.csproj -p:UseReferenceAssemblies=true "-p:Sts2Path=D:/SteamLibrary/steamapps/common/Slay the Spire 2"
dotnet run --project tests/Pippi.Balance.Tests/Pippi.Balance.Tests.csproj -c Release
```

第一条命令只读取本机 0.115.0 的程序集，使用 BaseLib 3.4.9 和 ModAnalyzers 0.2.1，不复制到游戏的 mods 目录，也不导出资源包。0.114.0 的引用包不再适用于此分支。第二条运行独立的规则测试。两项检查都不启动游戏。动画、联机和运行时挂钩还需在游戏里验证。

## 构建可游玩版本

1. 准备《杀戮尖塔 2》public-beta、本机的 BaseLib、支持 C# 的 MegaDot 4.5.1.m.14 和对应导出模板。此分支使用游戏 0.115.0 的程序集构建；1.0.1 仍属于 0.114.0。
2. 在仓库根目录创建本地 `Directory.Build.props`，将示例路径替换为自己的游戏目录和 MegaDot 控制台程序。此文件已被 Git 忽略。
3. 用 MegaDot 打开 `project.godot`，等待导入完成。如果之前用过引用模式，先用正常参数重新构建程序集。
4. 关闭游戏，再执行下方的发布命令。默认会写入所选游戏目录的 `mods/Pippi`。想保留现有安装时，请先备份或通过命令行指定另一个 `ModsPath`，路径末尾保留斜杠。

```xml
<Project>
  <PropertyGroup>
    <Sts2Path>D:/SteamLibrary/steamapps/common/Slay the Spire 2</Sts2Path>
    <GodotPath>D:/Tools/MegaDot/MegaDot_v4.5.1-stable_mono_win64_console.exe</GodotPath>
    <BaseLibPackageVersion>3.4.9</BaseLibPackageVersion>
    <ModAnalyzersPackageVersion>0.2.1</ModAnalyzersPackageVersion>
  </PropertyGroup>
</Project>
```

```powershell
dotnet publish Pippi.csproj -c Release
```

普通 `dotnet build` 会复制程序集和清单。上面的 `publish` 还会用 `BasicExport` 导出资源包。手动分发时保留 `Pippi/Pippi.dll`、`Pippi/Pippi.pck` 和 `Pippi/Pippi.json`。正常构建会根据实际还原的 BaseLib 版本写入清单，请核对依赖版本。

## 进一步测试

- `tests/Pippi.Whitecar.Native.Tests` 使用游戏程序集检查补丁目标和相关规则。构建时传入 `-p:Sts2DataDir=游戏程序集目录`。运行时依次传入该目录和测试用 `Pippi.dll` 路径，并将配套的 `BaseLib.dll` 放在测试 DLL 旁边。
- `tests/Pippi.Replay.Tests` 含隔离游戏环境使用的检查工具。构建 `ReplayCheck.csproj` 时用 `GameDir` 指定测试游戏目录，必要时另外指定 `BaseLibDir` 和 `Candidate`。请使用独立的测试环境和存档。
