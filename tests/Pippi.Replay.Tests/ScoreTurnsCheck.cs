using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        internal async Task VerifyScoreTurns(bool light)
        {
            void Yes(string label, bool ok) => Check(label, ok ? 1 : 0, 1);
            int Credits() => Owner.GetPowerAmount<ScoreV2Power>();
            bool NextFrom<T>() where T : AbstractModel =>
                Hook.ShouldTakeExtraTurn(Combat, player, out var source) && source is T;
            void Generated(CardModel card) =>
                AccessTools.Method(typeof(PippiModCard), "ApplyModFormKeywords").Invoke(card, null);
            await WaitFor(() => State.Phase == PlayerTurnPhase.Play, "first play phase");
            await CreatureCmd.GainMaxHp(Owner, 300);
            await CreatureCmd.Heal(Owner, 300);
            await EmptyHand();

            var score = await Add<ScoreV2Mod>();
            Yes("Rare Mod skill", score is PippiModCard && score.Type == CardType.Skill && score.Rarity == CardRarity.Rare);
            Check("Printed cost", score.EnergyCost.Canonical, 3);
            Yes("Base Ethereal and Delete", score.Keywords.Contains(CardKeyword.Ethereal) && score.Keywords.Contains(PippiCard.Delete));
            var text = score.GetDescriptionForPile(PileType.Hand, null);
            ReportLine("BASE " + text);
            Yes("Localized extra turn", text.Contains("额外回合") || text.Contains("extra turn"));
            var plus = await Add<ScoreV2Mod>(upgrade: true);
            ReportLine("UPGRADED " + plus.GetDescriptionForPile(PileType.Hand, null));
            Check("Upgraded cost", plus.EnergyCost.GetWithModifiers(CostModifiers.All), 3);
            Yes("Only printed Ethereal removed", !plus.Keywords.Contains(CardKeyword.Ethereal) && plus.Keywords.Contains(PippiCard.Delete));
            var saved = CardModel.FromSerializable(plus.ToSerializable());
            Yes("Upgraded save round trip", saved is ScoreV2Mod && saved.IsUpgraded &&
                !saved.Keywords.Contains(CardKeyword.Ethereal) && saved.Keywords.Contains(PippiCard.Delete));
            var generated = await Add<ScoreV2Mod>();
            Generated(generated);
            CardCmd.Upgrade(generated);
            var generatedPlus = await Add<ScoreV2Mod>(upgrade: true);
            Generated(generatedPlus);
            foreach (var card in new[] { generated, generatedPlus })
                Yes("Mod Form still grants Ethereal without duplicate Exhaust", card.Keywords.Contains(CardKeyword.Ethereal) &&
                    card.Keywords.Contains(PippiCard.Delete) && !card.Keywords.Contains(CardKeyword.Exhaust));
            // Retain the upgraded copy to distinguish the normal discard from Ethereal.
            plus.AddKeyword(CardKeyword.Retain);
            await AdvanceBalance();
            Yes("Unused base and generated copies exhaust", new[] { score, generated, generatedPlus }.All(c => c.Pile?.Type == PileType.Exhaust));
            Yes("Upgraded copy stays when retained", plus.Pile?.Type == PileType.Hand);
            Check("Ethereal expiration grants no turn", Credits(), 0);

            await EmptyHand();
            var only = await Add<ScoreV2Mod>(upgrade: true);
            await PlayerCmd.SetEnergy(3, player);
            int first = State.TurnNumber;
            await ManualBalance(only);
            Yes("Score V2 leaves combat", only.Pile == null);
            Check("Empty hand is valid", Credits(), 1);
            Check("No energy refill", State.Energy, 0);
            Check("No old draw effect", State.Hand.Cards.Count, 0);
            Yes("No forced end turn", State.TurnNumber == first && State.Phase == PlayerTurnPhase.Play);
            Yes("Pending source survives repeated queries", NextFrom<ScoreV2Power>() && NextFrom<ScoreV2Power>() && Credits() == 1);
            int round = Combat.RoundNumber;
            await AdvanceBalance();
            Check("Extra turn precedes the enemy", Combat.RoundNumber, round);
            Yes("Turn refreshes hand and energy", State.Hand.Cards.Count > 0 && State.Energy > 0);
            Yes("Spent status removed", !Owner.HasPower<ScoreV2Power>());

            await EmptyHand();
            for (int i = 0; i < 12; i++) await Add<DefendPippi>(PileType.Draw);
            await PowerCmd.Apply<DarkEmbracePower>(_context, Owner, 1, Owner, null);
            var curse = await Add<AscendersBane>();
            var status = await Add<Dazed>();
            var retained = await Add<DefendPippi>();
            retained.AddKeyword(CardKeyword.Retain);
            var regular = await Add<ScoreV2Mod>();
            await PlayerCmd.SetEnergy(5, player);
            if(light) choices.Count=3;
            await ManualBalance(regular);
            choices.Count=null;
            Yes("Entire original hand exhausted", new[] { curse, status, retained }.All(c => c.Pile?.Type == PileType.Exhaust));
            Yes("Score V2 itself is deleted", regular.Pile == null);
            Check("Dark Embrace draws for the three exhausted cards only", State.Hand.Cards.Count, 3);
            Check("Unspent energy remains", State.Energy, 2);
            await PowerCmd.Remove<DarkEmbracePower>(Owner);
            await ManualBalance(await Add<DefendPippi>());
            Yes("Can still play a card after Score V2", Credits() == 1);
            await AdvanceBalance();
            Check("One more turn, same round", Combat.RoundNumber, round);
            await EmptyHand();
            var replay = await Play<ScoreV2Mod>(extra: 2);
            Check("All three resolutions ran", Plays(replay), 3);
            Check("Replay stacks", Credits(), 3);
            ReportLine("STATUS " + Tips(Owner.GetPower<ScoreV2Power>()!.HoverTips));
            for (int remaining = 2; remaining >= 0; --remaining)
            {
                await AdvanceBalance();
                Check("One credit spent", Credits(), remaining);
                Check("Consecutive bonus turns", Combat.RoundNumber, round);
            }
            await AdvanceBalance();
            Check("Enemy acts after the last credit", Combat.RoundNumber, round + 1);

            await EmptyHand();
            await Play<ScoreV2Mod>();
            if(light && Bpm<240)await PowerCmd.ModifyAmount(_context,Owner.GetPower<BpmPower>()!,240-Bpm,Owner,null);
            await Play<NightcoreMod>();
            Check("Neither Nightcore doubles bonus turns", Credits(), 1);
            await Play<Vibro>();
            Check("Only normal Vibro doubles bonus turns", Credits(), light ? 1 : 2);
            await CreatureCmd.Kill(Combat.Enemies.Where(e => e.IsAlive).ToArray(), force: true);
            await CombatManager.Instance.CheckWinCondition();
            await WaitFor(() => !CombatManager.Instance.IsInProgress, "close first fight");
            SetChallenges((RunState)player.RunState, 2);
            await RelicCmd.Obtain<BanchoDt>(player);
            await RunManager.Instance.EnterRoomDebug(RoomType.Boss, MapPointType.Boss, ModelDb.Encounter<PpyEncounter>().ToMutable(), false);
            await WaitFor(() => player.Creature.CombatState?.Encounter is PpyEncounter && State.Phase == PlayerTurnPhase.Play, "DT fight");
            Check("No credits carried into a new fight", Credits(), 0);
            var boss = (Ppy)Enemy.Monster!;
            var forced = AccessTools.Field(typeof(Ppy), "_forcedTurn");
            await AdvanceBalance();
            if (light)
            {
                Yes("No legacy DT turn", !NextFrom<BanchoDt>());
                await EmptyHand();
                var firstDefense = await Play<DefendPippi>();
                Check("DT first on normal turn", Plays(firstDefense), 2);
                await Play<ScoreV2Mod>();
                Yes("Score V2 still grants its turn", NextFrom<ScoreV2Power>());
                int previousRound = Combat.RoundNumber;
                await AdvanceBalance();
                Check("Extra turn before boss", Combat.RoundNumber, previousRound);
                var extraDefense = await Play<DefendPippi>();
                Check("DT first on extra turn", Plays(extraDefense), 2);
                return;
            }
            Yes("DT turn available", NextFrom<BanchoDt>());
            await EmptyHand();
            await Play<ScoreV2Mod>();
            int bossRound = Combat.RoundNumber;
            Yes("DT has priority", NextFrom<BanchoDt>());
            await AdvanceBalance();
            Check("DT does not spend Score V2", Credits(), 1);
            Check("DT acts before the boss", Combat.RoundNumber, bossRound);
            Yes("Score V2 follows DT", NextFrom<ScoreV2Power>());
            forced.SetValue(boss, true);
            try
            {
                Yes("Forced ppy action blocks extra turns", !Hook.ShouldTakeExtraTurn(Combat, player, out var source) && source == null);
                Check("Forced action keeps the credit", Credits(), 1);
            }
            finally { forced.SetValue(boss, false); }
            await AdvanceBalance();
            Check("Score V2 follows without an enemy turn", Combat.RoundNumber, bossRound);
            Check("Only the Score V2 turn spends its credit", Credits(), 0);
        }
    }
}
