<img align="right" src="Pippi/images/charui/char_select_char_name.png" width="124" alt="pippi">

# Pippi Mod · 1.0.0

*自从 pippi 来到尖塔，连商人都开始收 pp 了。*

把 osu!standard 的吉祥物 **pippi** 带进《杀戮尖塔 2》。打出谱面换歌，提速、连击，争取一场 FC。现在，连 osu! 的主菜单也会出现在首领房。

[创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3842414269) · [下载 1.0.0](https://github.com/GH-Wuxin/pippi-mod/releases/download/v1.0.0/Pippi-1.0.0.zip) · [更新日志](https://steamcommunity.com/sharedfiles/filedetails/changelog/3842414269) · [反馈问题](https://github.com/GH-Wuxin/pippi-mod/issues)

## 安装

模组 **1.0.0 正式版** 适配游戏的 **public-beta** 分支，最低游戏版本为 **0.114.0**。需要 [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) **3.4.8 或更高版本**。支持简体中文、英文、单人和多人联机。

- **工坊安装**　订阅 [Pippi](https://steamcommunity.com/sharedfiles/filedetails/?id=3842414269) 和 [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127)，在游戏中启用两者。
- **手动安装**　装好 BaseLib，关闭游戏，将发行附件 `Pippi-1.0.0.zip` 中的整个 `Pippi` 文件夹解压到游戏的 `mods` 目录。解压后应能直接看到 `mods/Pippi/Pippi.dll`、`Pippi.pck` 和 `Pippi.json`。GitHub 自动生成的 Source code 压缩包供开发使用。

同一模组只保留一份。用过早期 1.0.0 试玩包的玩家，请统一换成正式包，尤其是联机队伍。部分试玩包的版本号也叫 1.0.0。

## 这一局怎么打

pippi 有 **93 张角色卡牌**，其中 **17 张谱面牌**会播放对应曲目。打出另一张谱面可以切歌，同一首会接着放。沿途还有 **51 件遗物**和 **16 个新事件**。

- **BPM** 决定下一张牌能省多少能量。本场达到过的最高 BPM 还会带来敏捷和力量。
- **Combo** 随攻击累积，提供增伤、抽牌和能量。受伤会掉连击，首次达到 **1000 Combo** 解锁 **FC**。
- **pp** 来自战斗评级。打了多少回合、损失多少生命都会影响评级。pp 可以在商店抵扣金币，在休息处追加行动，也能用来支付部分事件选项。

例如，默认规则下，直接打出「等缩圈」能造成 16 点基础伤害。保留一至三回合，伤害依次升至 24、32、40。蓄满后还会先施加虚弱和易伤。升级后只需等两回合。

### Light 和普通模式

新局默认开启 **Pippi Light**。关闭后使用普通模式，成长更快。两种规则下的部分卡牌、遗物、事件和敌人也有差异。

| 规则 | Light（默认） | 普通 |
| --- | --- | --- |
| BPM 上限 | 400 | 600 |
| 峰值成长 | 从 120 起，每升 60 交替获得 1 敏捷或 1 力量 | 每升 25 交替获得 1 敏捷或 1 力量 |
| 200 BPM | 本场首次达到时获得 1 能量。每回合首次达标的手动出牌使本回合下一张手动牌减 1 费 | 出牌交替触发和使用减 1 费 |
| 300 BPM | 上述减费改为减 2 费 | 上述减费改为免费，每次抽牌多抽 1 张 |
| 手动打出攻击牌 | 获得 10 Combo | 获得 20 Combo |
| Combo 抽牌 | 手动攻击前达到 100／500，抽 1／2 张，每回合一次 | 攻击累积到 100／500 后，抽 1／2 张，每回合一次 |
| Combo 回能 | 手动攻击前达到 250，每回合一次 | 出牌前达到 200，每回合一次 |
| FC | 立即获得 12 格挡，本场能量上限 +1，Combo 增伤固定为 50% | 立即获得 30 格挡，本场能量上限 +2，伤害额外 ×3 |

Light 的两档减费共用每回合一次的机会。用掉减费的牌结算后，200 档扣 15 BPM，300 档扣 30 BPM。比如本回合第一次在 300 BPM 出牌，接着手动打出一张 2 费牌，这张牌就免费。若没有其他变速效果，结算后剩 270 BPM。

恐惧模式还可以选择 HR、HD、DT、NC、FL、SD、PF 和白车等挑战。Light 也可以搭配挑战游玩。

## 1.0.0 的前三幕

在标准或恐惧模式的非自定义对局中，只要队伍里有 pippi，**18 场普通遭遇、6 场精英战和 3 位首领**就会加入原有的遭遇池。同一场遭遇也可能有不同阵容。

| 幕 | 普通遭遇 | 精英 | 首领 |
| --- | --- | --- | --- |
| 第一幕 | 8 场，包括缩圈虫、奏乐小队、春待四叶草 | 拨浪鼓妖 | <img src="Pippi/images/monsters/main_menu/map.png" width="42" alt=""> 主菜单 |
| 第二幕 | 6 场，包括果怪群、巨鼓兽与同伴、两只旧谱幽灵 | 贪食果盘、幽灵光标 | <img src="Pippi/images/monsters/finale/map_chirou.png" width="42" alt=""> Chirou |
| 第三幕 | 4 场，包括音符虫群、校时术士、节奏兽群 | 四键守卫、一本木龙太、Agent J | <img src="Pippi/images/monsters/finale/map_taiko.png" width="42" alt=""> Taikonator 3000 |

模组设置里还有两个独立开关，标准和恐惧新局的所有角色都可以使用。

- **只出现 Pippi 模组的先古之民**　前三幕依次遇到 Mani 和 Mari、mocha、Yuzu。
- **必定遇到 Pippi Mod Boss**　前三幕固定遇到表中的首领。A10 第三幕第一战照常抽取，第二战固定为 Taikonator 3000。队伍中没有 pippi 时，这个开关只加入三位首领。

联机可以和其他角色组队。Light 和这两个开关由房主决定，开局后随存档保留。

### 第四幕

在上述非自定义对局中，队伍里有 pippi 就能在第三幕后进入独立的第四幕。**与建筑师 Mod 等添加额外幕的模组不兼容。**

<details>
<summary>展开查看第四幕路线和最终首领</summary>

BanchoBot → 休息处 → Settings → 商店 → 休息处 → **ppy**。

Settings 的选择会影响最后一战。ppy 有多个阶段，白车有单独的战斗规则。

</details>

## 反馈与开发

[提交问题](https://github.com/GH-Wuxin/pippi-mod/issues)时，请附游戏和模组版本、模式、当时的操作。遇到联机不同步，尽量保留房主和出错一端的同局日志，以及首次不同步报告。公开前请隐去个人信息。

[构建与测试](docs/BUILD.md) · [角色、美术和声音来源](art_source/monsters/README.md)

模组作者 **Wuxin**。本作为玩家创作，相关游戏、角色、音乐和商标归各自权利人所有。
