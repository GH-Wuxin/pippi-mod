# Pippi · 角色、美术和声音

Pippi 是 Wuxin 为《杀戮尖塔 2》制作的玩家模组。角色演出、战斗和对白包含模组自己的改编。相关角色、商标、图像、音乐和录音归各自权利人所有。

## 角色与图像

- pippi 和多位登场角色来自 [osu! 吉祥物](https://osu.ppy.sh/wiki/en/Mascots)。Chirou 由 pyun 设计，Taikonator 3000 由 Lemia-Chan 设计。
- 一本木龙太（Ryūta Ippongi）参考任天堂[《押忍！战斗！应援团》角色名簿](https://www.nintendo.co.jp/ds/aosj/character/index.html)。Agent J 参考任天堂[《Elite Beat Agents》说明书](https://csassets.nintendo.com/noaext/image/private/t_KA_PDF/DS_Elite_Beat_Agents)。
- 1.0.1 修正了选角立绘的左手，使用 ImageGen 局部重绘，保留原画的角色和背景。七张新增卡牌的图像及声音见[联机卡牌素材](../party_cards/README.md)。
- 1.1.0 的 Taikonator 3000 使用既有角色稿经 ImageGen 分层重绘。旧鼓楼的背景和鼓槌使用 ImageGen 制作。角色的表情、关节、鼓点和灯光由 Godot 控制。第四幕首领战的采样来源与加工记录见[四命战斗音效](../act4/ppy-score/README.md)。
- 部分新增角色插画使用 ImageGen 制作。战斗中的动作、轨迹和命中效果由游戏内动画与代码控制。
- 主菜单的图像、皮肤元素、界面音效、欢迎和退出语音来自 osu!stable。模组重新编排了动画和声音时机，保留原语音音高。部分判定、光标、断连和其他混合音效也使用了 osu!stable 的素材。见[主菜单素材清单](main_menu/media.json)。
- 第三幕结束时的 Skip 按钮使用 osu!stable 的 `osu!ui.dll` 内置图像 `play-skip@2x`。投票人数由模组单独绘制。

## 采样与改编

- [SCC Taiko Drums v1.0](https://www.schristiancollins.com/percussion) 由 S. Christian Collins 编程，使用 [Subaqueous](https://subaqueousmusic.com/free-taiko-drum-rack/) 的采样。模组采用 [Floe Ports 转换版](https://github.com/floe-audio/Taiko-Drums/tree/98b4bd1e35cebf0da9ed777aad3c1055e0024ff7)，对采样做了裁短、变调、滤波、叠加、声像和电平调整。相关改编鼓声沿用 [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/)。该许可仅适用于对应素材及其改编。
- [Kenney Impact Sounds 1.0](https://kenney.nl/assets/impact-sounds) 和 Versilian Studios LLC 的 [Versilian Community Sample Library](https://github.com/sgossner/VCSL/tree/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e) 按 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) 提供。模组对部分录音做了剪辑、变调、滤波和混音。
- 谱面曲目、游戏语音和混入的其他录音各自保留原有权利。上面的采样许可不涵盖整部模组。

## 查找具体声音

| 内容 | 来源记录 |
| --- | --- |
| 缩圈虫 | [分层记录](approach_bug_audio/layers.json)和 [Kenney 许可](approach_bug_audio/Kenney-License.txt) |
| 鼓兽、拨浪鼓妖 | [鼓兽](../../Pippi/audio/monsters/drum_beasts/credits.tres)和[拨浪鼓妖](../../Pippi/audio/monsters/rattle/credits.tres)的采样署名 |
| 第一幕合奏 | [原始录音清单](ensemble/samples.json) |
| 第二幕 | [普通遭遇](act2/sources.json)和[精英](hive_elites/sources.json)的录音来源 |
| 后续角色和首领 | [输入文件校验值](finale/samples.json)和[逐声部分层、变调与混音参数](finale/sounds.py) |

游戏内使用的文件在 [Pippi/audio/monsters](../../Pippi/audio/monsters)。部分随包的 `credits.tres` 保留制作预览时的备注。本页整理了正式版使用的素材及署名。
