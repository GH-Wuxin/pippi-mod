<img align="right" src="Pippi/images/charui/char_select_char_name.png" width="124" alt="pippi">

# Pippi Mod

*自从 pippi 来到尖塔，连商人都开始收 pp 了。*

把 osu!standard 的吉祥物 **pippi** 带进《杀戮尖塔 2》。打出谱面换歌，提速、连击，争取一场 FC。现在，连 osu! 的主菜单也会出现在首领房。

[在创意工坊订阅 1.4.81](https://steamcommunity.com/sharedfiles/filedetails/?id=3842414269) · [下载 1.4.81](https://github.com/GH-Wuxin/pippi-mod/releases/download/v1.4.81/Pippi-1.4.81.zip) · [更新日志](https://steamcommunity.com/sharedfiles/filedetails/changelog/3842414269) · [反馈问题](https://github.com/GH-Wuxin/pippi-mod/issues)

> [!WARNING]
> **Ranked（默认）** 的角色强度参考蕾忍。**Loved** 模式极度超模，不保证游戏平衡。开局前在 **设置 → 游戏设置** 里向下滚动，点击 **Pippi 设置** 右侧的 **打开** 即可切换模式。联机时由房主决定。

原 **Light** 模式现称 **Ranked**，原普通模式现称 **Loved**。升级后会保留你已有的设置和存档。历史更新日志沿用当时的名称。

**1.4.81**　调整 Ranked 卡牌品质和效果、ppy 的转盘和香蕉，修正 Auto 卡面与设置入口。模组体积减小约 41%。[查看详细改动](docs/CHANGELOG-1.4.81.md)

**1.4.8**　调整 Ranked 的 17 张牌和香蕉。新增局内播放器、独立设置页和 5 种待机动作，重做部分卡牌演出。[查看详细改动](docs/CHANGELOG-1.4.8.md)

**1.4.5**　重做 Ranked 前三幕的部分事件，调整四幕先古遗物，新增 WIP、「自动」附魔和先古对话。更新残血动作，优化四场首领战。[查看详细改动](docs/CHANGELOG-1.4.5.md)

**1.4.1**　更新了 65 张卡面。Ranked 模式重做了 Tsukinami，新增愤怒姿态和喷火龙的专属演出，调整了第四幕事件、BanchoBot 的遗物和 ppy 的战斗机制。[查看详细改动](docs/CHANGELOG-1.4.1.md)

**ppy 在多人模式下可能强度过高。** 联机时请全队使用同一版本。

**1.4.0**　重做了 pippi 的战斗动作，新增「马拉松」和「跑道」。Ranked 模式提高了 Combo 收益，调整了部分卡牌，重做了 ppy 的第二至第四阶段。查看[详细更新日志](docs/CHANGELOG-1.4.0.md)。

**1.3.2.1**　修复ppy和Chirou的多人适配bug

**1.3.2 · Ranked 平衡调整。** 修改了部分卡牌、Combo、BPM 和遗物机制，调整了 Chirou、Taikonator 3000 和 ppy 的出招与回合，优化了特效和首领场地加载。查看[详细更新日志](docs/CHANGELOG-1.3.2.md)。

**1.3.1 · Loved 模式卡牌平衡与联机修复。** 调整Loved 模式的卡牌费用和删除机制，修复段位考核联机重赛投票。查看[详细更新日志](docs/CHANGELOG-1.3.1.md)。

**1.3.0 · Loved 模式重做。** 调整 Combo、BPM、切歌机制与初始牌组，重做大量卡牌、遗物和敌人，优化战斗动画，新增「删除」演出。查看[更新公告](docs/CHANGELOG-1.3.0.md)与[Loved 模式规则](docs/NORMAL-MECHANICS.md)。

**1.2.0 · 32 张新谱面，Ranked 重做。** 新增谱面构筑和三瓶专属药水，重做 Ranked 的 BPM、Combo、遗物和牌池。查看[中英更新日志](docs/CHANGELOG-1.2.0.md)与[当时的规则](docs/LIGHT-V7.md)。

**1.1.0 · 25 张新卡，四幕新演出。** 新增 15 张白卡和 10 张蓝卡，调整 Vibro 和 Nightcore。125 张牌都有独立特效，四幕首领有了各自的舞台。详见[本次更新](docs/CHANGELOG-1.1.0.md)。

## 安装

模组 **1.4.81 正式版** 适配游戏的 **public-beta** 分支，最低游戏版本为 **0.115.0**。需要 [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) **3.4.9 或更高版本**。支持简体中文、英文、单人和多人联机。

- **工坊安装**　订阅 [Pippi](https://steamcommunity.com/sharedfiles/filedetails/?id=3842414269) 和 [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127)，在游戏中启用两者。
- **手动安装**　[GitHub Releases](https://github.com/GH-Wuxin/pippi-mod/releases) 中如有对应版本的 `Pippi-版本号.zip`，将其中的 `Pippi` 文件夹解压到游戏的 `mods` 目录。也可以按[构建说明](docs/BUILD.md)自行编译。

同一模组只保留一份。联机前请全队更新至同一版本。如已订阅工坊版，请先移出旧的手动安装包。

## 这一局怎么打

pippi 有 **159 张角色卡牌**，其中 **7 张仅在联机时出现**。打出 **49 张谱面牌**中的任意一张就会播放对应曲目。连续打出不同谱面会切歌；同一首会接着播放。沿途还有 **51 件遗物**和 **16 个新事件**。

- **BPM** 在 Ranked 中用于支付谱面和技能效果。在 Loved 中，打出技能牌获得 10 BPM。能量不足时，超过 150 的部分每 50 BPM 可抵 1 点能量。
- **Combo** 随攻击累积。Loved 模式每次命中获得 20 Combo，每累计获得 100 Combo 抽一张牌。部分牌可以花 Combo。首次达到 **1000 Combo** 解锁 **FC**。
- **pp** 来自战斗评级。打了多少回合、损失多少生命都会影响评级。pp 可以在商店抵扣金币，在休息处追加行动，也能用来支付部分事件选项。

用初始牌 **new beginnings** 和 **circles!** 就能体验切歌。首次开歌不算切歌。之后换到另一首时，Ranked 获得 1 点格挡，Loved 抽 1 张牌。Loved 中首次切到一首新歌还会获得 1 点能量。

点击左侧播放器的粉色圆圈，随时点播永久牌组里的谱面。手动点歌从头开始，离开房间后继续播放。解除锁定后，音乐跟随当前谱面。打出其他谱面照常切歌，手动点歌不触发切歌效果。联机时可以在播放器里切换音源。

两种模式下，「删除」都会将牌移出本场战斗，不计作消耗。

### 联机专属牌

| 卡牌 | 效果 |
| --- | --- |
| Host Rotate | 把剩余能量交给队友，这张牌进入其弃牌堆。Ranked 中队友还会抽牌。 |
| 观战 | 本回合队友每次命中，你获得 Combo。 |
| Mutual | 和队友互相关注，打出攻击牌时给对方格挡。 |
| Multiplayer | 全队一起攻击同一个目标。 |
| TAG Co-op | 从出牌者开始，全队轮流免费出牌。Ranked 中全队本场战斗无法额外抽牌。Loved 中一人结束回合，全队结束回合。 |
| Ready | 全队耗尽能量结束回合时，一起获得格挡。Ranked 中下回合还会额外抽牌。 |
| Collab | 每人重放本回合自己的最后一张攻击牌。Loved 重放两次，Ranked 重放一次。 |

### Ranked 和 Loved

**Ranked** 是默认模式。选择 **Loved** 后，只要队中有 pippi，顶栏就会显示一颗粉色爱心，悬停可查看规则。两种模式的部分卡牌、遗物、事件和敌人也有差异。

| 规则 | Ranked（默认） | Loved |
| --- | --- | --- |
| BPM 上限 | 600 | 1000 |
| BPM 收益 | 首次达到 240 获得 1 敏捷，首次达到 600 获得手速 | 超出 150 的 BPM 可以跨回合储存，50 点抵 1 费 |
| 支付方式 | 按牌面支付 | 先扣能量，再用 BPM 补足差额。X 费只用实际能量 |
| 基础出牌奖励 | 攻击牌获得 15 Combo，技能牌获得 5 BPM | 每次命中获得 20 Combo，技能牌获得 10 BPM |
| Combo 收益 | 首次达到 200 Combo 获得 1 力量，每失去 1 点生命扣 5 Combo | 每累计获得 100 Combo 抽 1 张牌，受伤保留 Combo |
| FC（1000 Combo） | 攻击牌伤害提高 50%，每回合开始获得 1 力量 | 本场战斗造成三倍伤害 |

两种模式的 Combo 上限都是 10000。Loved 模式的 12 张初始牌包括 new beginnings 和 circles!。「连击」「手速」和 new beginnings 固有。「连击」四段全中再打出「手速」，可达 110 Combo 和 200 BPM。详见 [Loved 模式的卡牌与结算](docs/NORMAL-MECHANICS.md)。

恐惧模式还可以选择 HR、HD、DT、NC、FL、SD、PF 和白车等挑战。Ranked 也可以搭配挑战游玩。

## 前三幕

在标准或恐惧模式的非自定义对局中，只要队伍里有 pippi，**18 场普通遭遇、6 场精英战和 3 位首领**就会加入原有的遭遇池。同一场遭遇也可能有不同阵容。

| 幕 | 普通遭遇 | 精英 | 首领 |
| --- | --- | --- | --- |
| 第一幕 | 8 场，包括缩圈虫、奏乐小队、春待四叶草 | 拨浪鼓妖 | <img src="Pippi/images/monsters/main_menu/map.png" width="42" alt=""> 主菜单 |
| 第二幕 | 6 场，包括果怪群、巨鼓兽与同伴、两只旧谱幽灵 | 贪食果盘、幽灵光标 | <img src="Pippi/images/monsters/finale/map_chirou.png" width="42" alt=""> Chirou |
| 第三幕 | 4 场，包括音符虫群、校时术士、节奏兽群 | 四键守卫、一本木龙太、Agent J | <img src="Pippi/images/monsters/finale/map_taiko.png" width="42" alt=""> Taikonator 3000 |

在 **游戏设置 → Pippi 设置** 中可以指定前三幕的先古之民和首领，也可以关闭前三幕的 Pippi 随机事件。以下两项对所有角色生效。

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
