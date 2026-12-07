using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using ExileCore.PoEMemory.Components;
using ExileCore.PoEMemory.MemoryObjects;
using ExileCore.Shared;
using ExileCore.Shared.Enums;
using ExileCore.Shared.Helpers;
using ExileCore.Shared.Nodes;
using GameOffsets.Native;

namespace MinimapIcons.IconsBuilder.Icons;

internal class DeliriumIcon : BaseIcon
{
    private ToggleNode _textToggle;

    public override string Text
    {
        get => _textToggle?.Value == false ? null : base.Text;
        protected set => base.Text = value;
    }

    public DeliriumIcon(Entity entity, IconsBuilderSettings settings, Dictionary<string, Vector2i> modIcons) : base(entity)
    {
        Update(entity, settings, modIcons);
    }

    public override string ToString()
    {
        return $"{Entity.Metadata} : {Entity.Type} ({Entity.Address}) T: {Text}";
    }

    public void Update(Entity entity, IconsBuilderSettings settings, Dictionary<string, Vector2i> modIcons)
    {
        _textToggle = null;
        Show = () => Entity.IsAlive;

        MainTexture = new HudTexture("Icons.png");

        (MainTexture.Size, Text) = Rarity switch
        {
            MonsterRarity.White => (MainTexture.Size = settings.SizeEntityWhiteIcon, null),
            MonsterRarity.Magic => (MainTexture.Size = settings.SizeEntityMagicIcon, null),
            MonsterRarity.Rare => (MainTexture.Size = settings.SizeEntityRareIcon, null),
            MonsterRarity.Unique => (MainTexture.Size = settings.SizeEntityUniqueIcon, entity.RenderName),
            _ => throw new ArgumentException("Delirium icon rarity corrupted.")
        };

        if (Rarity == MonsterRarity.Unique)
            _textToggle = MonsterLabelPolicy.NameToggle(settings, Rarity, entity.Path);

        if (_HasIngameIcon && entity.GetComponent<MinimapIcon>()?.Name is { } iconName && iconName != "NPC")
            return;

        if (entity.Path.StartsWith("Metadata/Monsters/LeagueAffliction/DoodadDaemons", StringComparison.Ordinal))
        {
            var pathstring = "Metadata/Monsters/LeagueAffliction/DoodadDaemons/DoodadDaemon";
            //proximity spawning volatile ->bad
            if (entity.Path.StartsWith(pathstring + "BloodBag", StringComparison.Ordinal))
            {
                MainTexture.UV = SpriteHelper.GetUV(MapIconsIndex.RedFlag);
                _textToggle = settings.DeliriumText;
                Text = "Avoid";
            }
            else if (entity.Path.StartsWith(pathstring + "EggFodder", StringComparison.Ordinal))
            {
                MainTexture.UV = SpriteHelper.GetUV(MapIconsIndex.NPC);
            }
            else if (entity.Path.StartsWith(pathstring + "GlobSpawn", StringComparison.Ordinal))
            {
                MainTexture.UV = SpriteHelper.GetUV(MapIconsIndex.MyPlayer);
            }
            else
            {
                Show = () => false;
                MainTexture.UV = SpriteHelper.GetUV(MapIconsIndex.QuestObject);
                return;
            }

            MainTexture.Size = settings.DeliriumMonsterIconSize;
            Hidden = () => false;

            Priority = IconPriority.Medium;
            return;
        }

        if (!entity.IsHostile)
        {
            if (!_HasIngameIcon)
            {
                MainTexture.UV = SpriteHelper.GetUV(MapIconsIndex.LootFilterSmallGreenCircle);
                Priority = IconPriority.Low;
                Show = () => !settings.HideMinions && entity.IsAlive;
            }

            //Spirits icon
        }
        else if (Rarity == MonsterRarity.Unique && entity.Path.Contains("Metadata/Monsters/Spirit/"))
            MainTexture.UV = SpriteHelper.GetUV(MapIconsIndex.LootFilterLargeGreenHexagon);
        else
        {
            string modName = null;

            if (entity.TryGetComponent<ObjectMagicProperties>(out var objectMagicProperties))
            {
                var mods = objectMagicProperties.Mods;

                if (mods != null)
                {
                    if (mods.Contains("MonsterConvertsOnDeath_")) Show = () => entity.IsAlive && entity.IsHostile;

                    modName = mods.FirstOrDefault(modIcons.ContainsKey);
                }
            }

            if (modName != null)
            {
                MainTexture = new HudTexture("sprites.png")
                {
                    UV = SpriteHelper.GetUV(modIcons[modName], new Vector2i(7, 8))
                };
                Priority = IconPriority.VeryHigh;
            }
            else
            {
                MainTexture = new MonsterRarityTexture(settings, Rarity);
            }
        }
    }
}
