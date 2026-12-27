using BaseLib.Abstracts;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Monsters;
using Pippi.PippiCode.Relics;

namespace Pippi.PippiCode.Progression.Events;

public sealed partial class PracticeTail
{
    protected override bool HasRankedIntro => true;
    public override string CustomInitialPortraitPath => Light
        ? MainFile.ResPath + "/images/events/pippi_cut_practice.png" : base.CustomInitialPortraitPath;

    public override LocString InitialDescription => Light && Owner != null
        ? Text(IntroKey, ("Boss", RoomEventBattle.EncounterName(Player, Player.RunState.Act.BossEncounter)),
            ("Heal", PracticeSections.Heal))
        : base.InitialDescription;

    private IReadOnlyList<EventOption> PracticeOptions()
    {
        var sections = PracticeSections.For(Player.RunState.Act.BossEncounter);
        var options = sections.Select(section => Choice(section.Key, () =>
        {
            RoomEventProgress.Get(Player).PracticeSection = section.Code;
            RoomEventProgress.Store(Player);
            EnterCombatWithoutExitingEvent(ModelDb.Encounter<SectionEncounter>(), [], true);
            return Task.CompletedTask;
        }, section.Description, [new HoverTip(Text("REWARD"), section.Tip)])).ToList();
        options.Add(Choice("SKIP", () => { Finish("SKIP"); return Task.CompletedTask; }));
        return options;
    }

    public override async Task Resume(AbstractRoom exitedRoom)
    {
        if (exitedRoom is not CombatRoom { Encounter: SectionEncounter }) return;
        var save = RoomEventProgress.Get(Player);
        if (save.BattleEventResult == "PRACTICE_DONE" && save.PracticeSection != 0 &&
            !Player.Creature.IsDead)
        {
            var score = (PracticeClip)ModelDb.Relic<PracticeClip>().ToMutable();
            score.Section = save.PracticeSection;
            save.PracticeSection = 0;
            save.BattleEventResult = null;
            RoomEventProgress.Store(Player);
            await CreatureCmd.Heal(Player.Creature, PracticeSections.Heal);
            await RelicCmd.Obtain(score, Player);
        }
        Finish("PLAYED");
    }
}

// A normal event combat with its own encounter id. Never enter a boss map node,
// consume the scheduled encounter or set the run's victory flag during practice.
public sealed class SectionEncounter() : CustomEncounterModel(RoomType.Monster)
{
    public override bool IsValidForAct(ActModel act) => false;
    public override bool ShouldGiveRewards => false;
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<Taikonator>(), ModelDb.Monster<TestSubject>(), ModelDb.Monster<Aeonglass>(),
         ModelDb.Monster<Queen>(), ModelDb.Monster<TorchHeadAmalgam>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        var run = EventEncounterSource.Run(this);
        var original = run.Act.BossEncounter.ToMutable();
        original.GenerateMonstersWithSlots(run);
        return original.MonstersWithSlots.Select(m => (m.Item1, (string?)null)).ToArray();
    }
}

internal sealed record PracticeSection(int Code, string Key, Type Monster, string Move)
{
    // The event shows base intent damage, before combat modifiers or a player's Block.
    internal LocString Description
    {
        get
        {
            var rules = RhythmMonster.Rules;
            int Asc(int normal, int deadly) => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, deadly, normal);
            (int damage, int hits) = Key switch
            {
                "PAIR" => (rules.Hit(17, 26), 2),
                "ROLL" => (rules.Hit(6, 9), rules.White ? 6 : 5),
                "CRUSH" => (rules.Hit(32, 48), 2),
                "BITE" => (Asc(20, 22), 1),
                "BASH" => (Asc(14, 16), 1),
                "CLAW" => (Asc(10, 11), AscensionHelper.IsDread() ? 4 : 3),
                "EBB" => (Asc(22, 26), 1),
                "EYES" => (Asc(11, 12), 2),
                "HEAD" => (Asc(3, 4), 5),
                "AXE" => (Asc(15, 18), 1),
                _ => throw new InvalidOperationException(Key)
            };
            var text = RoomEventProgress.Text("PRACTICE_TAIL", "CLIP." + (Key == "ROLL" && rules.White ? "WHITE" : Key));
            text.Add("Damage", damage);
            text.Add("Hits", hits);
            return text;
        }
    }

    internal LocString Tip => RoomEventProgress.Text("PRACTICE_TAIL", "PROTECT." + Key);
    internal bool Matches(MonsterModel? monster) =>
        monster != null && monster.GetType() == Monster && monster.NextMove.Id == Move;
}

internal static class PracticeSections
{
    internal const int Heal = 5;
    // Stable ids are serialized on the temporary relic. Only moves which really
    // deal attack damage are offered. Conditional moves use their native callbacks.
    private static readonly PracticeSection[] All =
    [
        new(1, "PAIR", typeof(Taikonator), "PAIR_MOVE"),
        new(2, "ROLL", typeof(Taikonator), "ROLL_MOVE"),
        new(3, "CRUSH", typeof(Taikonator), "CRUSH_MOVE"),
        new(4, "BITE", typeof(TestSubject), "BITE_MOVE"),
        new(5, "BASH", typeof(TestSubject), "SKULL_BASH_MOVE"),
        new(6, "CLAW", typeof(TestSubject), "MULTI_CLAW_MOVE"),
        new(7, "EBB", typeof(Aeonglass), "EBB_MOVE"),
        new(8, "EYES", typeof(Aeonglass), "EYE_LASERS_MOVE"),
        new(9, "HEAD", typeof(Queen), "OFF_WITH_YOUR_HEAD_MOVE"),
        new(10, "AXE", typeof(Queen), "EXECUTION_MOVE")
    ];
    internal static PracticeSection? Find(int code) => All.FirstOrDefault(s => s.Code == code);
    internal static PracticeSection[] For(EncounterModel? encounter) =>
        encounter == null ? [] : All.Where(section => encounter.AllPossibleMonsters
            .Any(monster => monster.GetType() == section.Monster)).ToArray();

    private static PracticeSection? Current(ICombatState state) =>
        state.Encounter is SectionEncounter && state.Players.FirstOrDefault() is { } player
            ? Find(RoomEventProgress.Get(player).PracticeSection) : null;

    internal static async Task Prepare(CombatState combat)
    {
        var selected = Current(combat);
        if (selected?.Key == "CRUSH" && combat.Enemies.Select(c => c.Monster).OfType<Taikonator>().FirstOrDefault() is { } boss)
            await boss.PreparePracticeBalloon();
    }

    // A rehearsal uses the normal room track, which has no boss phase parameters.
    [HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.UpdateMusicParameter))]
    private static class PracticeMusic
    {
        private static bool Prefix(string label) =>
            label is not ("queen_progress" or "aeonglass_progress" or "test_subject_progress") ||
            RunManager.Instance.DebugOnlyGetState()?.CurrentRoom is not CombatRoom { Encounter: SectionEncounter };
    }

    // The native transition counts each defeated form before awaiting the animation.
    // Keep its death and respawn behavior without crediting a practice kill.
    [HarmonyPatch(typeof(TestSubject), nameof(TestSubject.TriggerDeadState))]
    private static class PracticeForms
    {
        private static void Prefix(TestSubject __instance, out (ExtraRunFields Fields, int Kills)? __state)
        {
            __state = null;
            if (__instance.CombatState.Encounter is not SectionEncounter) return;
            var fields = __instance.CombatState.RunState.ExtraFields;
            __state = (fields, fields.TestSubjectKills);
        }

        private static void Postfix((ExtraRunFields Fields, int Kills)? __state)
        {
            if (__state is { } original) original.Fields.TestSubjectKills = original.Kills;
        }
    }

    // Roll the real first intent, then replace it before intents are displayed.
    // Don't undo a stun or reset the number of hits on later intent refreshes.
    [HarmonyPatch(typeof(MonsterModel), nameof(MonsterModel.RollMove))]
    private static class SetPracticeMove
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(MonsterModel __instance)
        {
            if (Current(__instance.CombatState) is not { } selected) return;
            if (__instance.GetType() != selected.Monster)
            {
                __instance.Creature.StunInternal(_ => Task.CompletedTask, __instance.NextMove.Id);
                return;
            }
            if (__instance.MoveStateMachine?.States.TryGetValue(selected.Move, out var state) == true &&
                state is MoveState move)
                __instance.SetMoveImmediate(move, true);
        }
    }

    internal static async Task End(CombatState combat)
    {
        if (!combat.Players.Any(p => p.Creature.IsAlive)) return;
        foreach (var enemy in combat.Enemies.Where(e => e.IsAlive).ToArray())
            await CreatureCmd.Escape(enemy);
    }
}

public sealed class PracticeClip : PippiRelic
{
    [SavedProperty] public int Section { get; set; }
    public override RelicRarity Rarity => RelicRarity.Event;
    private bool _inProgress;
    private bool _used;
    public override bool IsUsedUp => _used;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        PracticeSections.Find(Section) is { } selected
            ? [new HoverTip(RoomEventProgress.Text("PRACTICE_TAIL", "BUTTON." + selected.Key), selected.Tip)]
            : [];

    private bool Covers(Creature? attacker) =>
        !_used && !IsMelted && Owner.RunState.CurrentRoom?.RoomType == RoomType.Boss &&
        Owner.RunState.CurrentActIndex == 2 && PracticeSections.Find(Section)?.Matches(attacker?.Monster) == true;

    public override Task BeforeAttack(AttackCommand command)
    {
        if (!_inProgress && Covers(command.Attacker))
        {
            _inProgress = true;
            Flash();
        }
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageCap(Creature? target, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner.Creature && props.HasFlag(ValueProp.Move) && Covers(dealer) ? 0 : decimal.MaxValue;

    // Yellow drumroll resolves across both sides of the same round.
    public override async Task AfterSideTurnEndLate(MegaCrit.Sts2.Core.GameActions.Multiplayer.PlayerChoiceContext context,
        CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || !_inProgress || _used) return;
        _used = true;
        if (Owner.Relics.Contains(this)) await RelicCmd.Remove(this);
    }
}
