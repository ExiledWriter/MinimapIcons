using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using ExileCore.PoEMemory.Components;
using ExileCore.PoEMemory.MemoryObjects;
using ExileCore.Shared.Enums;
using ExileCore.Shared.Helpers;
using ExileCore.Shared.Nodes;
using GameOffsets.Native;

namespace MinimapIcons.IconsBuilder.Icons;

public class MonsterIcon : BaseIcon
{
    private ToggleNode _nameToggle;

    public override string Text
    {
        get => _nameToggle?.Value == false ? null : base.Text;
        protected set => base.Text = value;
    }

    public MonsterIcon(Entity entity, IconsBuilderSettings settings, Dictionary<string, Vector2i> modIcons)
        : base(entity)
    {
        Update(entity, settings, modIcons);
    }

    public void Update(Entity entity, IconsBuilderSettings settings, Dictionary<string, Vector2i> modIcons)
    {
        Text = null;
        _nameToggle = null;
        Show = () => entity.IsAlive;
        if (entity.IsHidden && settings.HideBurriedMonsters ||
            entity.IsHidden && settings.HideBuriedBreachMonsters && entity.Path.StartsWith("Metadata/Monsters/Breach/", StringComparison.Ordinal))
        {
            Show = () => !entity.IsHidden && entity.IsAlive;
        }

        if (!_HasIngameIcon) MainTexture = new HudTexture("Icons.png");

        MainTexture.Size = Rarity switch
        {
            MonsterRarity.White => settings.SizeEntityWhiteIcon,
            MonsterRarity.Magic => settings.SizeEntityMagicIcon,
            MonsterRarity.Rare => settings.SizeEntityRareIcon,
            MonsterRarity.Unique => settings.SizeEntityUniqueIcon,
            _ => throw new ArgumentException($"{nameof(MonsterIcon)} wrong rarity for {entity.Path}. Dump: {entity.GetComponent<ObjectMagicProperties>()?.DumpObject()}")
        };

        var isMonsterWithIcon = settings.MatchesMonsterIcon(entity.Path);
        if (isMonsterWithIcon && IngameIconIndex == MapIconsIndex.BlightMonster)
        {
            MainTexture.Size *= 2;
        }

        if (_HasIngameIcon && 
            entity.TryGetComponent<MinimapIcon>(out var mI) && 
            mI.Name != "NPC" &&
            !isMonsterWithIcon)
            return;
        if (!entity.IsHostile)
        {
            if (!_HasIngameIcon)
            {
                MainTexture.UV = SpriteHelper.GetUV(MapIconsIndex.LootFilterSmallGreenCircle);
                Priority = IconPriority.Low;
                Show = () => !settings.HideMinions && entity.IsAlive;
            }
        }
        else if (Rarity == MonsterRarity.Unique && entity.Path.Contains("Metadata/Monsters/Spirit/"))
            MainTexture.UV = SpriteHelper.GetUV(MapIconsIndex.LootFilterLargeGreenHexagon);
        else
        {
            string modName = null;
            var objectMagicProperties = entity.GetComponent<ObjectMagicProperties>();
            var mods = objectMagicProperties?.Mods;

            if (mods != null)
            {
                if (mods.Contains("MonsterConvertsOnDeath_")) Show = () => entity.IsAlive && entity.IsHostile;

                modName = mods.FirstOrDefault(modIcons.ContainsKey);
            }

            if (settings.HighlightEldritchMonsters &&
                (entity.Path.StartsWith("Metadata/Monsters/AtlasInvaders/BlackStarMonsters/", StringComparison.Ordinal) ||
                 entity.Path.StartsWith("Metadata/Monsters/AtlasInvaders/CleansingMonsters/", StringComparison.Ordinal)||
                 entity.Path.StartsWith("Metadata/Monsters/AtlasInvaders/DoomMonsters/", StringComparison.Ordinal)))
            {
                BorderColor = settings.EldritchMonstersColor.Value.ToSystem();
            }

            if (modName != null)
            {
                MainTexture = new HudTexture("sprites.png");
                MainTexture.UV = SpriteHelper.GetUV(modIcons[modName], new Vector2i(7, 8));
                Priority = IconPriority.VeryHigh;
            }
            else
            { 
                var oldShow = Show;
                _nameToggle = MonsterLabelPolicy.NameToggle(settings, Rarity, entity.Path);
                Text = RenderName?.Split(',').FirstOrDefault();
                switch (Rarity)
                {
                    case MonsterRarity.White:
                        if (!isMonsterWithIcon)
                            MainTexture = new MonsterRarityTexture(settings, Rarity);
                        Show = () => oldShow() && settings.ShowNormalMonsters;
                        break;
                    case MonsterRarity.Magic:
                        if (!isMonsterWithIcon)
                            MainTexture = new MonsterRarityTexture(settings, Rarity);
                        Show = () => oldShow() && settings.ShowMagicMonsters;
                        break;
                    case MonsterRarity.Rare:
                        if (!isMonsterWithIcon)
                            MainTexture = new MonsterRarityTexture(settings, Rarity);
                        break;
                    case MonsterRarity.Unique:
                        if (!isMonsterWithIcon)
                            MainTexture = new MonsterRarityTexture(settings, Rarity);
                        else
                            MainTexture.Color = Color.DarkOrange;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(
                            $"Rarity wrong was is {Rarity}. {objectMagicProperties?.DumpObject()}");
                }
            }
        }
    }
}
