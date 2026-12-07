using System;
using ExileCore.Shared.Enums;
using ExileCore.Shared.Nodes;
using MinimapIcons.IconsBuilder;

namespace MinimapIcons;

internal static class MonsterLabelPolicy
{
    // Match known hazard metadata, not display names or the entire Delirium
    // league: regular Delirium uniques must still obey the unique-name toggle.
    internal static bool IsHazard(string path) => path != null &&
        (path.StartsWith("Metadata/Monsters/VolatileCore/", StringComparison.Ordinal) ||
         path.StartsWith("Metadata/Monsters/LeagueAffliction/Volatile/", StringComparison.Ordinal) ||
         path.StartsWith("Metadata/Monsters/LeagueDelirium/Volatile/", StringComparison.Ordinal) ||
         path.StartsWith("Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonBloodBag", StringComparison.Ordinal) ||
         path.StartsWith("Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonEggFodder", StringComparison.Ordinal) ||
         path.StartsWith("Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonGlobSpawn", StringComparison.Ordinal) ||
         path is "Metadata/Monsters/LeagueKalguur/Boss/KalguurAdmiralWave" or
             "Metadata/Monsters/LeagueSanctum/Boss/Objects/LithomancerVolatile" or
             "Metadata/Monsters/LeagueBetrayal/BetrayalUpgrades/UnholyRelic");

    internal static ToggleNode NameToggle(IconsBuilderSettings settings, MonsterRarity rarity, string path)
    {
        var names = settings.MonsterRarityNames;
        if (IsHazard(path)) return names.ShowHazardNames;
        return rarity switch
        {
            MonsterRarity.White => names.ShowNormalNames,
            MonsterRarity.Magic => names.ShowMagicNames,
            MonsterRarity.Rare => names.ShowRareNames,
            _ => names.ShowUniqueNames
        };
    }
}
