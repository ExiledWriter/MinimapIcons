using System;
using ExileCore.Shared.Enums;
using ExileCore.Shared.Helpers;

namespace MinimapIcons.IconsBuilder.Icons;

// Standard rarity markers read live settings, including icons already cached on
// the map. Specialized markers retain their own textures, sizes, and colors.
internal sealed class MonsterRarityTexture : HudTexture
{
    private readonly IconsBuilderSettings _settings;
    private readonly MonsterRarity _rarity;
    private MapIconsIndex? _lastIcon;

    internal MonsterRarityTexture(IconsBuilderSettings settings, MonsterRarity rarity) : base("Icons.png")
    {
        _settings = settings;
        _rarity = rarity;
        Refresh();
    }

    internal override void Refresh()
    {
        var (appearance, size) = _rarity switch
        {
            MonsterRarity.White => ((MonsterIconSettings)_settings.NormalMonsterIcon, _settings.SizeEntityWhiteIcon.Value),
            MonsterRarity.Magic => (_settings.MagicMonsterIcon, _settings.SizeEntityMagicIcon.Value),
            MonsterRarity.Rare => (_settings.RareMonsterIcon, _settings.SizeEntityRareIcon.Value),
            MonsterRarity.Unique => (_settings.UniqueMonsterIcon, _settings.SizeEntityUniqueIcon.Value),
            _ => throw new ArgumentOutOfRangeException(nameof(_rarity), _rarity, "No standard appearance settings for this rarity.")
        };
        if (_lastIcon != appearance.Icon)
        {
            UV = SpriteHelper.GetUV(appearance.Icon);
            _lastIcon = appearance.Icon;
        }

        Size = size;
        Color = appearance.Color.Value.ToSystem();
    }
}
