using System;
using ExileCore.PoEMemory.MemoryObjects;
using ExileCore.Shared.Enums;

namespace MinimapIcons;

internal static class LegionChestPolicy
{
    internal static bool IsMonsterChest(string path) =>
        path?.StartsWith("Metadata/Monsters/LegionLeague/MonsterChest", StringComparison.Ordinal) == true;

    internal static bool IsChest(Entity entity) => entity != null &&
        (IsMonsterChest(entity.Path) || (entity.Type == EntityType.Chest && entity.League == LeagueType.Legion));

    internal static bool ShouldHide(Entity entity, bool showChestIcons) => !showChestIcons && IsChest(entity);
}
