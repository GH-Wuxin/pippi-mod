# Pippi 玩法框架 v0.2（重新设计）

> 这次彻底删除 v0.1 的 Beat / Perfect / On Beat / Hold / Tempo。
> 新三支柱：**Combo（局内）**、**pp（单局内成长）**、**Mod（类充能球）**。

## 0. 设计变更

| v0.1 | v0.2 |
|---|---|
| 节拍 1–4 | 删除 |
| Perfect / Good | 删除 |
| On Beat / Downbeat | 删除 |
| Hold / Tempo | 删除 |
| Combo 0–10，完美 +1 / 良好 -1 | **Combo 0–30，攻击/Channel 上涨，挨打断连** |
| 无局外成长 | **pp 单局内表现等级（Rank）** |
| Mods 是稀有卡包 | **Mod 是核心充能球系统** |

一句话定位：

> Pippi 靠连续攻击叠 **Combo**，用 **Mod** 改装战斗，把每局表现换成 **pp** 单局内等级。

## 1. 核心循环

```
攻击 / Channel Mod
        ↓
     Combo 上涨
        ↓
Spend Combo / Evoke Mod
        ↓
     爆发伤害 / 防守
        ↓
受到未格挡伤害 → Combo 断
        ↓
重新叠 Combo
```

- **Combo** 是局内节奏：越连续，越强。
- **Mod** 是局内构筑：不同 Mod 决定这局怎么打。
- **pp** 是局外成长：这局打得好，下一局有更多 Mod/槽位/起始选项。

## 2. Combo

### 2.1 规则

- 范围：**0–30**。
- 获取：
  - 打出一张造成伤害的攻击牌：**+1**。
  - Channel 一个 Mod：**+1**。
  - Evoke 一个 Mod：**+2**。
  - 卡牌效果额外给 Combo。
- 中断：
  - **受到未格挡伤害时，Combo 归零**。
  - 完全格挡的伤害不会断连。
  - 有些效果可以防止断连（NF、Keep the Beat、遗物）。
- 消耗：
  - `Spend X Combo` 是主动消耗，不会触发“断连”相关的负面效果。
- 上限 30：
  - 到 30 显示 `MAX`，继续获取会被浪费，除非用 Spend 牌。
- 显示：
  - 一个大的 Combo 数字/状态图标，旁边显示 `MAX`。
  - MVP 先用状态图标，后面做 osu! 风格的大数字。

### 2.2 设计意图

- **鼓励进攻**：攻击才涨 Combo，龟缩流叠不起来。
- **格挡有价值**：挨打断连，所以必须防。
- **断连是“miss”**：符合 osu! 的体验，但完全格挡可以保护。
- **不是纯惩罚**：NF、Keep the Beat、遗物都能保护 Combo，给玩家构筑空间。

### 2.3 Combo 收益

- 阈值：**10 / 20 / 30**。
- 卡牌示例：
  - `Combo Strike`（1 费攻击）：造成 6 伤害。若 Combo ≥ 10，额外 4 伤害。
  - `Combo Guard`（1 费技能）：获得 6 格挡。若 Combo ≥ 10，额外 4 格挡。
  - `Finisher`（2 费攻击）：每 5 Combo 造成 2 伤害（最多 12）。
  - `Combo Break`（0 费攻击）：失去所有 Combo，每点 Combo 造成 2 伤害。消耗。
  - `Full Combo`（3 费攻击）：若 Combo = 30，对所有敌人造成 30 伤害；否则 10 伤害。消耗。
  - `Keep the Beat`（1 费能力）：下一次 Combo 即将断连时，防止它。每场战斗一次。

### 2.4 关键词

| 中文 | 英文 | 说明 |
|---|---|---|
| 连击 | Combo | 0–30，攻击/Channel 上涨，挨打断连 |
| 断连 | Combo Break | 受到未格挡伤害时归零 |
| 消耗连击 | Spend Combo | 主动消耗，不触发断连惩罚 |
| 全连 | Full Combo | 30 Combo 的条件 |

## 3. Mod（类充能球）

### 3.1 基础规则

- **槽位**：基础 **3 个**；本局 pp 达到 Rank C 后解锁第 **4 个**。
- **Channel（充能）**：
  - 把 Mod 放入空槽。
  - 如果槽满，先 **Evoke 最旧的 Mod**，再放入新的（类似故障机器人）。
- **Passive（被动）**：
  - 回合结束时，按槽位顺序触发每个 Mod 的被动。
- **Evoke（激发）**：
  - 卡牌触发，Mod 被移除并产生爆发效果。
- **Mod 是每个玩家独立的**，多人不共享。

### 3.2 Mod 列表（首发 6 个）

| Mod | 中文 | Passive（回合结束） | Evoke（激发） |
|---|---|---|---|
| **DT** | 双倍速 | 对随机敌人造成 3 伤害 | 获得 2 能量 |
| **HT** | 半速 | 获得 4 格挡 | 获得 12 格挡 |
| **HR** | 硬核 | 对随机敌人造成 5 伤害 | 对所有敌人造成 14 伤害 |
| **EZ** | 简单 | 获得 3 格挡 | 回复 5 生命 |
| **NF** | 不失败 | 每回合第一次未格挡伤害 -2 | 获得 15 格挡 |
| **SD** | 突然死亡 | 你的攻击 +2 伤害；你受到的攻击 +1 伤害 | 对随机敌人造成 18 伤害 |

后续扩展：

- **HD（隐藏）**：每第 3 张牌对随机敌人造成 4 伤害；Evoke 抽 2。
- **FL（手电筒）**：每第 4 张牌 +6 伤害；Evoke 对所有敌人施加 2 层易伤。

### 3.3 Channel / Evoke 卡牌

- `Channel DT`（1 费技能）：Channel 1 个 DT。获得 1 Combo。
- `Channel HT` / `Channel HR`：同上。
- `Random Access`（1 费技能）：Channel 1 个随机 Mod。获得 1 Combo。
- `Evoke`（1 费技能）：Evoke 最旧的 Mod。
- `Remix`（2 费技能）：Evoke 所有 Mod；每激发一个获得 1 能量。
- `Overclock`（2 费技能）：Channel 2 个随机 Mod。
- `Mod Stack`（2 费能力）：你的 Mod 被动在回合结束时额外触发一次。
- `Clean Run`（1 费技能）：若你有 3 个 Mod，获得 10 Combo。
- `Slot Expansion`（稀有）：本场战斗 +1 Mod 槽。

### 3.4 UI 方案

- **优先尝试复用故障机器人的充能球 UI/插槽**：
  - 如果引擎允许自定义角色使用 orb 系统，这是最省力的方案。
  - 需要先验证 `OrbModel` / `NOrbManager` 是否绑定死故障机器人。
- 如果不行，再做自定义 Mod 槽 UI：
  - 3–4 个圆形图标，显示 Mod 类型、被动/激发提示。
  - MVP 可以先用一个状态图标 + tooltip 代替。

## 4. pp（单局内表现等级 / Rank）

> 塔2 没有跨局成长，所以 pp 不做账号货币；它是**单局内**的表现积分，跑完重置。

### 4.1 获取

每场战斗结束结算：

```
pp = 1（基础）
   + floor(本场最大 Combo / 5)     （最多 +6）
   + 3（本场没有受到未格挡伤害）
   + 本场 Evoke 次数
   + 5（精英）
   + 10（Boss）
```

- 只增不减，断连不会扣 pp（断连已经惩罚 Combo，不再双重惩罚）。
- 逃跑/失败不结算该场。
- 一场普通战斗大约 5–10 pp；精英 10–15；Boss 15–20。
- 一局完整胜利大约 150–250 pp。

### 4.2 Rank 阈值与奖励

| Rank | pp | 本局内奖励 |
|---|---|---|
| D | 0 | 基础：3 个 Mod 槽 |
| C | 40 | **第 4 个 Mod 槽** |
| B | 90 | Mod 被动 +1（伤害/格挡/回复） |
| A | 150 | 每场战斗开始获得 5 Combo |
| S | 220 | Evoke 效果 +50%（向上取整） |
| SS | 300 | Full Combo 阈值从 30 降到 25 |

- Rank 只升不降；跑完重置。
- 这些奖励是**本局内**的成长，不是账号永久成长。
- C 的 4 槽大约在第一幕中后期解锁；B/A/S 在后续幕。
- SS 是极限表现，不作为必达目标。

### 4.3 设计意图

- 给单局内一个“越打越强”的成长曲线，符合塔2 的 run-scoped 设计。
- 表现好 → pp 高 → 槽位/被动/Combo 更强 → 更容易打出高 Combo。
- 不跨局，不会出现“刷 pp 把游戏变简单”。
- osu! 的 D/C/B/A/S/SS 等级直接拿来当 Rank，主题统一。

### 4.4 UI

- 战斗结束：显示 `+X pp` 和 Rank 进度。
- 局内 HUD：一个小 Rank 徽章 + pp 进度条。
- MVP：先用状态图标/控制台，后补自定义 UI。
- 不需要商店/存档；pp 是当前 run 的状态。

## 5. 流派

### 5.1 DT 连击流（速度）

**玩法**：大量 0–1 费攻击，DT 被动补伤害，Evoke DT 换能量，Combo 快速到 20–30。

**关键 Mod**：DT、HD（后续）。
**关键卡**：低费攻击、额外 Combo、Combo ≥ 20 的收益、Evoke DT。
**胜利方式**：一回合打很多牌，Combo 30，Finisher 收尾。
**弱点**：手牌质量低；断连后重新叠很慢。

### 5.2 HR 重击流（力量）

**玩法**：HR/SD 被动叠伤害，少量高质量攻击，Combo 阈值放大单卡。

**关键 Mod**：HR、SD。
**关键卡**：高费攻击、每 10 Combo 加伤、If Combo ≥ 10 double、SD 风险牌。
**胜利方式**：HR 被动 + 大攻击 + Combo 30 的 Full Combo。
**弱点**：SD 反伤；断连后爆发窗口丢失。

### 5.3 HT 防守流（控制）

**玩法**：HT/EZ/NF 叠格挡和回复，靠格挡保护 Combo，反击。

**关键 Mod**：HT、EZ、NF。
**关键卡**：格挡、格挡时获得 Combo、Combo ≥ 10 的防御收益、Keep the Beat。
**胜利方式**：不被打断，Combo 稳定上涨，用防守转攻击。
**弱点**：输出慢；怕多段攻击。

### 5.4 Mod 循环流（引擎）

**玩法**：快速 Channel/Evoke，Mod Stack/Remix，靠 Mod 数量和激发次数获胜。

**关键 Mod**：全部；尤其 DT/HT 的激发。
**关键卡**：Channel、Evoke、Mod 数量收益、Mod Stack、Overclock。
**胜利方式**：一回合多次 Evoke，触发大量被动/激发，Combo 跟着上涨。
**弱点**：需要铺垫；槽位满时会被迫 Evoke 最旧 Mod。

### 5.5 pp Rank（单局内成长）

不是战斗流派，是单局内的成长层：

- C：第 4 个 Mod 槽
- B：Mod 被动 +1
- A：战斗开始 5 Combo
- S：Evoke +50%
- SS：Full Combo 阈值 25

跑完重置，不跨局。

## 6. 初始配置

- **生命**：70（偏操作型，Mod 提供防御）
- **初始金币**：99
- **初始遗物**：**Headphones（耳机）**
  - 战斗开始时，Channel 1 个随机 Mod。
  - 升级版（Touch of Orobas）：战斗开始时 Channel 1 个随机 Mod，并获得 3 Combo。
- **初始卡组**：
  - 4× 打击（StrikePippi）：1 费，造成 6 伤害。
  - 4× 防御（DefendPippi）：1 费，获得 5 格挡。
  - 1× Channel（充能）：1 费，Channel 1 个随机 Mod，获得 1 Combo。
  - 1× Opening Hit（起拍）：1 费，造成 5 伤害，获得 2 Combo；若 Combo ≥ 10，抽 1。

> 攻击牌造成伤害时全局 +1 Combo，所以 4 张打击本身就是 Combo 引擎。

### 第一回合示例

- Headphones Channel 一个 HT：Combo 1，槽位 1。
- Opening Hit：5 伤害，Combo +1（攻击）+2（卡牌）= 4。
- 打击：6 伤害，Combo 5。
- 防御：5 格挡。
- 回合结束：HT 被动 +4 格挡。
- 玩家看到：Combo 5、1 个 Mod、Mod 被动触发。

## 7. 卡池分布

- 20 普通
- 35 罕见
- 25 稀有
- 3 多人罕见
- 2 多人稀有
- 2 古代卡

| 稀有度 | 主题 |
|---|---|
| 普通 | 基础攻击/格挡、Combo 获取、指定 Mod Channel |
| 罕见 | Evoke、Mod 数量收益、Combo 阈值、防守 Mod |
| 稀有 | Mod 操控、Combo Spend、大终结技、额外槽位 |
| 多人 | 给队友格挡/能量/Combo；Mod 仍按玩家独立 |
| 古代 | 初始遗物升级、Full Combo、第 4 槽 |

## 8. 遗物 / 药水方向

**遗物**：

- 初始：Headphones
- 初始升级：Noise-Cancelling Headphones
- 普通：Spare Mod（每场第一次 Channel 额外 Channel 1）、Tuner（每场第一次 Evoke +1 能量）
- 罕见：Combo Shield（每场第一次断连防止）、Mod Stack（Mod 被动额外触发一次）
- 稀有：Slot Extender（+1 Mod 槽）、Mod Engine（Evoke 后 Channel 1 个随机 Mod）
- 商店：Mod Menu（战斗开始选择一个 Mod）

**药水**：

- 普通：Energy Drink（+1 能量，+2 Combo）
- 罕见：Mod in a Bottle（Channel 指定 Mod）
- 稀有：Full Combo（+10 Combo，抽 2）

## 9. 设计风险

1. **断连太狠**：未格挡伤害直接归零，可能让玩家很挫败；先按全断测试，太狠改成“减半”。
2. **Mod UI 技术风险**：能否复用故障机器人的球 UI 需要先验证；不行就做自定义槽。
3. **三系统认知负荷**：Combo + Mod 是局内双系统，pp 是单局内等级；卡面文本要短。
4. **随机 Mod**：Headphones/Random Access 可能给到不合适的 Mod；提供指定 Channel 的卡。
5. **无限循环**：Channel/Evoke + Combo 可能循环；关键牌加 Exhaust/每回合一次。
6. **pp 滚雪球**：Rank 奖励是本局内的，C/B/A 的节奏要测试；不要让第 4 槽来得太早或太晚。
7. **多人同步**：Combo/Mod 按玩家独立，不做共享。
8. **SD 反伤**：需要清晰的伤害提示，避免玩家莫名暴毙。

## 10. MVP 实施顺序

1. **ComboPower**：攻击 +1、Channel +1、Evoke +2、未格挡伤害归零、上限 30。
2. **Mod 槽**：3 槽、Channel/Evoke/Passive、槽满 Evoke 最旧。
3. 首发 3 个 Mod：DT / HT / HR。
4. 起始遗物 Headphones + 起始卡组 4 打击 / 4 防御 / Channel / Opening Hit。
5. 本地化、publish、用户从 Steam 启动测试。
6. 加 EZ / NF / SD。
7. pp 结算 + Rank 阈值（先不做 UI）。
8. Rank HUD + 第 4 槽解锁。
9. 各流派卡牌。
10. 美术/平衡/发布。

## 11. 待确认

1. **断连规则**：未格挡伤害直接归零，还是减半？我建议先全断，测试后再调。
2. **Combo 获取**：攻击 +1、Channel +1、Evoke +2，是否满意？
3. **Mod 槽**：3 基础 + Rank C 第 4 槽，是否满意？
4. **首发 Mod**：DT/HT/HR/EZ/NF/SD 六个，是否太多？还是先做 3 个？
5. **pp Rank 奖励**：C 第4槽 / B 被动+1 / A 开局5Combo / S Evoke+50% / SS 阈值25，是否满意？
6. **初始遗物**：Headphones（随机 Mod）还是固定 DT，或 +1 槽？
7. **初始卡组**：4 打击 / 4 防御 / Channel / Opening Hit，是否满意？
8. **Mod UI**：优先复用故障机器人的球 UI，还是直接做自定义？
