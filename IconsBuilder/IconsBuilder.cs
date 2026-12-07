using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ExileCore;
using ExileCore.PoEMemory.Components;
using ExileCore.PoEMemory.MemoryObjects;
using ExileCore.Shared.Enums;
using GameOffsets.Native;
using MinimapIcons.IconsBuilder.Icons;

namespace MinimapIcons.IconsBuilder;

public class IconsBuilder
{
    private readonly MinimapIcons _plugin;

    public IconsBuilder(MinimapIcons plugin)
    {
        _plugin = plugin;
    }

    public IconsBuilderSettings Settings => _plugin.Settings.IconsBuilderSettings;

    private string DefaultAlertFile => Path.Combine(_plugin.DirectoryFullName, "config", "mod_alerts.txt");
    private string CustomAlertFile => Path.Combine(_plugin.ConfigDirectory, "mod_alerts.txt");
    private string DefaultIgnoreFile => Path.Combine(_plugin.DirectoryFullName, "config", "ignored_entities.txt");
    private string CustomIgnoreFile => Path.Combine(_plugin.ConfigDirectory, "ignored_entities.txt");

    private List<string> IgnoredEntities { get; set; } = new();
    private readonly Dictionary<string, bool> _ignoredPathCache = new(StringComparer.Ordinal);
    private readonly ConditionalWeakTable<Entity, IconBuildAttempt> _buildAttempts = new();
    private long _nextErrorLog;
    private Dictionary<string, Vector2i> AlertEntitiesWithIconSize { get; set; } = new Dictionary<string, Vector2i>();

    internal static bool IsSkippedType(EntityType type) => type is
        EntityType.HideoutDecoration or EntityType.Effect or EntityType.Light or
        EntityType.ServerObject or EntityType.Daemon or EntityType.Error;

    private int RunCounter { get; set; }
    private int IconVersion;
        
    private void ReadAlertFile()
    {
        AlertEntitiesWithIconSize.Clear();
        var customAlertFilePath = CustomAlertFile;
        var path = File.Exists(customAlertFilePath) ? customAlertFilePath : DefaultAlertFile;
        if (!File.Exists(path))
        {
            DebugWindow.LogError($"IconsBuilder -> Alert entities file does not exist. Path: {path}");
            return;
        }
        var readAllLines = File.ReadAllLines(path);

        foreach (var readAllLine in readAllLines)
        {
            if (string.IsNullOrWhiteSpace(readAllLine) || readAllLine.TrimStart().StartsWith('#')) continue;
            var entityMetadata = readAllLine.Split(';');
            if (entityMetadata.Length < 3) { _plugin.LogError($"IconsBuilder: invalid alert line: {readAllLine}"); continue; }
            var iconSize = entityMetadata[2].Trim().Split(',');
            if (iconSize.Length < 2 || !int.TryParse(iconSize[0], out var x) || !int.TryParse(iconSize[1], out var y))
            { _plugin.LogError($"IconsBuilder: invalid icon coordinates: {readAllLine}"); continue; }
            AlertEntitiesWithIconSize[entityMetadata[0]] = new Vector2i(x, y);
        }
    }

    private void ReadIgnoreFile()
    {
        _ignoredPathCache.Clear();
        IgnoredEntities.Clear();
        var customIgnoreFilePath = CustomIgnoreFile;
        var path = File.Exists(customIgnoreFilePath) ? customIgnoreFilePath : DefaultIgnoreFile;
        if (!File.Exists(path))
        {
           _plugin.LogError($"IconsBuilder -> Ignored entities file does not exist. Path: {path}");
            return;
        }
        IgnoredEntities = File.ReadAllLines(path).Where(line => !string.IsNullOrWhiteSpace(line) && !line.StartsWith('#')).ToList();
    }

    public void AreaChange(AreaInstance area)
    {
        _buildAttempts.Clear();
        ReadAlertFile();
        ReadIgnoreFile();
    }

    public bool Initialise()
    {
        Settings.ResetIcons.OnPressed = () => { IconVersion++; _buildAttempts.Clear(); };
        ReadAlertFile();           
        ReadIgnoreFile();
        return true;
    }

    public void Tick()
    {
        RunCounter++;
        if (RunCounter % Math.Max(1, Settings.RunEveryXTicks.Value) != 0) return;

        AddIcons();
    }

    private void AddIcons()
    {
        var now = Environment.TickCount64;
        AddIcons(_plugin.GameController.Entities, now);
        if (Settings.ShowSleepingEntities &&
            _plugin.GameController.SleepingEntityListWrapper?.Entities is { Count: > 0 } sleepingEntities)
        {
            AddIcons(sleepingEntities, now);
        }
    }

    private void AddIcons(IEnumerable<Entity> source, long now)
    {
        if (source == null) return;
        foreach (var entity in source)
        {
            IconBuildAttempt attempt = null;
            try
            {
                if (entity == null) continue;
                if (entity.GetHudComponent<BaseIcon>() is { Version: var version, } && version >= IconVersion) continue;
                attempt = _buildAttempts.GetValue(entity, static _ => new IconBuildAttempt());
                if (!attempt.IsDue(IconVersion, now)) continue;
                if (!entity.IsValid) { attempt.Retry(now); continue; }
                if (entity.Type == EntityType.Error) { attempt.Retry(now); continue; }
                if (SkipIcon(entity)) { attempt.Skip(); continue; }

                var icon = GenerateIcon(entity);
                if (icon == null) { attempt.Retry(now); continue; }
                icon.Version = IconVersion;
                entity.SetHudComponent(icon);
            }
            catch (Exception ex)
            {
                attempt?.Retry(now);
                if (now >= _nextErrorLog)
                {
                    _nextErrorLog = now + 5000;
                    _plugin.LogError($"Failed to build an icon for {entity}: {ex}");
                }
            }
        }
    }

    private bool SkipIcon(Entity entity)
    {
        if (IsSkippedType(entity.Type)) return true;
        var path = entity.Path;
        if (path == null) return false;
        if (_ignoredPathCache.TryGetValue(path, out var skipped)) return skipped;
        skipped = false;
        foreach (var fragment in IgnoredEntities)
            if (path.Contains(fragment, StringComparison.Ordinal)) { skipped = true; break; }
        if (_ignoredPathCache.Count < 8192) _ignoredPathCache[path] = skipped;
        return skipped;
    }

    private static readonly ConditionalWeakTable<string, Regex> _regexes = [];

    private BaseIcon GenerateIcon(Entity entity)
    {
        var metadata = entity.Metadata;
        var path = entity.Path;
        if (metadata == null || path == null) return null;
        foreach (var customIconConfig in Settings.CustomIcons.Content)
            if (GetRegex(customIconConfig.MetadataRegex.Value).IsMatch(metadata))
                return new CustomIcon(entity, Settings, customIconConfig);

        // Legion chest appearance must not be bypassed by game replacements or
        // Process Separately. Retain custom metadata rule precedence above.
        if (LegionChestPolicy.IsChest(entity))
        {
            if (LegionChestPolicy.IsMonsterChest(path))
                return entity.IsAlive ? new LegionIcon(entity, Settings, AlertEntitiesWithIconSize) : null;
            return !entity.IsOpened ? new ChestIcon(entity, Settings) : null;
        }

        if (entity.Type == EntityType.WorldItem)
        {
            if (Settings.UseReplacementsForItemIconsWhenOutOfRange &&
                entity.TryGetComponent<WorldItem>(out var worldItem) && 
                worldItem.Icon is var icon && 
                icon != MapIconsIndex.None)
            {
                return new IngameItemReplacerIcon(entity, Settings, icon);
            }
            else
            {
                return null;
            }
        }

        if (Settings.UseReplacementsForGameIconsWhenOutOfRange &&
            entity.TryGetComponent<MinimapIcon>(out var minimapIconComponent) &&
            (!minimapIconComponent.IsHide || _plugin.Settings.MatchesIgnoreHidden(entity.Path)) &&
            !Settings.MatchesMonsterIcon(entity.Path))
        {
            var name = minimapIconComponent.Name;
            if (!string.IsNullOrEmpty(name))
            {
                return new IngameIconReplacerIcon(entity, Settings, _plugin.Settings);
            }
        }

        //Monsters
        if (entity.Type == EntityType.Monster)
        {
            if (!entity.IsAlive) return null;

            if (entity.League == LeagueType.Legion && Settings.LegionSettings.ProcessSeparately)
                return new LegionIcon(entity, Settings, AlertEntitiesWithIconSize);
            if (entity.League == LeagueType.Delirium)
                return new DeliriumIcon(entity, Settings, AlertEntitiesWithIconSize);

            return new MonsterIcon(entity, Settings, AlertEntitiesWithIconSize);
        }

        //NPC
        if (entity.Type == EntityType.Npc)
            return new NpcIcon(entity, Settings);

        //Player
        if (entity.Type == EntityType.Player)
        {
            if (!entity.TryGetComponent<Player>(out var player) ||
                player.PlayerName is not {} playerName ||
                _plugin.GameController.IngameState.Data.LocalPlayer.Address == entity.Address ||
                _plugin.GameController.IngameState.Data.LocalPlayer.GetComponent<Render>().Name == entity.RenderName) return null;

            if (!entity.IsValid) return null;
            return new PlayerIcon(entity, Settings, playerName);
        }

        //Chests
        if (entity.Type == EntityType.Chest && !entity.IsOpened)
            return new ChestIcon(entity, Settings);

        //Area transition
        if (entity.Type == EntityType.AreaTransition)
            return new MiscIcon(entity, Settings);

        //Shrine
        if (entity.HasComponent<Shrine>())
            return new ShrineIcon(entity, Settings);

        if (entity.HasComponent<Transitionable>() && entity.HasComponent<MinimapIcon>())
        {
            //Mission marker
            if (path == "Metadata/MiscellaneousObjects/MissionMarker" ||
                entity.GetComponent<MinimapIcon>()?.Name == "MissionTarget")
                return new MissionMarkerIcon(entity, Settings);

            return new MiscIcon(entity, Settings);
        }

        if (entity.HasComponent<MinimapIcon>() && entity.HasComponent<Targetable>() ||
            entity.Path.Contains("Metadata/Terrain/Leagues/Delve/Objects/EncounterControlObjects/AzuriteEncounterController") ||
            entity.Type == EntityType.LegionMonolith ||
            entity.Path is "Metadata/Terrain/Leagues/Sanctum/Objects/SanctumMote")
            return new MiscIcon(entity, Settings);

        return null;
    }

    public static Regex GetRegex(string regex)
    {
        return _regexes.GetValue(regex, p => new Regex(p));
    }
}
