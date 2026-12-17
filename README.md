<img align="right" src="Pippi/images/charui/char_select_char_name.png" width="124" alt="pippi">

# Pippi Mod

*自从 pippi 来到尖塔，连商人都开始收 pp 了。*

把 osu!standard 的吉祥物 **pippi** 带进《杀戮尖塔 2》。打出谱面换歌，提速、连击，争取一场 FC。现在，连 osu! 的主菜单也会出现在首领房。

[创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3842414269) · [下载 1.2.1](https://github.com/GH-Wuxin/pippi-mod/releases/download/v1.2.1/Pippi-1.2.1.zip) · [更新日志](https://steamcommunity.com/sharedfiles/filedetails/changelog/3842414269) · [反馈问题](https://github.com/GH-Wuxin/pippi-mod/issues)

**1.2.0 · 32 张新谱面，Light 重做。** 新增谱面构筑和三瓶专属药水，重做 Light 的 BPM、Combo、遗物和牌池。查看[中英更新日志](docs/CHANGELOG-1.2.0.md)与[规则详情](docs/LIGHT-V7.md)。

**1.1.0 · 25 张新卡，四幕新演出。** 新增 15 张白卡和 10 张蓝卡，调整 Vibro 和 Nightcore。125 张牌都有独立特效，四幕首领有了各自的舞台。详见[本次更新](docs/CHANGELOG-1.1.0.md)。

## 安装

模组 **1.2.1 正式版** 适配游戏的 **public-beta** 分支，最低游戏版本为 **0.115.0**。需要 [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) **3.4.9 或更高版本**。支持简体中文、英文、单人和多人联机。

- **工坊安装**　订阅 [Pippi](https://steamcommunity.com/sharedfiles/filedetails/?id=3842414269) 和 [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127)，在游戏中启用两者。
- **手动安装**　装好 BaseLib，关闭游戏，将发行附件 `Pippi-1.2.1.zip` 中的整个 `Pippi` 文件夹解压到游戏的 `mods` 目录。解压后应能直接看到 `mods/Pippi/Pippi.dll`、`Pippi.pck` 和 `Pippi.json`。GitHub 自动生成的 Source code 压缩包供开发使用。

同一模组只保留一份。联机前请全队更新至同一版本。如已订阅工坊版，请先移出旧的手动安装包。

## 这一局怎么打

pippi 有 **157 张角色卡牌**，其中 **7 张仅在联机时出现**。打出 **49 张谱面牌**中的任意一张就会播放对应曲目。连续打出不同谱面会切歌；同一首会接着播放。沿途还有 **51 件遗物**和 **16 个新事件**。

- **BPM** 在 Light 中用于支付谱面和技能效果。在普通模式，BPM 继续提供减费与峰值奖励。
- **Combo** 随攻击累积。Light 的多数攻击不因当前 Combo 自动增伤，部分牌可以花 Combo。首次达到 **1000 Combo** 解锁 **FC**。
- **pp** 来自战斗评级。打了多少回合、损失多少生命都会影响评级。pp 可以在商店抵扣金币，在休息处追加行动，也能用来支付部分事件选项。

Light 可以从起手的 **new beginnings** 与 **circles!** 体验切歌。首次开始播曲不计作切歌。之后更换到另一首，获得 2 点格挡，接着结算切歌相关效果。

Light 的「删除」会将牌移出本场战斗，不计作消耗。普通模式仍按消耗结算。

### 联机专属牌

| 卡牌 | 效果 |
| --- | --- |
| Host Rotate | 把剩余能量和这张牌交给队友，让对方抽牌。 |
| 观战 | 队友每次命中，你获得 Combo，对方获得格挡。 |
| Mutual | 和队友互相关注，打出攻击牌时给对方格挡。 |
| Multiplayer | 全队一起攻击同一个目标。 |
| TAG Co-op | 从出牌者开始，按座位轮流免费出牌。一人结束回合，全队结束回合。 |
| Ready | 全队耗尽能量结束回合时，一起获得格挡，下回合多抽牌。 |
| Collab | 每人再打出本回合自己的最后一张攻击牌。 |

### Light 和普通模式

新局默认开启 **Pippi Light**。关闭后使用普通模式，成长更快。两种规则下的部分卡牌、遗物、事件和敌人也有差异。

| 规则 | Light（默认） | 普通 |
| --- | --- | --- |
| BPM 上限 | 600 | 1000 |
| BPM 峰值奖励 | 首次达到 240 获得 1 敏捷，首次达到 600 获得手速 | 从 120 起，每升 25 交替获得 1 敏捷或 1 力量 |
| BPM 减费 | 不自动减费；按牌面支付 | 200 BPM 起可交替减 1 费；300 BPM 起可交替免费，并在抽牌时多抽 1 张 |
| 基础出牌奖励 | 攻击牌获得 10 Combo，技能牌获得 5 BPM | 手动攻击牌获得 20 Combo |
| Combo 奖励 | 首次达到 200 Combo 获得 1 力量；每次受到未格挡的伤害扣 5 Combo | 连击增伤；达标抽牌、回能和获得格挡 |
| FC（1000 Combo） | 攻击牌伤害提高 50%，每回合开始获得 1 力量 | 立即获得 30 格挡，本场能量上限 +2，伤害额外 ×3 |

Light 与普通模式的 Combo 上限都是 10000。Light 另有 3 瓶角色专属药水。普通模式下新增谱面采用强化版，保留不同的费用和资源收益。

恐惧模式还可以选择 HR、HD、DT、NC、FL、SD、PF 和白车等挑战。Light 也可以搭配挑战游玩。

## 前三幕

在标准或恐惧模式的非自定义对局中，只要队伍里有 pippi，**18 场普通遭遇、6 场精英战和 3 位首领**就会加入原有的遭遇池。同一场遭遇也可能有不同阵容。

| 幕 | 普通遭遇 | 精英 | 首领 |
| --- | --- | --- | --- |
| 第一幕 | 8 场，包括缩圈虫、奏乐小队、春待四叶草 | 拨浪鼓妖 | <img src="Pippi/images/monsters/main_menu/map.png" width="42" alt=""> 主菜单 |
| 第二幕 | 6 场，包括果怪群、巨鼓兽与同伴、两只旧谱幽灵 | 贪食果盘、幽灵光标 | <img src="Pippi/images/monsters/finale/map_chirou.png" width="42" alt=""> Chirou |
| 第三幕 | 4 场，包括音符虫群、校时术士、节奏兽群 | 四键守卫、一本木龙太、Agent J | <img src="Pippi/images/monsters/finale/map_taiko.png" width="42" alt=""> Taikonator 3000 |

模组设置可以指定前三幕的先古之民和首领。以下两项对所有角色生效。

- **只出现 Pippi 模组的先古之民**　前三幕依次遇到 Mani 和 Mari、mocha、Yuzu。
- **必定遇到 Pippi Mod Boss**　前三幕固定遇到表中的首领。A10 第三幕第一战照常抽取，第二战固定为 Taikonator 3000。队伍中没有 pippi 时，这个开关只加入三位首领。

也可以分别排除前三幕的 **Pippi 先古之民、普通怪、精英怪、Boss**。同类的「必定遇到」和「不会遇到」互斥，取消已勾选的一项即可切换。

遭遇设置默认关闭，在标准和恐惧新局生效。联机时由房主决定，开局后随存档保留。

### 第四幕

在上述非自定义对局中，队伍里有 pippi 就能在第三幕后进入独立的第四幕。前三幕的遭遇设置不影响第四幕。单独勾选 **不会遇到 ppy** 可跳过整幕，直接进入原版结局。

**与建筑师 Mod 等添加额外幕的模组不兼容。**

<details>
<summary>展开查看第四幕路线和最终首领</summary>

BanchoBot → 休息处 → Settings → 商店 → 休息处 → **ppy**。

Settings 的选择会影响最后一战。ppy 有多个阶段，白车有单独的战斗规则。塔顶对话可用右下角的 Skip 跳过，联机时需要全员同意。

</details>

## 反馈与开发

[提交问题](https://github.com/GH-Wuxin/pippi-mod/issues)时，请附游戏和模组版本、模式、当时的操作。遇到联机不同步，尽量保留房主和出错一端的同局日志，以及首次不同步报告。公开前请隐去个人信息。

[构建与测试](docs/BUILD.md) · [角色、美术和声音来源](art_source/monsters/README.md) · [联机卡牌署名](art_source/party_cards/README.md)

模组作者 **Wuxin**。本作为玩家创作，相关游戏、角色、音乐和商标归各自权利人所有。
