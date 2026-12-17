# Pippi 美术资源指南

游戏内封面使用 `Pippi/mod_image.png`，其他角色图片放在 `Pippi/images/` 下。分层源文件和参考图放在 `art_source/`，导出时排除该目录。

## 1. 角色 UI

| 文件 | 尺寸 | 用途 |
|---|---|---|
| `Pippi/images/charui/char_select_char_name.png` | 132 × 195 | 选人界面立绘（未解锁） |
| `Pippi/images/charui/char_select_char_name_locked.png` | 132 × 195 | 选人界面立绘（锁定） |
| `Pippi/images/charui/character_icon_char_name.png` | 128 × 128 | 角色图标与战斗头像，透明底，去掉粉色外圈 |
| `Pippi/images/charui/map_marker_char_name.png` | 128 × 128 | 地图上的角色标记 |
| `Pippi/images/charui/big_energy.png` | 74 × 74 | 大能量图标 |
| `Pippi/images/charui/text_energy.png` | 24 × 24 | 文本中的能量符号 |
| `Pippi/mod_image.png` | 正方形，导入为 420 × 420 | 游戏内模组列表详情图。保留高分辨率原图，由导入设置缩小并生成 mipmaps |

游戏 0.114.0 的详情栏按原比例显示图片。Steam 创意工坊预览图由上传工具单独设置。

命名里的 `char_name` 是模板占位名，定稿后建议改成 `pippi` 并同步修改 `PippiCode/Character/Pippi.cs` 里的路径。

## 2. 卡牌

谱面牌直接使用对应难度的原始 BG。为适配卡框可等比缩放、裁切和调整取景，保留原图自带的文字、标志与颜色。判定圈、轨迹、按键和光效仅用于出牌演出。新谱面的导入步骤见 [Light 第七稿](LIGHT-V7.md)。

2026 年 12 月 9 日修订了 40 张卡图。先古牌沿用 Pippi 的角色画风，把主要动作、命中点和表情放在标题下方、说明框上方。先看完整人体，再检查带框的小图。Auto、Mod 形态、Hidden 和原有 osu! 实截卡面沿用 1.0.1。

简中和英文的「#1」在原版 1.0.1 中载入后只显示「1」。卡牌和对应能力的 JSON 标题使用 `"\\u00231"`，交给游戏的 SmartFormat 输出井号。修改文本时保留两道反斜杠。已分别检查普通卡名、升级卡名和能力提示。

| 类型 | 尺寸 | 路径 |
|---|---|---|
| 普通卡图（大） | 1000 × 760 | `Pippi/images/card_portraits/big/<card_id>.png` |
| 普通卡图（小） | 250 × 190 | `Pippi/images/card_portraits/<card_id>.png` |
| 全画幅卡图（大） | 606 × 852 | 同上，走 full-art 布局 |
| 全画幅卡图（小） | 250 × 350 | 同上 |

- `<card_id>` = C# 类名转小写 + 下划线。例如 `StrikePippi` → `strike_pippi.png`。
- 透明背景，PNG。
- 卡面文字、费用、边框都是游戏绘制的，**不要把文字和框画进卡图**。
- 重要内容避开四边，尤其底部描述区和左上费用区。
- 小图不是简单缩略图：缩小后仍要能看懂主体轮廓。

## 3. 遗物

| 文件 | 尺寸 | 路径 |
|---|---|---|
| 遗物图标 | 94 × 94 | `Pippi/images/relics/<relic_id>.png` |
| 遗物描边 | 94 × 94 | `Pippi/images/relics/<relic_id>_outline.png` |
| 遗物大图 | 256 × 256 | `Pippi/images/relics/big/<relic_id>.png` |

- 描边图是**纯白剪影 + 透明底**，用于高亮/发光，不是彩色描边。
- 大图用于遗物详情和奖励界面。

## 4. 药水

| 文件 | 尺寸 | 路径 |
|---|---|---|
| 药水 | 256 × 256 | `Pippi/images/potions/<potion_id>.png` |
| 药水描边 | 256 × 256 | `Pippi/images/potions/outline/<potion_id>.png` |

## 5. 能力 / Buff / Debuff

| 文件 | 尺寸 | 路径 |
|---|---|---|
| 能力小图标 | 64 × 64 | `Pippi/images/powers/<power_id>.png` |
| 能力大图标 | 256 × 256 | `Pippi/images/powers/big/<power_id>.png` |

## 6. 通用规范

- 全部 PNG，透明背景，sRGB。
- 不要烘焙任何文字；文本走 `Pippi/localization/eng/*.json`，以后加中文再放 `zhs/`。
- 角色剪影优先：先保证 128×128 和 94×94 下能认出是谁，再补细节。
- 选人图只有 132×195，不要画全身大场景，画半身/胸像最稳。
- 能量图标建议做成同一套视觉语言（形状一致、只换颜色/符号）。
- 同一角色的卡图统一光源方向、饱和度和描边粗细。

## 7. 接入流程

1. 源文件放进 `art_source/`，按 `charui / cards / relics / potions / powers` 建子文件夹。
2. 导出最终 PNG 到上表对应路径，文件名用小写下划线。
3. 在项目根目录执行：
   ```powershell
   dotnet build
   ```
4. 重启游戏。`PckPacker` 会自动把 PNG 转成 Godot 的 `.ctex` 并打进 `Pippi.pck`。
5. 进游戏看实际效果；卡图在 250×190 下不清楚就回改构图。

## 8. 首轮建议清单

先做这 6 张，足够让角色“像自己”：

- [ ] `char_select_char_name.png`（132×195）
- [ ] `character_icon_char_name.png`（128×128）
- [ ] `map_marker_char_name.png`（128×128）
- [ ] `big_energy.png`（74×74）
- [ ] 专属打击卡图（1000×760 + 250×190）
- [ ] 专属防御卡图（1000×760 + 250×190）

初始遗物图可以稍后补，先用占位。
