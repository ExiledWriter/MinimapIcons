using ExileCore;
using ExileCore.PoEMemory.Components;
using ExileCore.PoEMemory.Elements;
using ExileCore.PoEMemory.MemoryObjects;
using ExileCore.Shared.Cache;
using ExileCore.Shared.Enums;
using ExileCore.Shared.Helpers;
using ExileCore.Shared.Interfaces;
using MinimapIcons.IconsBuilder.Icons;
using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using Color = SharpDX.Color;
using RectangleF = SharpDX.RectangleF;
using Vector2 = System.Numerics.Vector2;

namespace MinimapIcons;

public partial class MinimapIcons : BaseSettingsPlugin<MapIconsSettings>
{
    private static readonly List<string> Ignored =
    [
        "Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonEyes1",
        "Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonEyes2",
        "Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonEyes3",
        "Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonSpikes",
        "Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonSpikes2",
        "Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonSpikes3",
        "Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonPimple1",
        "Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonPimple2",
        "Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonPimple3",
        "Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonGoatFillet1Vanish",
        "Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonGoatFillet2Vanish",
        "Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonGoatRhoa1Vanish",
        "Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemonGoatRhoa2Vanish",

        // Conquerors Ignores
        "Metadata/Monsters/AtlasExiles/AtlasExile1@",
        "Metadata/Monsters/AtlasExiles/CrusaderInfluenceMonsters/CrusaderArcaneRune",
        "Metadata/Monsters/AtlasExiles/AtlasExile2_",
        "Metadata/Monsters/AtlasExiles/EyrieInfluenceMonsters/EyrieFrostnadoDaemon",
        "Metadata/Monsters/AtlasExiles/AtlasExile3@",
        "Metadata/Monsters/AtlasExiles/AtlasExile3AcidPitDaemon",
        "Metadata/Monsters/AtlasExiles/AtlasExile3BurrowingViperMelee",
        "Metadata/Monsters/AtlasExiles/AtlasExile3BurrowingViperRanged",
        "Metadata/Monsters/AtlasExiles/AtlasExile4@",
        "Metadata/Monsters/AtlasExiles/AtlasExile4ApparitionCascade",
        "Metadata/Monsters/AtlasExiles/AtlasExile5Apparition",
        "Metadata/Monsters/AtlasExiles/AtlasExile5Throne",

        // Incursion Ignores
        "Metadata/Monsters/LeagueIncursion/VaalSaucerRoomTurret",
        "Metadata/Monsters/LeagueIncursion/VaalSaucerTurret",
        "Metadata/Monsters/LeagueIncursion/VaalSaucerTurret",

        // Betrayal Ignores
        "Metadata/Monsters/LeagueBetrayal/BetrayalTaserNet",
        "Metadata/Monsters/LeagueBetrayal/FortTurret/FortTurret1Safehouse",
        "Metadata/Monsters/LeagueBetrayal/FortTurret/FortTurret1",
        "Metadata/Monsters/LeagueBetrayal/MasterNinjaCop",
        "Metadata/Monsters/LeagueBetrayal/BetrayalRikerMortarDaemon",
        "Metadata/Monsters/LeagueBetrayal/BetrayalBoneNovaDaemon",
        "Metadata/Monsters/LeagueBetrayal/BetrayalCatarinaPillarDaemon_",
        "Metadata/Monsters/LeagueBetrayal/BetrayalUpgrades/BetrayalDaemonCorpseConsume",

        // Legion Ignores
        "Metadata/Monsters/LegionLeague/LegionVaalGeneralProjectileDaemon",
        "Metadata/Monsters/LegionLeague/LegionSergeantStampedeDaemon",
        "Metadata/Monsters/LegionLeague/LegionSandTornadoDaemon",
        "Metadata/Monsters/LegionLeague/LegionVaalGeneralMoveDaemonQuad", // Viper Napuatzi, Legion Boss

        // Random Ignores
        "Metadata/Monsters/InvisibleFire/InvisibleSandstorm_",
        "Metadata/Monsters/InvisibleFire/InvisibleFrostnado",
        "Metadata/Monsters/InvisibleFire/InvisibleFireAfflictionDemonColdDegen",
        "Metadata/Monsters/InvisibleFire/InvisibleFireAfflictionDemonColdDegenUnique",
        "Metadata/Monsters/InvisibleFire/InvisibleFireAfflictionCorpseDegen",
        "Metadata/Monsters/InvisibleFire/InvisibleFireEyrieHurricane",
        "Metadata/Monsters/InvisibleFire/InvisibleIonCannonFrost",
        "Metadata/Monsters/InvisibleFire/AfflictionBossFinalDeathZone",
        "Metadata/Monsters/InvisibleFire/InvisibleFireDoedreSewers",
        "Metadata/Monsters/InvisibleFire/InvisibleFireDelveFlameTornadoSpiked",
        "Metadata/Monsters/InvisibleFire/InvisibleHolyCannon",
        "Metadata/Monsters/InvisibleFire/DelveVaalBossInvisibleLight",
        "Metadata/Monsters/InvisibleFire/InvisibleChaosstorm", // Avatar of Undoing, Geode Boss
        "Metadata/Monsters/InvisibleFire/InvisibleKitavaCannon",

        "Metadata/Monsters/InvisibleCurse/InvisibleFrostbiteStationary",
        "Metadata/Monsters/InvisibleCurse/InvisibleConductivityStationary",
        "Metadata/Monsters/InvisibleCurse/InvisibleEnfeeble",

        "Metadata/Monsters/InvisibleAura/InvisibleWrathStationary",

        // "Metadata/Monsters/Labyrinth/GoddessOfJustice",
        // "Metadata/Monsters/Labyrinth/GoddessOfJusticeMapBoss",
        "Metadata/Monsters/Frog/FrogGod/SilverOrb",
        "Metadata/Monsters/Frog/FrogGod/SilverPool",
        "Metadata/Monsters/LunarisSolaris/SolarisCelestialFormAmbushUniqueMap",
        "Metadata/Monsters/Invisible/MaligaroSoulInvisibleBladeVortex",
        "Metadata/Monsters/Daemon",
        "Metadata/Monsters/Daemon/MaligaroBladeVortexDaemon",
        "Metadata/Monsters/Daemon/SilverPoolChillDaemon",
        "Metadata/Monsters/AvariusCasticus/AvariusCasticusStatue",
        "Metadata/Monsters/Maligaro/MaligaroDesecrate",

        "Metadata/Monsters/Avatar/AvatarMagmaOrbDaemon",
        "Metadata/Monsters/Monkeys/FlameBearerTalismanT2Ghost",
        "Metadata/Monsters/Totems/TalismanTotem/TalismanTotemDeathscape",
        "Metadata/Monsters/BeehiveBehemoth/BeehiveBehemothSwampDaemon",
        "Metadata/Monsters/VaalWraith/VaalWraithChampionMinion",

        // Synthesis
        "Metadata/Monsters/LeagueSynthesis/SynthesisDroneBossTurret1",
        "Metadata/Monsters/LeagueSynthesis/SynthesisDroneBossTurret2",
        "Metadata/Monsters/LeagueSynthesis/SynthesisDroneBossTurret3",
        "Metadata/Monsters/LeagueSynthesis/SynthesisDroneBossTurret4",
        "Metadata/Monsters/LeagueSynthesis/SynthesisWalkerSpawned_",

        //Ritual
        "Metadata/Monsters/LeagueRitual/FireMeteorDaemon",
        "Metadata/Monsters/LeagueRitual/GenericSpeedDaemon",
        "Metadata/Monsters/LeagueRitual/ColdRotatingBeamDaemon",
        "Metadata/Monsters/LeagueRitual/ColdRotatingBeamDaemonUber",
        "Metadata/Monsters/LeagueRitual/GenericEnergyShieldDaemon",
        "Metadata/Monsters/LeagueRitual/GenericMassiveDaemon",
        "Metadata/Monsters/LeagueRitual/ChaosGreenVinesDaemon_",
        "Metadata/Monsters/LeagueRitual/ChaosSoulrendPortalDaemon",
        "Metadata/Monsters/LeagueRitual/VaalAtziriDaemon",
        "Metadata/Monsters/LeagueRitual/LightningPylonDaemon",

        // Bestiary
        "Metadata/Monsters/LeagueBestiary/RootSpiderBestiaryAmbush",
        "Metadata/Monsters/LeagueBestiary/BlackScorpionBestiaryBurrowTornado",
        "Metadata/Monsters/LeagueBestiary/ModDaemonCorpseEruption",
        "Metadata/Monsters/LeagueBestiary/ModDaemonSandLeaperExplode1",
        "Metadata/Monsters/LeagueBestiary/ModDaemonStampede1",
        "Metadata/Monsters/LeagueBestiary/ModDaemonGraspingPincers1",
        "Metadata/Monsters/LeagueBestiary/ModDaemonPouncingShade1",
        "Metadata/Monsters/LeagueBestiary/ModDaemonPouncingShadeQuickHit",
        "Metadata/Monsters/LeagueBestiary/ModDaemonFire1",
        "Metadata/Monsters/LeagueBestiary/ModDaemonVultureBomb1",
        "Metadata/Monsters/LeagueBestiary/ModDaemonVultureBombCast1",
        "Metadata/Monsters/LeagueBestiary/ModDaemonParasiticSquid1",
        "Metadata/Monsters/LeagueBestiary/ModDaemonBloodRaven1",
        "Metadata/Monsters/LeagueBestiary/SandLeaperBestiaryClone",
        "Metadata/Monsters/LeagueBestiary/SpiderPlagueBestiaryExplode",
        "Metadata/Monsters/LeagueBestiary/ParasiticSquidBestiaryClone",
        "Metadata/Monsters/LeagueBestiary/HellionBestiaryClone",
        "Metadata/Monsters/LeagueBestiary/BestiarySpiderCocoon",
        "Metadata/Monsters/LeagueBestiary/GemFrogBestiaryClone",

        // Ritual
        "Metadata/Monsters/LeagueRitual/GoldenCoinDaemon",
        "Metadata/Monsters/LeagueRitual/GenericLifeDaemon",
        "Metadata/Monsters/LeagueRitual/GenericChargesDaemon"
    ];

    private readonly ConcurrentDictionary<string, bool> IgnoreCache = new(StringComparer.Ordinal);
    private readonly StablePriorityBuffer<BaseIcon> _iconBuffer = new();
    private readonly LegionBreakoutFilter _legionBreakoutFilter = new();
    private int _areaVersion;
    private double _lastTickMs, _lastRenderMs, _lastListBuildMs;
    private int _lastDrawn, _lastTerrainHits, _lastTerrainReads;

    private IngameUIElements _ingameUi;
    private bool? _largeMap;
    private float _mapScale;
    private Vector2 _mapCenter;
    private SubMap LargeMapWindow => GameController.Game.IngameState.IngameUi.Map.LargeMap;
    private CachedValue<List<BaseIcon>> _iconListCache;
    private IconsBuilder.IconsBuilder _iconsBuilder;
    private IconsBuilder.IconsBuilder IconsBuilder => _iconsBuilder ??= new IconsBuilder.IconsBuilder(this);

    public override bool Initialise()
    {
        Settings.AlwaysShownIngameIcons.Content = Settings.AlwaysShownIngameIcons.Content.DistinctBy(x => x.Value).ToList();
        Settings.RefreshMatchers();
        IconsBuilder.Initialise();
        Graphics.InitImage("sprites.png");
        Graphics.InitImage("Icons.png");
        CanUseMultiThreading = true;
        _iconListCache = CreateIconListCache();
        Settings.IconListRefreshPeriod.OnValueChanged += RefreshPeriodChanged;
        return true;
    }

    public override void AreaChange(AreaInstance area)
    {
        _areaVersion++;
        _largeMap = null;
        IgnoreCache.Clear();
        _legionBreakoutFilter.Clear();
        Settings.ClearMatches();
        _iconListCache = CreateIconListCache();
        IconsBuilder.AreaChange(area);
    }

    private void RefreshPeriodChanged(object sender, int value) => _iconListCache = CreateIconListCache();

    public override void OnPluginDestroyForHotReload()
    {
        SaveMenuSettings();
        Settings.IconListRefreshPeriod.OnValueChanged -= RefreshPeriodChanged;
        base.OnPluginDestroyForHotReload();
    }

    private TimeCache<List<BaseIcon>> CreateIconListCache()
    {
        return new TimeCache<List<BaseIcon>>(BuildIconList, Settings.IconListRefreshPeriod);
    }

    private List<BaseIcon> BuildIconList()
    {
        var started = Settings.ShowPerformanceStats ? Stopwatch.GetTimestamp() : 0;
        // This buffer is owned by Render: no tick/area callback modifies it.
        _iconBuffer.Clear();
        AddToIconList(Settings.DrawCachedEntities ? GameController?.EntityListWrapper?.Entities : GameController?.EntityListWrapper?.OnlyValidEntities);
        if (Settings.IconsBuilderSettings.ShowSleepingEntities && GameController?.SleepingEntityListWrapper?.Entities is { Count: > 0 } sleeping)
            AddToIconList(sleeping);
        var result = _iconBuffer.Build();
        if (started != 0) _lastListBuildMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        return result;
    }

    private void AddToIconList(IEnumerable<Entity> entities)
    {
        if (entities == null) return;
        var cacheBreach = Settings.CacheBreachEntities.Value;
        foreach (var entity in entities)
        {
            if (entity?.GetHudComponent<BaseIcon>() is not { } icon) continue;
            if (!cacheBreach)
            {
                var path = icon.Entity.Path;
                if ((path.Contains("Breach/Monsters", StringComparison.Ordinal) || path.Contains("Chests/breach", StringComparison.Ordinal)) && !icon.Entity.IsValid) continue;
            }
            _iconBuffer.Add(icon, (int)icon.Priority);
        }
    }

    private bool IsIgnoredPath(string path)
    {
        if (path == null) return true;
        if (IgnoreCache.TryGetValue(path, out var ignored)) return ignored;
        ignored = false;
        foreach (var prefix in Ignored)
            if (path.StartsWith(prefix, StringComparison.Ordinal)) { ignored = true; break; }
        if (IgnoreCache.Count < 8192) IgnoreCache.TryAdd(path, ignored);
        return ignored;
    }

    public override Job Tick()
    {
        if (!Settings.Enable || GameController == null || !GameController.InGame || GameController.IsLoading || GameController.IngameState?.IngameUi == null)
        {
            _largeMap = null;
            return null;
        }
        var started = Settings.ShowPerformanceStats ? Stopwatch.GetTimestamp() : 0;
        Settings.RefreshMatchers();
        IconsBuilder.Tick();
        _ingameUi = GameController.Game.IngameState.IngameUi;

        var smallMiniMap = _ingameUi.Map.SmallMiniMap;
        if (smallMiniMap.IsValid && smallMiniMap.IsVisibleLocal)
        {
            var mapRect = smallMiniMap.GetClientRectCache;
            _mapCenter = mapRect.Center.ToVector2Num();
            _largeMap = false;
            _mapScale = smallMiniMap.MapScale;
        }
        else if (_ingameUi.Map.LargeMap.IsVisibleLocal)
        {
            var largeMapWindow = LargeMapWindow;
            _mapCenter = largeMapWindow.MapCenter;
            _largeMap = true;
            _mapScale = largeMapWindow.MapScale;
        }
        else
        {
            _largeMap = null;
        }
        if (started != 0) _lastTickMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        return null;
    }

    public override void Render()
    {
        if (!Settings.Enable || GameController == null || GameController.IsLoading || _ingameUi == null || _iconListCache == null || _largeMap == null ||
            !GameController.InGame ||
            Settings.DrawOnlyOnLargeMap && _largeMap != true) 
            return;

        if (!Settings.IgnoreFullscreenPanels &&
            _ingameUi.FullscreenPanels.Any(x => x.IsVisible) ||
            !Settings.IgnoreLargePanels &&
            _ingameUi.LargePanels.Any(x => x.IsVisible))
            return;

        var playerRender = GameController?.Player?.GetComponent<Render>();
        if (playerRender == null) return;
        var playerPos = playerRender.PosNum.WorldToGrid();
        var playerHeight = -playerRender.UnclampedHeight;
        var started = Settings.ShowPerformanceStats ? Stopwatch.GetTimestamp() : 0;
        var smallMap = _largeMap == false;
        var smallMapBounds = smallMap ? _ingameUi.Map.SmallMiniMap.GetClientRectCache : default;
        var mapCenter = _mapCenter;
        var mapScale = _mapScale;
        var data = GameController.IngameState.Data;
        if (data == null || data.Address == 0) return;
        var dataAddress = data.Address;
        var areaVersion = _areaVersion;
        var drawMonsters = Settings.DrawMonsters.Value;
        var replacements = Settings.DrawReplacementsForGameIconsWhenOutOfRange.Value;
        var highlightHidden = Settings.HighlightHiddenMonsters.Value;
        var textOffset = Settings.ZForText.Value;
        var drawn = 0;
        var heightHits = 0;
        var heightReads = 0;

        var baseIcons = _iconListCache.Value;
        if (baseIcons == null) return;

        foreach (var icon in baseIcons)
        {
            if (icon?.Entity == null) continue;

            var entity = icon.Entity;
            var path = entity.Path;
            var isLegionChest = LegionChestPolicy.IsChest(entity);
            if (LegionChestPolicy.ShouldHide(entity, Settings.IconsBuilderSettings.LegionSettings.ShowChestIcons.Value))
                continue;
            if (!drawMonsters && entity.Type == EntityType.Monster)
                continue;

            if (IsIgnoredPath(path))
                continue;

            if (path.StartsWith(
                    "Metadata/Monsters/AtlasExiles/BasiliskInfluenceMonsters/BasiliskBurrowingViper", StringComparison.Ordinal)
                && entity.Rarity != MonsterRarity.Unique)
                continue;

            if (_legionBreakoutFilter.ShouldHide(entity,
                    Settings.IconsBuilderSettings.LegionSettings.HideBrokenOutMonsters.Value,
                    Settings.IconsBuilderSettings.LegionSettings.HideInactiveLegionIcons.Value))
                continue;

            if (!icon.Show())
                continue;

            if (icon.HasIngameIcon &&
                icon is not CustomIcon &&
                !isLegionChest &&
                (!replacements || entity.IsValid) &&
                !Settings.MatchesAlwaysShown(path))
                continue;

            var iconValueMainTexture = icon.MainTexture;
            if (iconValueMainTexture == null) continue;
            iconValueMainTexture.Refresh();
            var iconGridPos = icon.GridPosition();
            if (!float.IsFinite(iconGridPos.X) || !float.IsFinite(iconGridPos.Y)) continue;
            if (icon.TerrainHeight.TryGet(iconGridPos, areaVersion, dataAddress, out var terrainHeight)) heightHits++;
            else
            {
                terrainHeight = data.GetTerrainHeightAt(iconGridPos);
                if (!float.IsFinite(terrainHeight)) continue;
                icon.TerrainHeight.Store(iconGridPos, areaVersion, dataAddress, terrainHeight);
                heightReads++;
            }
            var position = mapCenter + MapProjection.Project(iconGridPos - playerPos,
                (playerHeight + terrainHeight) * PoeMapExtension.WorldToGridConversion, mapScale);

            var size = iconValueMainTexture.Size;
            var halfSize = size / 2f;
            icon.DrawRect = new RectangleF(position.X - halfSize, position.Y - halfSize, size, size);
            var drawRect = icon.DrawRect;
            if (smallMap && !smallMapBounds.Contains(drawRect))
                continue;

            Graphics.DrawImage(iconValueMainTexture.FileName, drawRect, iconValueMainTexture.UV, iconValueMainTexture.Color.ToSharpDx());
            drawn++;
            if (icon.BorderColor is { } borderColor)
            {
                Graphics.DrawFrame(drawRect, borderColor.ToSharpDx(), 1);
            }

            if (highlightHidden && icon.Hidden())
            {
                var s = drawRect.Width * 0.1f;
                drawRect.Inflate(-s, -s);

                Graphics.DrawImage("Icons.png", drawRect,
                    SpriteHelper.GetUV(MapIconsIndex.LootFilterSmallWhiteCircle), Color.White);

                drawRect.Inflate(s, s);
            }

            if (!string.IsNullOrEmpty(icon.Text))
                Graphics.DrawText(icon.Text, position.Translate(0, textOffset), icon.TextColor?.ToSharpDx() ?? Color.White, FontAlign.Center);
        }
        if (started != 0)
        {
            _lastRenderMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            _lastDrawn = drawn;
            _lastTerrainHits = heightHits;
            _lastTerrainReads = heightReads;
        }
    }
}

public static class Extensions
{
    public static T GetOrAdd<TKey, T>(this Dictionary<TKey, T> dictionary, TKey key, Func<T> valueFunc)
    {
        if (dictionary.TryGetValue(key, out var result))
        {
            return result;
        }

        result = valueFunc();
        dictionary[key] = result;
        return result;
    }
}
