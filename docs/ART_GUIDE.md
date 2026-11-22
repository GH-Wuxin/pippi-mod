# Pippi 美术资源指南

所有最终 PNG 放在 `Pippi/images/` 下；源文件（PSD / CLIP / AI）放在项目根目录的 `art_source/`，不会被装进 `.pck`。

## 1. 角色 UI

| 文件 | 尺寸 | 用途 |
|---|---|---|
| `Pippi/images/charui/char_select_char_name.png` | 132 × 195 | 选人界面立绘（未解锁） |
| `Pippi/images/charui/char_select_char_name_locked.png` | 132 × 195 | 选人界面立绘（锁定） |
| `Pippi/images/charui/character_icon_char_name.png` | 128 × 128 | 角色图标 / 战斗 UI 头像 |
| `Pippi/images/charui/map_marker_char_name.png` | 128 × 128 | 地图上的角色标记 |
| `Pippi/images/charui/big_energy.png` | 74 × 74 | 大能量图标 |
| `Pippi/images/charui/text_energy.png` | 24 × 24 | 文本中的能量符号 |
| `Pippi/mod_image.png` | 420 × 420 | mod 列表 / 创意工坊封面 |

命名里的 `char_name` 是模板占位名，定稿后建议改成 `pippi` 并同步修改 `PippiCode/Character/Pippi.cs` 里的路径。

## 2. 卡牌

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
