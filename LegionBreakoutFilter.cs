using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ExileCore.PoEMemory.Components;
using ExileCore.PoEMemory.MemoryObjects;
using ExileCore.Shared.Enums;

namespace MinimapIcons;

internal sealed class LegionBreakoutFilter
{
    private readonly ConditionalWeakTable<Entity, BreakoutState> _states = new();

    internal void Clear() => _states.Clear();

    internal bool ShouldHide(Entity entity, bool hideBrokenOut, bool hideInactive = false)
    {
        if ((!hideBrokenOut && !hideInactive) || entity == null || entity.Type != EntityType.Monster || entity.League != LeagueType.Legion ||
            entity.Path?.StartsWith("Metadata/Monsters/LegionLeague/MonsterChest", StringComparison.Ordinal) == true)
            return false;

        var state = _states.GetValue(entity, static _ => new BreakoutState());
        // Invalid cached entities retain their last known state; do not infer a
        // breakout from disappearing components or unavailable memory.
        if (entity.IsValid) state.Observe(entity.Stats, entity.GetComponent<Life>()?.CurHP);
        return (hideBrokenOut && state.Phase == LegionPhase.BrokenOut) ||
               (hideInactive && state.Phase == LegionPhase.Inactive);
    }

    internal enum LegionPhase { Unknown, Inactive, TimedUnbroken, BrokenOut, Combat }

    internal sealed class BreakoutState
    {
        internal LegionPhase Phase { get; private set; }

        internal void Observe(Dictionary<GameStat, int> stats, int? hp)
        {
            if (stats == null) return;
            if (stats.Count == 0)
            {
                // Both zero-valued flags can disappear on release. Restored HP
                // distinguishes this from the previously observed zero-HP state.
                if (Phase == LegionPhase.BrokenOut && hp > 0) Phase = LegionPhase.Combat;
                return;
            }
            var hasFrozen = stats.TryGetValue(GameStat.FrozenInTime, out var frozen);
            stats.TryGetValue(GameStat.CannotBeDamaged, out var cannotBeDamaged);

            if (hasFrozen && frozen == 1)
            {
                if (hp <= 0) Phase = LegionPhase.BrokenOut;
                else if (cannotBeDamaged != 0) Phase = LegionPhase.Inactive;
                else if (hp > 0) Phase = LegionPhase.TimedUnbroken;
            }
            else if (cannotBeDamaged != 0)
            {
                // Do not reclassify a combat monster's temporary immunity as
                // an encounter that has not yet started.
                if (Phase != LegionPhase.Combat && Phase != LegionPhase.BrokenOut)
                    Phase = LegionPhase.Inactive;
            }
            else if (hasFrozen || hp > 0)
            {
                // FrozenInTime can disappear when it becomes zero. Positive
                // real HP and damageability establish combat in sparse stats.
                Phase = LegionPhase.Combat;
            }
        }
    }
}
