using ExileCore.Shared.Enums;
using ExileCore.Shared.Helpers;

namespace MinimapIcons.IconsBuilder.Icons;

internal sealed class LegionChestTexture : HudTexture
{
    private readonly LegionSettings _settings;
    private MapIconsIndex? _lastIcon;

    internal LegionChestTexture(LegionSettings settings) : base("Icons.png")
    {
        _settings = settings;
        Refresh();
    }

    internal override void Refresh()
    {
        var appearance = _settings.ChestIcon;
        if (_lastIcon != appearance.Icon)
        {
            UV = SpriteHelper.GetUV(appearance.Icon);
            _lastIcon = appearance.Icon;
        }
        Size = appearance.Size.Value;
        Color = appearance.Color.Value.ToSystem();
    }
}
