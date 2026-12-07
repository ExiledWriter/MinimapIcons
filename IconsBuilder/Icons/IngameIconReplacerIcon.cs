using System;
using System.Linq;
using ExileCore.PoEMemory;
using ExileCore.PoEMemory.Components;
using ExileCore.PoEMemory.MemoryObjects;
using ExileCore.Shared;
using ExileCore.Shared.Enums;
using ExileCore.Shared.Helpers;

namespace MinimapIcons.IconsBuilder.Icons;

public class IngameItemReplacerIcon : BaseIcon
{
    public IngameItemReplacerIcon(Entity entity, IconsBuilderSettings settings, MapIconsIndex mapIconsIndex)
        : base(entity)
    {
        Show = () => !entity.IsValid;

        var iconSizeMultiplier = RemoteMemoryObject.pTheGame.Files.MinimapIcons.EntriesList.ElementAtOrDefault((int)mapIconsIndex)?.LargeMinimapSize ?? 1;
        MainTexture = new HudTexture("Icons.png")
        {
            UV = SpriteHelper.GetUV(mapIconsIndex),
            Size = RemoteMemoryObject.pTheGame.IngameState.IngameUi.Map.LargeMapZoom * RemoteMemoryObject.pTheGame.IngameState.Camera.Height * iconSizeMultiplier / 64,
        };
    }
}

public class IngameIconReplacerIcon : BaseIcon
{
    private bool _isHidden;
    private int _transitionableFlag1;
    private bool _shrineIsAvailable;
    private bool _isOpened;
    private bool _isIgnoreHidden;

    public IngameIconReplacerIcon(Entity entity, IconsBuilderSettings settings, MapIconsSettings mapIconsSettings)
        : base(entity)
    {
        _isHidden = false;
        _transitionableFlag1 = 1;
        _shrineIsAvailable = true;
        _isOpened = false;

        _isIgnoreHidden = mapIconsSettings.MatchesIgnoreHidden(entity.Path);
        // Keep the original short-circuit/cached-state behavior, without creating
        // four update delegates and a regex predicate on every visibility check.
        Show = () => ShowReplacement(mapIconsSettings);
        var name = entity.GetComponent<MinimapIcon>()?.Name ?? "";
        var iconIndexByName = ExileCore.Shared.Helpers.Extensions.IconIndexByName(name);

        var iconSizeMultiplier = RemoteMemoryObject.pTheGame.Files.MinimapIcons.EntriesList.ElementAtOrDefault((int)iconIndexByName)?.LargeMinimapSize ?? 1;
        MainTexture = new HudTexture("Icons.png")
        {
            UV = SpriteHelper.GetUV(iconIndexByName),
            Size = RemoteMemoryObject.pTheGame.IngameState.IngameUi.Map.LargeMapZoom * RemoteMemoryObject.pTheGame.IngameState.Camera.Height * iconSizeMultiplier / 64,
        };
    }

    private bool ShowReplacement(MapIconsSettings settings)
    {
        if (Entity.IsValid) _isHidden = !_isIgnoreHidden && (Entity.GetComponent<MinimapIcon>()?.IsHide ?? _isHidden);
        if (_isHidden) return false;
        if (Entity.IsValid) _transitionableFlag1 = _isIgnoreHidden ? 1 : Entity.GetComponent<Transitionable>()?.Flag1 ?? 1;
        if (_transitionableFlag1 != 1) return false;
        if (Entity.IsValid) _shrineIsAvailable = Entity.GetComponent<Shrine>()?.IsAvailable ?? _shrineIsAvailable;
        if (!_shrineIsAvailable) return false;
        if (Entity.IsValid) _isOpened = Entity.GetComponent<Chest>()?.IsOpened ?? _isOpened;
        return !_isOpened && (!Entity.IsValid || settings.MatchesAlwaysShown(Entity.Path));
    }
}
