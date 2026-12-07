using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using ExileCore.PoEMemory;
using ExileCore.PoEMemory.Components;
using ExileCore.PoEMemory.MemoryObjects;
using ExileCore.Shared.Cache;
using ExileCore.Shared.Enums;
using ExileCore.Shared.Helpers;
using ExileCore.Shared.Nodes;
using MinimapIcons;
using MinimapIcons.IconsBuilder;
using MinimapIcons.IconsBuilder.Icons;
using Newtonsoft.Json;

if (args.Length > 0 && args[0] == "--ui-smoke")
{
    SettingsUiSmoke.Run(args[1]);
    return;
}

var checks = 0;
void Check(bool passed, string message)
{
    checks++;
    if (!passed) throw new Exception(message);
}

var matcher = new RegexListMatcher();
var patterns = new List<string> { "^Metadata/Monsters/", "(?i)delvewall$" };
matcher.Update(patterns, static value => value);
foreach (var path in new[] { "Metadata/Monsters/Test", "Metadata/NPC/Test", "Metadata/Objects/DelveWall", "metadata/Objects/DELVEWALL", "Metadata/Monsters", "" })
{
    var expected = patterns.Any(pattern => IconsBuilder.GetRegex(pattern).IsMatch(path));
    Check(matcher.Matches(path) == expected, "Regex matching semantics changed: " + path);
    Check(matcher.Matches(path) == expected, "Cached regex result changed: " + path);
}
patterns[0] = "^Metadata/NPC/";
matcher.Update(patterns, static value => value);
Check(!matcher.Matches("Metadata/Monsters/Test") && matcher.Matches("Metadata/NPC/Test"), "Changing a pattern retained stale results.");
patterns.Clear(); matcher.Update(patterns, static value => value);
Check(!matcher.Matches("Metadata/Monsters/Test"), "Removing patterns retained old matches.");
patterns.Add(""); matcher.Update(patterns, static value => value);
Check(matcher.Matches("Anything"), "Empty regex no longer matches every path.");
matcher.ClearMatches();
Check(matcher.Matches("Anything"), "Zone match-cache reset lost the patterns.");
Check(!matcher.Matches(null), "Null metadata should be ignored.");
patterns.Clear(); patterns.Add("["); patterns.Add("^Valid$");
matcher.Update(patterns, static value => value);
Check(matcher.Error != null && matcher.Matches("Valid") && !matcher.Matches("Other"), "Invalid pattern blocked the remaining valid patterns.");
var patternError = matcher.Error;
matcher.Update(patterns, static value => value);
Check(ReferenceEquals(matcher.Error, patternError), "Unchanged invalid pattern was reparsed every tick.");
patterns.RemoveAt(0); matcher.Update(patterns, static value => value);
Check(matcher.Error == null && matcher.Matches("Valid"), "Fixing a pattern retained the old error.");

// Tick validates mutable TextNode values once, not on every icon's render call.
var settings = new MapIconsSettings();
settings.RefreshMatchers();
Check(settings.MatchesAlwaysShown("Metadata/Terrain/Leagues/Delve/Objects/DelveWall"), "Default always-shown wall rule changed.");
settings.AlwaysShownIngameIcons.Content[0].Value = "^Metadata/Test$";
settings.RefreshMatchers();
Check(settings.MatchesAlwaysShown("Metadata/Test") && !settings.MatchesAlwaysShown("Metadata/Terrain/Leagues/Delve/Objects/DelveWall"),
    "Editing a TextNode did not refresh matcher snapshots.");
settings.IconsBuilderSettings.MonstersWithIcons.Content.Add(new TextNode("^Metadata/Monsters/Test$"));
settings.RefreshMatchers();
Check(settings.IconsBuilderSettings.MatchesMonsterIcon("Metadata/Monsters/Test"), "Monster-with-icon patterns were lost.");
settings.ClearMatches(); settings.RefreshMatchers();
Check(settings.IconsBuilderSettings.MatchesMonsterIcon("Metadata/Monsters/Test"), "Area change lost configured patterns.");

// Immutable snapshots permit worker tick refreshes while Render reads matches.
var sharedMatcher = new RegexListMatcher();
var firstPatterns = new[] { "^Common", "^First" };
var secondPatterns = new[] { "^Common", "^Second" };
sharedMatcher.Update(firstPatterns, static value => value);
var writer = Task.Run(() =>
{
    for (var i = 0; i < 1000; i++) sharedMatcher.Update(i % 2 == 0 ? firstPatterns : secondPatterns, static value => value);
});
var clearer = Task.Run(() => { for (var i = 0; i < 1000; i++) sharedMatcher.ClearMatches(); });
Parallel.For(0, 10_000, i =>
{
    if (!sharedMatcher.Matches("CommonEntity")) throw new Exception("Concurrent matcher snapshot was inconsistent.");
});
writer.GetAwaiter().GetResult();
clearer.GetAwaiter().GetResult();
Check(sharedMatcher.Matches("CommonEntity"), "Concurrent refresh lost a shared pattern.");

// Priority ordering must remain stable, including ties, duplicates, and negative priorities.
var random = new Random(1729);
var input = new List<(int Id, int Priority)>();
var priorityBuffer = new StablePriorityBuffer<(int Id, int Priority)>();
for (var i = 0; i < 5000; i++)
{
    var item = (Id: i, Priority: random.Next(-3, 10));
    input.Add(item); priorityBuffer.Add(item, item.Priority);
    if (i % 10 == 0) { input.Add(item); priorityBuffer.Add(item, item.Priority); }
}
var expectedOrder = input.OrderBy(item => item.Priority).ToArray();
Check(priorityBuffer.Build().SequenceEqual(expectedOrder), "Priority order or duplicate handling changed.");
priorityBuffer.Clear();
Check(priorityBuffer.Build().Count == 0, "Clearing priority buckets retained prior-area icons.");
foreach (var item in input) priorityBuffer.Add(item, item.Priority);
Check(priorityBuffer.Build().SequenceEqual(expectedOrder), "Reused bucket ordering changed.");

var attempt = new IconBuildAttempt();
Check(attempt.IsDue(0, 1000), "First icon construction was deferred.");
attempt.Retry(1000);
Check(!attempt.IsDue(0, 1249) && attempt.IsDue(0, 1250), "Unfinished icon retry boundary changed.");
attempt.Skip();
Check(!attempt.IsDue(0, 10000), "Permanently skipped types were rebuilt.");
Check(attempt.IsDue(1, 10001), "Reset Icons did not override a cached skip.");
attempt.Retry(10001);
Check(attempt.IsDue(2, 10002), "Reset Icons did not override an unfinished build delay.");
foreach (var type in new[] { EntityType.HideoutDecoration, EntityType.Effect, EntityType.Light, EntityType.ServerObject, EntityType.Daemon, EntityType.Error })
    Check(IconsBuilder.IsSkippedType(type), "Skipped entity category changed.");
foreach (var type in new[] { EntityType.Monster, EntityType.Player, EntityType.Chest, EntityType.WorldItem, EntityType.Npc, EntityType.MiscellaneousObjects })
    Check(!IconsBuilder.IsSkippedType(type), "Drawable entity category was skipped.");

var heightCache = new TerrainHeightCache();
var point = new Vector2(10.5f, -25.25f);
Check(!heightCache.TryGet(point, 1, 123, out _), "Fresh height cache had a value.");
heightCache.Store(point, 1, 123, 99);
Check(heightCache.TryGet(point, 1, 123, out var height) && height == 99, "Stationary icon did not reuse its height.");
Check(!heightCache.TryGet(point + Vector2.UnitX, 1, 123, out _), "Moving icon reused a different position's height.");
Check(!heightCache.TryGet(point, 2, 123, out _), "New area reused an old height.");
Check(!heightCache.TryGet(point, 1, 456, out _), "New terrain data reused an old height.");

for (var i = 0; i < 10000; i++)
{
    var delta = new Vector2(random.Next(-10000, 10000), random.Next(-10000, 10000));
    var deltaZ = (float)random.NextDouble() * 500;
    var scale = (float)random.NextDouble() * 10;
    const float angle = 38.7f * MathF.PI / 180;
    var old = scale * Vector2.Multiply(new Vector2(delta.X - delta.Y, deltaZ - (delta.X + delta.Y)), new Vector2(MathF.Cos(angle), MathF.Sin(angle)));
    Check(MapProjection.Project(delta, deltaZ, scale) == old, "World-to-map position changed.");
}

var json = JsonConvert.SerializeObject(settings, ExileCore.SettingsContainer.jsonSettings);
var restored = JsonConvert.DeserializeObject<MapIconsSettings>(json, ExileCore.SettingsContainer.jsonSettings)!;
restored.RefreshMatchers();
Check(restored.MatchesAlwaysShown("Metadata/Test") && restored.IconsBuilderSettings.MatchesMonsterIcon("Metadata/Monsters/Test"),
    "Existing pattern/settings JSON did not round-trip.");
Check(!restored.ShowPerformanceStats.Value, "Performance diagnostics should default off.");

// The plugin should simply skip tick/render while no game controller is present.
var plugin = new MinimapIcons.MinimapIcons();
typeof(ExileCore.BaseSettingsPlugin<MapIconsSettings>).GetProperty("_Settings")!.SetValue(plugin, restored);
typeof(MinimapIcons.MinimapIcons).GetField("_largeMap", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(plugin, (bool?)true);
plugin.Tick(); plugin.Render();
Check(typeof(MinimapIcons.MinimapIcons).GetField("_largeMap", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(plugin) == null,
    "Unavailable game retained a renderable map state.");

// Reproduce Legion render callbacks after component data disappears, without game memory.
// Populate the HUD's entity caches directly so missing Life/Stats lookups return null.
Entity LegionEntity(string path, MonsterRarity rarity)
{
    var entity = (Entity)RuntimeHelpers.GetUninitializedObject(typeof(Entity));
    SetEntityField(entity, "_cacheComponentsLock", new object());
    SetEntityField(entity, "locker", new object());
    SetEntityField(entity, "_cacheComponents", new Dictionary<Type, Component>
    {
        [typeof(MinimapIcon)] = null,
        [typeof(Life)] = null,
        [typeof(Stats)] = null,
        [typeof(ObjectMagicProperties)] = null
    });
    SetEntityField(entity, "_cacheComponents2", new Dictionary<string, long>());
    SetEntityField(entity, "_path", path);
    SetEntityField(entity, "_rarity", rarity);
    SetEntityField(entity, "<IsValid>k__BackingField", true);
    return entity;
}
void SetEntityField(Entity entity, string name, object value) =>
    typeof(Entity).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(entity, value);

foreach (var (path, rarity) in new[]
{
    ("Metadata/Monsters/LegionLeague/MonsterChestTest", MonsterRarity.White),
    ("Metadata/Monsters/LegionLeague/GeneralTest", MonsterRarity.Unique),
    ("Metadata/Monsters/LegionLeague/SoldierTest", MonsterRarity.White)
})
{
    var entity = LegionEntity(path, rarity);
    var icon = new LegionIcon(entity, restored.IconsBuilderSettings, new());
    Check(!icon.Show(), "Legion entity without Life should be hidden: " + path);
    if (rarity == MonsterRarity.Unique || path.Contains("MonsterChest"))
    {
        SetEntityField(entity, "<IsValid>k__BackingField", false);
        SetEntityField(entity, "_isAlive", true);
        Check(icon.Show(), "Cached Legion chest/general lost its alive fallback.");
        SetEntityField(entity, "_isAlive", false);
        Check(!icon.Show(), "Dead cached Legion chest/general remained visible.");
    }
}

// Reward chests used to ignore Legion text settings, and cached monsters retained
// the text chosen at construction. Exercise both paths through BaseIcon.Text.
var legionTextSettings = new IconsBuilderSettings();
legionTextSettings.LegionSettings.ShowMonsterRewards.Value = false;
legionTextSettings.LegionSettings.ShowChestNames.Value = false;
legionTextSettings.LegionSettings.ShowUniqueMonsterNames.Value = false;
var rewardIndex = Enum.GetValues<MapIconsIndex>().First(index => index.ToString().StartsWith("Legion", StringComparison.Ordinal));
var rewardText = rewardIndex.ToString().Replace("Legion", "");
var rewardEntity = LegionEntity("Metadata/Monsters/LegionLeague/SoldierTest", MonsterRarity.Rare);
SetEntityField(rewardEntity, "_stats", new Dictionary<GameStat, int> { [GameStat.MonsterMinimapIcon] = (int)rewardIndex });
BaseIcon rewardMonster = new LegionIcon(rewardEntity, legionTextSettings, new());
var rewardChestEntity = LegionEntity("Metadata/Chests/LegionRewardTest", MonsterRarity.White);
SetEntityField(rewardChestEntity, "<League>k__BackingField", LeagueType.Legion);
SetEntityField(rewardChestEntity, "_stats", new Dictionary<GameStat, int> { [GameStat.MonsterMinimapIcon] = (int)rewardIndex });
BaseIcon rewardChestIcon = new ChestIcon(rewardChestEntity, legionTextSettings);
Check(rewardChestIcon is ChestIcon { CType: ChestType.Legion }, "Reward chest fixture missed Legion classification.");
Check(rewardMonster.Text == null && rewardChestIcon.Text == null, "Disabled Legion text appeared on new icons.");
foreach (var entity in new[] { rewardEntity, rewardChestEntity })
    SetEntityField(entity, "<IsValid>k__BackingField", false);
foreach (var showRewards in new[] { true, false })
foreach (var showChests in new[] { true, false })
{
    legionTextSettings.LegionSettings.ShowMonsterRewards.Value = showRewards;
    legionTextSettings.LegionSettings.ShowChestNames.Value = showChests;
    Check(rewardMonster.Text == (showRewards ? rewardText : null), "Cached monster ignored live reward-text toggle.");
    Check(rewardChestIcon.Text == (showRewards && showChests ? rewardText : null), "Cached reward chest ignored live text toggles.");
}
var legionNameIcons = new[]
{
    (Path: "Metadata/Monsters/LegionLeague/MonsterChestTest", Rarity: MonsterRarity.White,
        Toggle: legionTextSettings.LegionSettings.ShowChestNames),
    (Path: "Metadata/Monsters/LegionLeague/GeneralTest", Rarity: MonsterRarity.Unique,
        Toggle: legionTextSettings.LegionSettings.ShowUniqueMonsterNames)
};
foreach (var (path, rarity, toggle) in legionNameIcons)
{
    var entity = LegionEntity(path, rarity);
    SetEntityField(entity, "_renderName", "Legion test name");
    toggle.Value = false;
    BaseIcon icon = new LegionIcon(entity, legionTextSettings, new());
    Check(icon.Text == null, "Disabled Legion name appeared on a new icon.");
    toggle.Value = true;
    Check(icon.Text == "Legion test name", "Enabling a Legion name did not update an existing icon.");
    toggle.Value = false;
    Check(icon.Text == null, "Disabling a Legion name retained cached text.");
}
SetEntityField(rewardEntity, "_stats", null);
((LegionIcon)rewardMonster).Update(rewardEntity, legionTextSettings, new());
legionTextSettings.LegionSettings.ShowMonsterRewards.Value = true;
Check(rewardMonster.Text == null, "Updating an icon without reward data retained a stale reward label.");
SetEntityField(rewardChestEntity, "_stats", null);
((ChestIcon)rewardChestIcon).Update(rewardChestEntity, legionTextSettings);
legionTextSettings.LegionSettings.ShowChestNames.Value = true;
Check(rewardChestIcon.Text == null, "Missing chest stats produced a bogus reward label.");

// Exercise the encounter lifecycle through the same filter used by Render.
var breakoutFilter = new LegionBreakoutFilter();
Entity BreakoutEntity(string path = "Metadata/Monsters/LegionLeague/SoldierTest")
{
    var entity = LegionEntity(path, MonsterRarity.Rare);
    SetEntityField(entity, "<Type>k__BackingField", EntityType.Monster);
    SetEntityField(entity, "<League>k__BackingField", LeagueType.Legion);
    return entity;
}
void LegionHealth(Entity entity, int hp)
{
    var life = (Life)RuntimeHelpers.GetUninitializedObject(typeof(Life));
    // Life returns zero for a null component address, even with populated caches.
    typeof(RemoteMemoryObject).GetField("_address", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(life, 12345L);
    typeof(Component).GetField("_ownerAddressCache", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(life,
        new TimeCache<long>(() => entity.Address, 0));
    var healthCache = new TimeCache<GameOffsets.LifeComponentOffsets>(() => new GameOffsets.LifeComponentOffsets
        {
            Health = new GameOffsets.VitalStruct { Current = hp, Max = 10000 }
        }, 0);
    healthCache.ForceUpdate();
    typeof(Life).GetField("_life", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(life, healthCache);
    var components = (Dictionary<Type, Component>)typeof(Entity).GetField("_cacheComponents", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(entity)!;
    components[typeof(Life)] = life;
}
void BreakoutStats(Entity entity, int? frozen, int? immune)
{
    var stats = new Dictionary<GameStat, int>();
    if (frozen.HasValue) stats[GameStat.FrozenInTime] = frozen.Value;
    if (immune.HasValue) stats[GameStat.CannotBeDamaged] = immune.Value;
    SetEntityField(entity, "_stats", stats);
}
var breakoutEntity = BreakoutEntity();
Check(!breakoutFilter.ShouldHide(breakoutEntity, true, true), "Missing stats hid an unknown Legion monster.");
LegionHealth(breakoutEntity, 10000);
BreakoutStats(breakoutEntity, 1, 1);
Check(breakoutFilter.ShouldHide(breakoutEntity, false, true), "Inactive invulnerable monster was not hidden.");
Check(!breakoutFilter.ShouldHide(breakoutEntity, true, false), "Inactive hiding was not independently configurable.");
BreakoutStats(breakoutEntity, 1, 0);
Check(!breakoutFilter.ShouldHide(breakoutEntity, true, true), "Damageable monster with temporary HP was hidden.");
SetEntityField(breakoutEntity, "_stats", new Dictionary<GameStat, int>
{
    [GameStat.FrozenInTime] = 1, [GameStat.CannotBeDamaged] = 0,
    [GameStat.MonsterMinimapIcon] = (int)rewardIndex
});
var phaseIcon = new LegionIcon(breakoutEntity, new IconsBuilderSettings(), new());
Check(phaseIcon.Show(), "Legion icon was not visible during the timer.");
LegionHealth(breakoutEntity, 1);
Check(!breakoutFilter.ShouldHide(breakoutEntity, true, true) && phaseIcon.Show(), "Last point of temporary HP was hidden by a percentage threshold.");
LegionHealth(breakoutEntity, 0);
Check(breakoutFilter.ShouldHide(breakoutEntity, true, true), "Broken-out monster was not hidden during the timer.");
Check(!phaseIcon.Show(), "Zero temporary HP was treated as alive by LegionIcon.");
Check(!breakoutFilter.ShouldHide(breakoutEntity, false, true), "Breakout hiding was not independently configurable.");
SetEntityField(breakoutEntity, "<IsValid>k__BackingField", false);
SetEntityField(breakoutEntity, "_stats", null);
Check(breakoutFilter.ShouldHide(breakoutEntity, true, true), "Cached breakout lost its last known phase.");
SetEntityField(breakoutEntity, "<IsValid>k__BackingField", true);
BreakoutStats(breakoutEntity, 0, 0);
LegionHealth(breakoutEntity, 10000);
Check(!breakoutFilter.ShouldHide(breakoutEntity, true, true) && phaseIcon.Show(), "Monster did not reappear when the timer ended and real HP returned.");
BreakoutStats(breakoutEntity, null, 1);
Check(!breakoutFilter.ShouldHide(breakoutEntity, true, true), "Temporary immunity during combat was mistaken for pre-activation.");
var sparseEntity = BreakoutEntity();
BreakoutStats(sparseEntity, 1, 0);
LegionHealth(sparseEntity, 0);
Check(breakoutFilter.ShouldHide(sparseEntity, true, true), "Sparse fixture missed breakout.");
BreakoutStats(sparseEntity, null, 0);
LegionHealth(sparseEntity, 10000);
Check(!breakoutFilter.ShouldHide(sparseEntity, true, true), "Sparse released stats retained a permanent breakout hide.");
BreakoutStats(sparseEntity, 1, 0);
LegionHealth(sparseEntity, 0);
Check(breakoutFilter.ShouldHide(sparseEntity, true, true), "Second breakout was not detected.");
BreakoutStats(sparseEntity, null, null);
LegionHealth(sparseEntity, 10000);
Check(!breakoutFilter.ShouldHide(sparseEntity, true, true), "Removed zero-valued flags prevented combat visibility from returning.");
SetEntityField(sparseEntity, "<IsValid>k__BackingField", false);
breakoutFilter.Clear();
Check(!breakoutFilter.ShouldHide(sparseEntity, true, true), "Area reset retained phase history.");
foreach (var (type, league, path) in new[]
{
    (EntityType.Monster, LeagueType.Delirium, "Metadata/Monsters/Other"),
    (EntityType.Chest, LeagueType.Legion, "Metadata/Chests/LegionReward"),
    (EntityType.Monster, LeagueType.Legion, "Metadata/Monsters/LegionLeague/MonsterChestTest")
})
{
    var entity = BreakoutEntity(path);
    SetEntityField(entity, "<Type>k__BackingField", type);
    SetEntityField(entity, "<League>k__BackingField", league);
    BreakoutStats(entity, 1, 1);
    LegionHealth(entity, 10000);
    Check(!breakoutFilter.ShouldHide(entity, true, true), "Phase filter hid a chest or non-Legion monster.");
}
Check(!new LegionSettings().HideBrokenOutMonsters.Value && !new LegionSettings().HideInactiveLegionIcons.Value,
    "Phase filters should be opt-in for existing settings.");
var breakoutSettings = new LegionSettings();
breakoutSettings.HideBrokenOutMonsters.Value = true;
breakoutSettings.HideInactiveLegionIcons.Value = true;
var breakoutJson = JsonConvert.SerializeObject(breakoutSettings, ExileCore.SettingsContainer.jsonSettings);
var loadedBreakout = JsonConvert.DeserializeObject<LegionSettings>(breakoutJson, ExileCore.SettingsContainer.jsonSettings)!;
Check(loadedBreakout.HideBrokenOutMonsters.Value && loadedBreakout.HideInactiveLegionIcons.Value,
    "Phase toggles did not round-trip through saved settings.");
// Rare appearance must round-trip and update icons that were already constructed.
var rareSettings = new IconsBuilderSettings();
Check(rareSettings.RareMonsterIcon.Icon == MapIconsIndex.LootFilterLargeWhiteCircle &&
      rareSettings.RareMonsterIcon.Color.Value == SharpDX.Color.Yellow,
    "Default rare marker should remain a yellow circle with a tintable white sprite.");
var oldSettings = JsonConvert.DeserializeObject<IconsBuilderSettings>("{\"SizeEntityRareIcon\":{\"Value\":23}}",
    ExileCore.SettingsContainer.jsonSettings)!;
Check(oldSettings.SizeEntityRareIcon.Value == 23 && oldSettings.RareMonsterIcon.Color.Value == SharpDX.Color.Yellow,
    "Loading old settings lost the rare size or appearance defaults.");

var rareEntity = LegionEntity("Metadata/Monsters/LegionLeague/SoldierTest", MonsterRarity.Rare);
SetEntityField(rareEntity, "_isHostile", new TimeCache<bool>(() => true, 0));
SetEntityField(rareEntity, "_hiddenCheckCache", new TimeCache<bool>(() => false, 0));
var rareIcons = new BaseIcon[]
{
    new MonsterIcon(rareEntity, rareSettings, new()),
    new DeliriumIcon(rareEntity, rareSettings, new()),
    new LegionIcon(rareEntity, rareSettings, new())
};
foreach (var icon in rareIcons)
    Check(icon.MainTexture is MonsterRarityTexture, "Standard rare marker missed appearance settings: " + icon.GetType());

rareSettings.RareMonsterIcon.Icon = MapIconsIndex.LootFilterLargeWhiteHexagon;
rareSettings.RareMonsterIcon.Color.Value = new SharpDX.Color(20, 150, 240, 128);
rareSettings.SizeEntityRareIcon.Value = 27;
foreach (var icon in rareIcons)
{
    icon.MainTexture.Refresh();
    Check(icon.MainTexture.UV == SpriteHelper.GetUV(MapIconsIndex.LootFilterLargeWhiteHexagon) &&
          icon.MainTexture.Size == 27 && icon.MainTexture.Color == System.Drawing.Color.FromArgb(128, 20, 150, 240),
        "Existing rare icon did not pick up live shape, size, color, and opacity: " + icon.GetType());
}
var rareJson = JsonConvert.SerializeObject(rareSettings, ExileCore.SettingsContainer.jsonSettings);
var rareRestored = JsonConvert.DeserializeObject<IconsBuilderSettings>(rareJson, ExileCore.SettingsContainer.jsonSettings)!;
Check(rareRestored.RareMonsterIcon.Icon == rareSettings.RareMonsterIcon.Icon &&
      rareRestored.RareMonsterIcon.Color.Value == rareSettings.RareMonsterIcon.Color.Value &&
      rareRestored.SizeEntityRareIcon.Value == 27 && rareRestored.RareMonsterIcon.IconNode != null,
    "Rare appearance settings did not round-trip or recreate their picker.");
Check(!rareJson.Contains("IconNode"), "Icon picker UI state leaked into saved settings.");

var rareChest = new LegionIcon(LegionEntity("Metadata/Monsters/LegionLeague/MonsterChestTest", MonsterRarity.Rare), rareSettings, new());
Check(rareChest.MainTexture is LegionChestTexture && rareChest.MainTexture.Color.ToArgb() == System.Drawing.Color.LimeGreen.ToArgb(),
    "Rare appearance replaced a specialized Legion chest marker.");
SetEntityField(rareEntity, "_isHostile", new TimeCache<bool>(() => false, 0));
Check(new MonsterIcon(rareEntity, rareSettings, new()).MainTexture is not MonsterRarityTexture &&
      new DeliriumIcon(rareEntity, rareSettings, new()).MainTexture is not MonsterRarityTexture,
    "Rare appearance replaced friendly minion markers.");

// All rarities use the same live appearance controls across ordinary, Delirium,
// and Legion monsters, even when Legion has no ObjectMagicProperties component.
var raritySettings = new IconsBuilderSettings();
Check(raritySettings.NormalMonsterIcon.Icon == MapIconsIndex.LootFilterLargeWhiteCircle &&
      raritySettings.NormalMonsterIcon.Color.Value == SharpDX.Color.Red &&
      raritySettings.MagicMonsterIcon.Icon == MapIconsIndex.LootFilterLargeWhiteCircle &&
      raritySettings.MagicMonsterIcon.Color.Value == SharpDX.Color.Blue,
    "Normal/magic defaults should remain red/blue circles with tintable white sprites.");
Check(raritySettings.UniqueMonsterIcon.Icon == MapIconsIndex.LootFilterLargeWhiteHexagon &&
      raritySettings.UniqueMonsterIcon.Color.Value == SharpDX.Color.DarkOrange,
    "Default unique appearance should remain an orange hexagon.");
var oldRaritySettings = JsonConvert.DeserializeObject<IconsBuilderSettings>(
    "{\"SizeEntityWhiteIcon\":{\"Value\":14},\"SizeEntityMagicIcon\":{\"Value\":18},\"SizeEntityUniqueIcon\":{\"Value\":29},\"RareMonsterIcon\":{\"Icon\":\"LootFilterLargeWhiteHexagon\"}}",
    ExileCore.SettingsContainer.jsonSettings)!;
Check(oldRaritySettings.SizeEntityWhiteIcon.Value == 14 && oldRaritySettings.SizeEntityMagicIcon.Value == 18 &&
      oldRaritySettings.NormalMonsterIcon.Color.Value == SharpDX.Color.Red &&
      oldRaritySettings.MagicMonsterIcon.Color.Value == SharpDX.Color.Blue &&
      oldRaritySettings.RareMonsterIcon.Icon == MapIconsIndex.LootFilterLargeWhiteHexagon,
    "Existing normal/magic sizes or rare appearance were lost when loading legacy settings.");
Check(oldRaritySettings.SizeEntityUniqueIcon.Value == 29 &&
      oldRaritySettings.UniqueMonsterIcon.Icon == MapIconsIndex.LootFilterLargeWhiteHexagon &&
      oldRaritySettings.UniqueMonsterIcon.Color.Value == SharpDX.Color.DarkOrange,
    "Legacy unique size was lost or missing appearance settings did not receive defaults.");
var rarityCases = new[]
{
    (Rarity: MonsterRarity.White, Appearance: (MonsterIconSettings)raritySettings.NormalMonsterIcon,
        Size: raritySettings.SizeEntityWhiteIcon, Icon: MapIconsIndex.LootFilterLargeWhiteHexagon, Tint: new SharpDX.Color(210, 80, 50, 140), Pixels: 16),
    (Rarity: MonsterRarity.Magic, Appearance: (MonsterIconSettings)raritySettings.MagicMonsterIcon,
        Size: raritySettings.SizeEntityMagicIcon, Icon: MapIconsIndex.LootFilterLargeWhiteCircle, Tint: new SharpDX.Color(40, 180, 230, 210), Pixels: 24),
    (Rarity: MonsterRarity.Rare, Appearance: (MonsterIconSettings)raritySettings.RareMonsterIcon,
        Size: raritySettings.SizeEntityRareIcon, Icon: MapIconsIndex.LootFilterSmallWhiteCircle, Tint: new SharpDX.Color(120, 230, 80, 170), Pixels: 32),
    (Rarity: MonsterRarity.Unique, Appearance: (MonsterIconSettings)raritySettings.UniqueMonsterIcon,
        Size: raritySettings.SizeEntityUniqueIcon, Icon: MapIconsIndex.LootFilterLargeWhiteCircle, Tint: new SharpDX.Color(220, 60, 160, 180), Pixels: 40)
};
var liveRarityIcons = new List<(BaseIcon Icon, MonsterRarity Rarity)>();
foreach (var (rarity, appearance, size, selectedIcon, tint, pixels) in rarityCases)
{
    appearance.Icon = selectedIcon;
    appearance.Color.Value = tint;
    size.Value = pixels;
    var entity = LegionEntity("Metadata/Monsters/LegionLeague/SoldierTest", rarity);
    SetEntityField(entity, "_renderName", "Test monster");
    var hostility = new TimeCache<bool>(() => true, 0);
    hostility.ForceUpdate();
    SetEntityField(entity, "_isHostile", hostility);
    SetEntityField(entity, "_hiddenCheckCache", new TimeCache<bool>(() => false, 0));
    foreach (BaseIcon icon in new BaseIcon[]
    {
        new MonsterIcon(entity, raritySettings, new()),
        new DeliriumIcon(entity, raritySettings, new()),
        new LegionIcon(entity, raritySettings, new())
    })
    {
        Check(icon.MainTexture is MonsterRarityTexture && icon.MainTexture.Size == pixels &&
              icon.MainTexture.UV == SpriteHelper.GetUV(selectedIcon) && icon.MainTexture.Color == tint.ToSystem(),
            $"{icon.GetType().Name} missed {rarity} shape/size/color settings.");
        liveRarityIcons.Add((icon, rarity));
    }
    SetEntityField(entity, "<IsValid>k__BackingField", false);
}
// Editing one rarity must update its cached icons without touching either other rarity.
foreach (var (rarity, appearance, size, selectedIcon, tint, pixels) in rarityCases)
{
    appearance.Icon = MapIconsIndex.LootFilterLargeWhiteHexagon;
    appearance.Color.Value = new SharpDX.Color(12 + pixels, 95, 175, 128);
    size.Value = pixels + 3;
    foreach (var (icon, iconRarity) in liveRarityIcons)
    {
        var expected = rarityCases.First(entry => entry.Rarity == iconRarity);
        icon.MainTexture.Refresh();
        Check(icon.MainTexture.Size == expected.Size.Value &&
              icon.MainTexture.UV == SpriteHelper.GetUV(expected.Appearance.Icon) &&
              icon.MainTexture.Color == expected.Appearance.Color.Value.ToSystem(),
            $"Live edit of {rarity} incorrectly changed cached {iconRarity} {icon.GetType().Name}.");
    }
}
var rarityJson = JsonConvert.SerializeObject(raritySettings, ExileCore.SettingsContainer.jsonSettings);
var reloadedRarities = JsonConvert.DeserializeObject<IconsBuilderSettings>(rarityJson, ExileCore.SettingsContainer.jsonSettings)!;
Check(reloadedRarities.SizeEntityWhiteIcon.Value == raritySettings.SizeEntityWhiteIcon.Value &&
      reloadedRarities.SizeEntityMagicIcon.Value == raritySettings.SizeEntityMagicIcon.Value &&
      reloadedRarities.SizeEntityRareIcon.Value == raritySettings.SizeEntityRareIcon.Value &&
      reloadedRarities.SizeEntityUniqueIcon.Value == raritySettings.SizeEntityUniqueIcon.Value,
    "Independent rarity sizes did not round-trip.");
foreach (var (actual, expected) in new[]
{
    ((MonsterIconSettings)reloadedRarities.NormalMonsterIcon, (MonsterIconSettings)raritySettings.NormalMonsterIcon),
    ((MonsterIconSettings)reloadedRarities.MagicMonsterIcon, (MonsterIconSettings)raritySettings.MagicMonsterIcon),
    ((MonsterIconSettings)reloadedRarities.RareMonsterIcon, (MonsterIconSettings)raritySettings.RareMonsterIcon),
    ((MonsterIconSettings)reloadedRarities.UniqueMonsterIcon, (MonsterIconSettings)raritySettings.UniqueMonsterIcon)
})
    Check(actual.Icon == expected.Icon && actual.Color.Value == expected.Color.Value && actual.IconNode != null,
        "Rarity appearance did not round-trip or recreate its picker.");
Check(!rarityJson.Contains("IconNode"), "Rarity picker UI state leaked into settings JSON.");
foreach (var rarity in new[] { MonsterRarity.White, MonsterRarity.Magic, MonsterRarity.Rare, MonsterRarity.Unique })
{
    var chest = new LegionIcon(LegionEntity("Metadata/Monsters/LegionLeague/MonsterChestTest", rarity), raritySettings, new());
    Check(chest.MainTexture is LegionChestTexture && chest.MainTexture.Color.ToArgb() == System.Drawing.Color.LimeGreen.ToArgb(),
        "Rarity appearance replaced a specialized Legion chest marker.");
}

var defaultLegionUnique = new LegionIcon(LegionEntity("Metadata/Monsters/LegionLeague/GeneralTest", MonsterRarity.Unique),
    new IconsBuilderSettings(), new());
Check(defaultLegionUnique.MainTexture is MonsterRarityTexture &&
      defaultLegionUnique.MainTexture.UV == SpriteHelper.GetUV(MapIconsIndex.LootFilterLargeWhiteHexagon) &&
      defaultLegionUnique.MainTexture.Color.ToArgb() == System.Drawing.Color.DarkOrange.ToArgb(),
    "Legion uniques still receive the hardcoded green chest square.");

// Delirium previously assigned all unique names without checking any toggle.
// Automatic hazard names now have an independent live control, and normal
// rarity toggles also update icons that were built before the setting changed.
var labelSettings = new IconsBuilderSettings();
labelSettings.MonsterRarityNames.ShowUniqueNames.Value = false;
labelSettings.MonsterRarityNames.ShowHazardNames.Value = false;
Entity LabelEntity(string path, string name, MonsterRarity rarity = MonsterRarity.Unique)
{
    var entity = LegionEntity(path, rarity);
    SetEntityField(entity, "_renderName", name);
    SetEntityField(entity, "_isAlive", true);
    var hostility = new TimeCache<bool>(() => true, 0);
    hostility.ForceUpdate();
    SetEntityField(entity, "_isHostile", hostility);
    SetEntityField(entity, "_hiddenCheckCache", new TimeCache<bool>(() => false, 0));
    return entity;
}
foreach (var path in new[]
{
    "Metadata/Monsters/LeagueAffliction/Volatile/AfflictionVolatile",
    "Metadata/Monsters/VolatileCore/VolatileCoreAzurite",
    "Metadata/Monsters/LeagueDelirium/Volatile/DeliriumVomitile"
})
{
    var entity = LabelEntity(path, "Volatile Core");
    BaseIcon[] icons = { new MonsterIcon(entity, labelSettings, new()), new DeliriumIcon(entity, labelSettings, new()) };
    foreach (var icon in icons)
    {
        var texture = icon.MainTexture;
        Check(icon.Text == null, "Disabled hazard names still appeared: " + path);
        labelSettings.MonsterRarityNames.ShowHazardNames.Value = true;
        Check(icon.Text == "Volatile Core", "Hazard toggle did not enable a name independently of unique names.");
        SetEntityField(entity, "<IsValid>k__BackingField", false);
        labelSettings.MonsterRarityNames.ShowHazardNames.Value = false;
        Check(icon.Text == null && ReferenceEquals(texture, icon.MainTexture) && icon.Show(),
            "Hazard-name toggle failed on a cached icon or changed the icon/visibility.");
    }
}
var bossEntity = LabelEntity("Metadata/Monsters/LeagueAffliction/Boss/Test", "Delirium boss");
BaseIcon[] bosses = { new MonsterIcon(bossEntity, labelSettings, new()), new DeliriumIcon(bossEntity, labelSettings, new()) };
foreach (var icon in bosses)
{
    Check(icon.Text == null, "Unique-name toggle was bypassed for a non-hazard boss.");
    labelSettings.MonsterRarityNames.ShowHazardNames.Value = true;
    Check(icon.Text == null, "Hazard toggle enabled unrelated boss names.");
    labelSettings.MonsterRarityNames.ShowUniqueNames.Value = true;
    Check(icon.Text == "Delirium boss", "Enabling unique names did not update a pre-existing boss icon.");
    labelSettings.MonsterRarityNames.ShowUniqueNames.Value = false;
    Check(icon.Text == null, "Disabling unique names retained a cached boss label.");
}
Check(!MonsterLabelPolicy.IsHazard(null) && !MonsterLabelPolicy.IsHazard("Metadata/Monsters/LeagueAffliction/Boss/Test"),
    "Unknown metadata or the whole Delirium league was classified as a hazard.");
var warning = new DeliriumIcon(LabelEntity("Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonBloodBagTest", "Volatile Core"),
    labelSettings, new());
labelSettings.MonsterRarityNames.ShowHazardNames.Value = false;
Check(warning.Text == null, "Disabled Delirium warning still appeared.");
labelSettings.DeliriumText.Value = true;
Check(warning.Text == "Avoid", "Hazard-name toggle suppressed the independently enabled warning.");
labelSettings.DeliriumText.Value = false;
Check(warning.Text == null, "Disabling warning text did not update an existing icon.");
foreach (var (rarity, toggle) in new[]
{
    (MonsterRarity.White, labelSettings.MonsterRarityNames.ShowNormalNames),
    (MonsterRarity.Magic, labelSettings.MonsterRarityNames.ShowMagicNames),
    (MonsterRarity.Rare, labelSettings.MonsterRarityNames.ShowRareNames)
})
{
    var icon = new MonsterIcon(LabelEntity("Metadata/Monsters/Test", "Test name, suffix", rarity), labelSettings, new());
    Check(icon.Text == null, "Disabled rarity name was shown.");
    toggle.Value = true;
    Check(icon.Text == "Test name", "Existing rarity name failed to enable or changed comma-splitting behavior.");
    toggle.Value = false;
    Check(icon.Text == null, "Rarity name persisted after disabling its setting.");
}
var savedLabels = JsonConvert.SerializeObject(labelSettings, ExileCore.SettingsContainer.jsonSettings);
var loadedLabels = JsonConvert.DeserializeObject<IconsBuilderSettings>(savedLabels, ExileCore.SettingsContainer.jsonSettings)!;
Check(!loadedLabels.MonsterRarityNames.ShowHazardNames.Value && !loadedLabels.MonsterRarityNames.ShowUniqueNames.Value,
    "Hazard and unique name settings did not round-trip independently.");
Check(new MonsterNameSettings().ShowHazardNames.Value, "New hazard-name toggle should preserve existing hazard labels by default.");

// Both frozen monster chests and released reward chests share configurable
// appearance and a live visibility switch, independently of monster settings.
var chestSettings = new IconsBuilderSettings();
Check(chestSettings.LegionSettings.ShowChestIcons.Value &&
      chestSettings.LegionSettings.ChestIcon.Icon == MapIconsIndex.LootFilterLargeWhiteSquare &&
      chestSettings.LegionSettings.ChestIcon.Color.Value == SharpDX.Color.LimeGreen,
    "Legion chest defaults should preserve a visible green square.");
var frozenChest = LabelEntity("Metadata/Monsters/LegionLeague/MonsterChestTest", "Legion chest");
SetEntityField(frozenChest, "<Type>k__BackingField", EntityType.Monster);
SetEntityField(frozenChest, "_metadata", frozenChest.Path);
LegionHealth(frozenChest, 100);
var releasedChest = LegionEntity("Metadata/Chests/LegionRewardTest", MonsterRarity.White);
SetEntityField(releasedChest, "<Type>k__BackingField", EntityType.Chest);
SetEntityField(releasedChest, "<League>k__BackingField", LeagueType.Legion);
SetEntityField(releasedChest, "_metadata", releasedChest.Path);
SetEntityField(releasedChest, "_stats", new Dictionary<GameStat, int> { [GameStat.MonsterMinimapIcon] = (int)rewardIndex });
var chestPlugin = new MinimapIcons.MinimapIcons();
typeof(ExileCore.BaseSettingsPlugin<MapIconsSettings>).GetProperty("_Settings")!.SetValue(chestPlugin,
    new MapIconsSettings { IconsBuilderSettings = chestSettings });
var chestBuilder = new IconsBuilder(chestPlugin);
var generateIcon = typeof(IconsBuilder).GetMethod("GenerateIcon", BindingFlags.NonPublic | BindingFlags.Instance)!;
chestSettings.LegionSettings.ProcessSeparately.Value = false;
var frozenChestIcon = (BaseIcon)generateIcon.Invoke(chestBuilder, new object[] { frozenChest })!;
var releasedChestIcon = (BaseIcon)generateIcon.Invoke(chestBuilder, new object[] { releasedChest })!;
Check(frozenChestIcon is LegionIcon && releasedChestIcon is ChestIcon,
    "Legion chest builder routing depended on Process Separately or game replacement settings.");
var general = new LegionIcon(LegionEntity("Metadata/Monsters/LegionLeague/GeneralTest", MonsterRarity.Unique), chestSettings, new());
foreach (var icon in new[] { frozenChestIcon, releasedChestIcon })
{
    Check(icon.MainTexture is LegionChestTexture && icon.Show(), "Built Legion chest missed its texture or visibility.");
    chestSettings.LegionSettings.ShowChestIcons.Value = false;
    Check(!icon.Show() && LegionChestPolicy.ShouldHide(icon.Entity, false),
        "Disabling chest icons did not suppress the entire chest marker and label.");
    chestSettings.LegionSettings.ShowChestIcons.Value = true;
    Check(icon.Show() && !LegionChestPolicy.ShouldHide(icon.Entity, true), "Chest icon did not return after enabling it.");
    SetEntityField(icon.Entity, "<IsValid>k__BackingField", false);
}
chestSettings.LegionSettings.ChestIcon.Icon = MapIconsIndex.LootFilterLargeWhiteHexagon;
chestSettings.LegionSettings.ChestIcon.Size.Value = 26;
chestSettings.LegionSettings.ChestIcon.Color.Value = new SharpDX.Color(240, 70, 180, 160);
foreach (var icon in new[] { frozenChestIcon, releasedChestIcon })
{
    icon.MainTexture.Refresh();
    Check(icon.MainTexture.UV == SpriteHelper.GetUV(MapIconsIndex.LootFilterLargeWhiteHexagon) &&
          icon.MainTexture.Size == 26 && icon.MainTexture.Color == chestSettings.LegionSettings.ChestIcon.Color.Value.ToSystem(),
        "Cached Legion chest did not update shape, size, color, and opacity.");
    chestSettings.LegionSettings.ShowChestIcons.Value = false;
    Check(!icon.Show() && LegionChestPolicy.ShouldHide(icon.Entity, false), "Cached Legion chest ignored the hide toggle.");
    chestSettings.LegionSettings.ShowChestIcons.Value = true;
}
Check(general.MainTexture is MonsterRarityTexture && !LegionChestPolicy.ShouldHide(general.Entity, false),
    "Chest controls affected unique Legion monster appearance or visibility.");
SetEntityField(releasedChest, "<League>k__BackingField", LeagueType.Delirium);
Check(!LegionChestPolicy.ShouldHide(releasedChest, false), "Chest hide setting affected a non-Legion chest.");
var chestJson = JsonConvert.SerializeObject(chestSettings.LegionSettings, ExileCore.SettingsContainer.jsonSettings);
var loadedChests = JsonConvert.DeserializeObject<LegionSettings>(chestJson, ExileCore.SettingsContainer.jsonSettings)!;
Check(loadedChests.ShowChestIcons.Value && loadedChests.ChestIcon.Icon == chestSettings.LegionSettings.ChestIcon.Icon &&
      loadedChests.ChestIcon.Size.Value == 26 && loadedChests.ChestIcon.Color.Value == chestSettings.LegionSettings.ChestIcon.Color.Value &&
      loadedChests.ChestIcon.IconNode != null && !chestJson.Contains("IconNode"),
    "Legion chest settings did not round-trip independently of transient picker state.");

// The custom settings presentation must bind every old node without changing
// values or JSON keys. Check paths and editor types without native rendering.
var menuSettings = new MapIconsSettings();
var menuBefore = JsonConvert.SerializeObject(menuSettings, ExileCore.SettingsContainer.jsonSettings);
var menuFields = SettingsMenuLayout.Sections.SelectMany(section => section.Fields).ToArray();
Check(menuFields.Select(field => field.Path).Distinct().Count() == menuFields.Length, "A setting appears twice in the menu.");
foreach (var section in SettingsMenuLayout.Sections)
{
    Check(SettingsMenuLayout.Tabs.Contains(section.Tab), "Section points to an unreachable tab: " + section.Title);
    foreach (var field in section.Fields)
    {
        var node = SettingsMenuLayout.Resolve(menuSettings, field.Path);
        Check(node is ToggleNode or RangeNode<int> or RangeNode<float> or ColorNode or MonsterIconSettings or
            ContentNode<TextNode> or ContentNode<CustomIconSettings>, "Menu field has no editor: " + field.Path);
        Check(SettingsMenuLayout.Enabled(menuSettings, field), "A default-on menu condition did not resolve: " + field.Path);
    }
}
IEnumerable<string> EditablePaths(object settingsObject, string prefix = "")
{
    foreach (var property in settingsObject.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
    {
        var path = prefix + property.Name;
        var node = property.GetValue(settingsObject);
        if (node is ToggleNode or RangeNode<int> or RangeNode<float> or ColorNode or ContentNode<TextNode> or ContentNode<CustomIconSettings>)
            yield return path;
        else if (node is IconsBuilderSettings or LegionSettings or MonsterNameSettings or MonsterIconSettings)
        {
            if (node is MonsterIconSettings) yield return path; // Icon picker edits its Icon field.
            foreach (var nested in EditablePaths(node, path + ".")) yield return nested;
        }
    }
}
foreach (var path in EditablePaths(menuSettings))
    Check(path == "Enable" || menuFields.Any(field => field.Path == path), "Existing setting disappeared from the new menu: " + path);
Check(SettingsMenuLayout.Matches("LEGION chest", "Legion Chest appearance") &&
      !SettingsMenuLayout.Matches("legion hazard", "Legion Chest appearance"), "Menu search lost case-insensitive all-word matching.");
var chestColorField = menuFields.Single(field => field.Path == "IconsBuilderSettings.LegionSettings.ChestIcon.Color");
menuSettings.IconsBuilderSettings.LegionSettings.ShowChestIcons.Value = false;
Check(!SettingsMenuLayout.Enabled(menuSettings, chestColorField), "Hidden chest appearance controls remained enabled.");
menuSettings.IconsBuilderSettings.LegionSettings.ShowChestIcons.Value = true;
Check(menuBefore == JsonConvert.SerializeObject(menuSettings, ExileCore.SettingsContainer.jsonSettings),
    "Building/resolving the menu changed persisted settings or introduced UI-only keys.");

// Benchmark cached matching and priority rebuilds after buffers/JIT have warmed.
var benchmarkPatterns = new List<string> { "^Metadata/Monsters/" };
Func<string, string> readPattern = static value => value;
matcher.Update(benchmarkPatterns, readPattern);
for (var i = 0; i < 10000; i++) matcher.Matches("Metadata/Monsters/Test");
var timer = new Stopwatch();
var before = GC.GetAllocatedBytesForCurrentThread();
timer.Start();
for (var i = 0; i < 100000; i++)
{
    matcher.Update(benchmarkPatterns, readPattern);
    if (!matcher.Matches("Metadata/Monsters/Test")) throw new Exception("Warm matcher lost a result.");
}
timer.Stop();
var matcherBytes = GC.GetAllocatedBytesForCurrentThread() - before;
Check(matcherBytes == 0, "Cached matcher allocated per call: " + matcherBytes);
Console.WriteLine($"100,000 cached regex checks/settings validations: {timer.Elapsed.TotalMilliseconds:F1} ms; {matcherBytes} allocated bytes total.");

// Reuse exactly the same priorities/capacities as the previous build.
for (var i = 0; i < 100; i++)
{
    priorityBuffer.Clear();
    foreach (var item in input) priorityBuffer.Add(item, item.Priority);
    priorityBuffer.Build();
}
timer.Reset(); before = GC.GetAllocatedBytesForCurrentThread(); timer.Start();
for (var i = 0; i < 100; i++)
{
    priorityBuffer.Clear();
    foreach (var item in input) priorityBuffer.Add(item, item.Priority);
    priorityBuffer.Build();
}
timer.Stop();
var sortBytes = GC.GetAllocatedBytesForCurrentThread() - before;
Check(sortBytes == 0, "Stable priority-buffer refresh allocated " + sortBytes + " bytes.");
Console.WriteLine($"100 priority-buffer rebuilds ({input.Count:N0} entries each): {timer.Elapsed.TotalMilliseconds:F1} ms; {sortBytes} allocated bytes.");
Console.WriteLine($"Passed {checks:N0} matching, snapshot concurrency, ordering, retry, height-cache, projection, and settings checks. No game access or native rendering used.");
