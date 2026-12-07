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

public class LegionIcon : BaseIcon
{
    private ToggleNode _textToggle;

    public override string Text
    {
        get => _textToggle?.Value == false ? null : base.Text;
        protected set => base.Text = value;
    }

    public LegionIcon(Entity entity, IconsBuilderSettings settings, Dictionary<string, Vector2i> modIcons) :
        base(entity)
    {
        Update(entity, settings, modIcons);
    }

    public override string ToString()
    {
        return $"{Entity.Metadata} : {Entity.Type} ({Entity.Address}) T: {Text}";
    }

    public void Update(Entity entity, IconsBuilderSettings settings, Dictionary<string, Vector2i> modIcons)
    {
        Text = null;
        _textToggle = null;
        // Any positive temporary HP is eligible during the timer; real HP is
        // restored for combat. Phase filtering is shared by all icon types.
        Show = () => Entity.IsValid ? Entity.GetComponent<Life>()?.CurHP > 0 : Entity.IsAlive;
        MainTexture = new HudTexture("Icons.png");

        MainTexture.Size = Rarity switch
        {
            MonsterRarity.White => MainTexture.Size = settings.SizeEntityWhiteIcon,
            MonsterRarity.Magic => MainTexture.Size = settings.SizeEntityMagicIcon,
            MonsterRarity.Rare => MainTexture.Size = settings.SizeEntityRareIcon,
            MonsterRarity.Unique => MainTexture.Size = settings.SizeEntityUniqueIcon,
            _ => throw new ArgumentException("Legion icon rarity corrupted.")
        };

        var isChest = LegionChestPolicy.IsMonsterChest(entity.Path);
        if (isChest || Rarity == MonsterRarity.Unique)
        {
            if (isChest)
                MainTexture = new LegionChestTexture(settings.LegionSettings);
            else
                MainTexture = new MonsterRarityTexture(settings, Rarity);
            Hidden = () => false;
            _textToggle = isChest ? settings.LegionSettings.ShowChestNames : settings.LegionSettings.ShowUniqueMonsterNames;
            Text = entity.RenderName;

            Show = () =>
            {
                if (isChest && !settings.LegionSettings.ShowChestIcons) return false;
                if (Entity.IsValid)
                    return Entity.GetComponent<Life>()?.CurHP > 0;

                return Entity.IsAlive;
            };
        }
        else
        {
            MainTexture = new MonsterRarityTexture(settings, Rarity);

            if (entity.TryGetComponent<ObjectMagicProperties>(out var objectMagicProperties) && objectMagicProperties.Mods is { } mods)
            {
                if (mods.Contains("MonsterConvertsOnDeath_")) Show = () => entity.IsValid && entity.IsAlive && entity.IsHostile;

                var modName = mods.FirstOrDefault(modIcons.ContainsKey);

                if (modName != null)
                {
                    MainTexture = new HudTexture("sprites.png")
                    {
                        UV = SpriteHelper.GetUV(modIcons[modName], new Vector2i(7, 8))
                    };
                    Priority = IconPriority.VeryHigh;
                }
            }

            var statDictionary = Entity.Stats;

            if (statDictionary == null)
            {
                return;
            }

            // stats are broken for legion monsters (3.11) therefore the further code will most likely not be hit

            if (statDictionary.Count == 0)
            {
                statDictionary = entity.GetComponentFromMemory<Stats>()?.StatDictionary ?? statDictionary;
            }

            if (statDictionary.TryGetValue(GameStat.MonsterMinimapIcon, out var indexMinimapIcon))
            {
                var name = (MapIconsIndex) indexMinimapIcon;
                _textToggle = settings.LegionSettings.ShowMonsterRewards;
                Text = name.ToString().Replace("Legion", "");
                Priority = IconPriority.Critical;

            }
        }
    }
}
