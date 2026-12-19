using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards;
using Pippi.PippiCode.Cards;

namespace Pippi.PippiCode.Character;

internal sealed partial class ChartRules
{
    private bool _normalRefreshQueued;
    internal void RefreshNormalPreviews()
    {
        if (Light || _normalRefreshQueued || !CombatManager.Instance.IsInProgress) return;
        _normalRefreshQueued = true;
        Callable.From(() =>
        {
            _normalRefreshQueued = false;
            if (!CombatManager.Instance.IsInProgress || player.PlayerCombatState is null || !Self.IsAlive) return;
            foreach (var card in Hand.OfType<PippiCard>().Where(c => c.Type == CardType.Attack || c is BlueZenith or BoxSelect or BackhandFlick or TearRain or AngeDuBlancPur or NewCombo).ToArray())
                NCard.FindOnTable(card, PileType.Hand)?.UpdateVisuals(PileType.Hand, CardPreviewMode.Normal);
        }).CallDeferred();
    }
}
