using System;
using System.Linq;

namespace MinimapIcons;

// Presentation paths bind to existing nodes; this layout adds no saved settings.
internal sealed record MenuField(string Path, string Label, string Help = "", string When = "");
internal sealed record MenuSection(string Tab, string Title, MenuField[] Fields, string Help = "", bool Open = true);

internal static class SettingsMenuLayout
{
    internal static readonly string[] Tabs = ["Map", "Monsters", "Legion", "World", "Rules", "Advanced"];
    private const string Builder = "IconsBuilderSettings.";
    private const string Legion = Builder + "LegionSettings.";

    private static MenuField B(string path, string label, string help = "", string when = "") => new(Builder + path, label, help, when);
    private static MenuField L(string path, string label, string help = "", string when = "") => new(Legion + path, label, help, when);
    private static MenuSection Rarity(string name, string size, string names) => new("Monsters", name + " monsters",
    [
        B(name + "MonsterIcon", "Icon", "Click the preview to choose an icon. White sprites allow any tint color."),
        B(size, "Size (px)"), B(name + "MonsterIcon.Color", "Color and opacity"),
        B("MonsterRarityNames." + names, "Show names")
    ]);

    internal static readonly MenuSection[] Sections =
    [
        new("Map", "Map visibility", [
            new("DrawOnlyOnLargeMap", "Only draw on the large map"),
            new("IgnoreFullscreenPanels", "Draw over fullscreen panels"),
            new("IgnoreLargePanels", "Draw over large panels"),
            new("ZForText", "Label vertical offset (px)")
        ]),
        new("Map", "Cached and game icons", [
            new("DrawCachedEntities", "Draw cached entities", "Retain icons for entities outside memory range."),
            new("CacheBreachEntities", "Cache Breach entities", "Turn off to reduce clutter in Breaches."),
            new("DrawReplacementsForGameIconsWhenOutOfRange", "Draw game-icon replacements"),
            B("UseReplacementsForGameIconsWhenOutOfRange", "Build game-icon replacements"),
            B("UseReplacementsForItemIconsWhenOutOfRange", "Build item-icon replacements")
        ]),
        new("Monsters", "Visibility", [
            new("DrawMonsters", "Draw monster icons"), B("ShowNormalMonsters", "Show normal monsters"),
            B("ShowMagicMonsters", "Show magic monsters"), B("HideMinions", "Hide friendly minions"),
            B("HideBurriedMonsters", "Hide buried monsters"), B("HideBuriedBreachMonsters", "Hide buried Breach monsters"),
            new("HighlightHiddenMonsters", "Mark hidden monsters")
        ]),
        Rarity("Normal", "SizeEntityWhiteIcon", "ShowNormalNames"),
        Rarity("Magic", "SizeEntityMagicIcon", "ShowMagicNames"),
        Rarity("Rare", "SizeEntityRareIcon", "ShowRareNames"),
        Rarity("Unique", "SizeEntityUniqueIcon", "ShowUniqueNames"),
        new("Monsters", "Hazards and highlights", [
            B("MonsterRarityNames.ShowHazardNames", "Show hazard names", "Known volatile-core and Delirium hazard names are independent of unique monster names."),
            B("DeliriumText", "Show Delirium 'Avoid' warning", "Independent of hazard names; applies to BloodBag hazards."),
            B("DeliriumMonsterIconSize", "Delirium hazard size (px)"),
            B("HighlightEldritchMonsters", "Highlight Eldritch monsters"),
            B("EldritchMonstersColor", "Eldritch outline color", when: Builder + "HighlightEldritchMonsters")
        ]),
        new("Legion", "Encounter phases", [
            L("HideInactiveLegionIcons", "Hide inactive monster icons", "Hide before activation while monsters cannot be damaged. Chests are unaffected."),
            L("HideBrokenOutMonsters", "Hide broken-out monster icons", "Hide at zero temporary HP during the timer. Icons return when combat starts."),
            L("ProcessSeparately", "Use Legion monster rules", "When off, monsters use ordinary rarity rules. Chest appearance and phase filtering remain available.")
        ], "Monster icons can follow the encounter phases: inactive, timed breakout, and combat."),
        new("Legion", "Chest appearance", [
            L("ShowChestIcons", "Show chest icons", "Hide both plugin icons and labels for frozen and released Legion chests."),
            L("ChestIcon", "Icon", "Click the preview to replace the default green square.", Legion + "ShowChestIcons"),
            L("ChestIcon.Size", "Size (px)", when: Legion + "ShowChestIcons"),
            L("ChestIcon.Color", "Color and opacity", when: Legion + "ShowChestIcons")
        ], "Applies to frozen monster chests and released reward chests. Changes update cached icons too."),
        new("Legion", "Names and rewards", [
            L("ShowUniqueMonsterNames", "Show unique monster names"),
            L("ShowChestNames", "Show chest names", "Reward chest labels also require Show reward text."),
            L("ShowMonsterRewards", "Show reward text", "Applies to Legion monsters and reward chests.")
        ]),
        new("World", "Players and NPCs", [
            B("HidePlayers", "Hide other players"), B("ShowPlayerNames", "Show player names"),
            B("PlayerIconSize", "Player size (px)"), B("SizeNpcIcon", "NPC size (px)")
        ]),
        new("World", "Chests and league objects", [
            B("SizeChestIcon", "Default chest size (px)"), B("ShowSmallChest", "Show small chests"),
            B("SizeSmallChestIcon", "Small chest size (px)"), B("SizeBreachChestIcon", "Breach chest size (px)"),
            B("SizeDeepwaterChestIcon", "Deepwater chest size (px)"), B("SizeHeistChestIcon", "Heist chest size (px)"),
            B("ExpeditionChestIconSize", "Expedition chest size (px)"), B("SanctumChestIconSize", "Sanctum chest size (px)"),
            B("SanctumGoldIconSize", "Sanctum gold size (px)")
        ], "Legion chest controls are on the Legion tab."),
        new("World", "Other markers", [
            B("SizeShrineIcon", "Shrine size (px)"), B("SizeMiscIcon", "Miscellaneous size (px)"),
            B("MiscIngameIconSize", "Game marker size (px)")
        ]),
        new("Rules", "Game-icon rules", [
            new("AlwaysShownIngameIcons", "Always shown metadata patterns", "Regular expressions. Matching game icons stay visible."),
            new("IgnoreHiddenStatusMinimapIcons", "Ignore hidden-state patterns", "Regular expressions matched against entity metadata."),
            B("MonstersWithIcons", "Keep monster game icons", "Regular expressions. Matching monsters retain their game icon.")
        ], "Edit metadata regular expressions. Use Rebuild icons after custom rule changes."),
        new("Rules", "Custom icons", [B("CustomIcons", "Custom metadata rules", "Metadata regex, icon, color, size, alive/unopened/hidden conditions, label text and color, and rule priority order.")],
            "Rules are evaluated from top to bottom; the first matching rule wins. Rebuild icons to update existing entities."),
        new("Advanced", "Update frequency", [
            new("IconListRefreshPeriod", "Icon list refresh (ms)"), B("RunEveryXTicks", "Build icons every N ticks"),
            B("ShowSleepingEntities", "Include sleeping entities", "Requires Collect Sleeping Entities in the HUD's debug settings.")
        ]),
        new("Advanced", "Diagnostics", [
            new("ShowPerformanceStats", "Show performance statistics"), B("LogDebugInformation", "Log entity debug information")
        ])
    ];

    internal static object Resolve(object root, string path)
    {
        foreach (var part in path.Split('.'))
        {
            var property = root?.GetType().GetProperty(part);
            root = property?.GetValue(root) ?? throw new ArgumentException("Unknown settings path: " + path);
        }
        return root;
    }

    internal static bool Matches(string search, string text) => search.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .All(word => text.Contains(word, StringComparison.OrdinalIgnoreCase));

    internal static bool Enabled(MapIconsSettings settings, MenuField field) =>
        field.When.Length == 0 || Resolve(settings, field.When) is ExileCore.Shared.Nodes.ToggleNode { Value: true };
}
