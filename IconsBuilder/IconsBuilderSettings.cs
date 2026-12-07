using ExileCore;
using ExileCore.Shared.Attributes;
using ExileCore.Shared.Enums;
using ExileCore.Shared.Helpers;
using ExileCore.Shared.Nodes;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using SharpDX;
using Vector2 = System.Numerics.Vector2;

namespace MinimapIcons.IconsBuilder;

[Submenu]
public class IconsBuilderSettings
{
    private readonly RegexListMatcher _monsterIconMatcher = new();
    internal void RefreshMatchers() => _monsterIconMatcher.Update(MonstersWithIcons.Content, static node => node.Value);
    internal void ClearMatches() => _monsterIconMatcher.ClearMatches();
    internal bool MatchesMonsterIcon(string path) => _monsterIconMatcher.Matches(path);
    internal string PatternError => _monsterIconMatcher.Error;
    public RangeNode<int> RunEveryXTicks { get; set; } = new RangeNode<int>(10, 1, 20);

    [Menu("Debug information about entities")]
    public ToggleNode LogDebugInformation { get; set; } = new ToggleNode(false);

    public ToggleNode HidePlayers { get; set; } = new ToggleNode(false);
    public ToggleNode HideMinions { get; set; } = new ToggleNode(false);
    [Menu("Delirium hazard warning text", "Show the 'Avoid' warning on Delirium BloodBag hazards. Hazard names have their own toggle under Monster Rarity Names.")]
    public ToggleNode DeliriumText { get; set; } = new ToggleNode(false);
    public ToggleNode HideBurriedMonsters { get; set; } = new ToggleNode(false);
    public ToggleNode HideBuriedBreachMonsters { get; set; } = new ToggleNode(false);
    public MonsterNameSettings MonsterRarityNames { get; set; } = new MonsterNameSettings();
    public ToggleNode UseReplacementsForGameIconsWhenOutOfRange { get; set; } = new ToggleNode(true);
    public ToggleNode UseReplacementsForItemIconsWhenOutOfRange { get; set; } = new ToggleNode(true);
    public ToggleNode HighlightEldritchMonsters { get; set; } = new ToggleNode(true);
    public ColorNode EldritchMonstersColor { get; set; } = new ColorNode(Color.Cyan);

    public LegionSettings LegionSettings { get; set; } = new LegionSettings();

    public RangeNode<int> PlayerIconSize { get; set; } = new RangeNode<int>(13, 1, 50);
    public ToggleNode ShowPlayerNames { get; set; } = new ToggleNode(true);

    [Menu("NPC icon size")]
    public RangeNode<int> SizeNpcIcon { get; set; } = new RangeNode<int>(10, 1, 50);

    [Menu("Normal monster icon size")]
    public RangeNode<int> SizeEntityWhiteIcon { get; set; } = new RangeNode<int>(10, 1, 50);

    [Menu("Normal monster icon", "Choose the standard normal monster marker. Custom rules, game icons, and mod alerts retain priority. Use white icons for unrestricted tint colors.")]
    public NormalMonsterIconSettings NormalMonsterIcon { get; set; } = new();

    [Menu("Magic monster icon size")]
    public RangeNode<int> SizeEntityMagicIcon { get; set; } = new RangeNode<int>(10, 1, 50);

    [Menu("Magic monster icon", "Choose the standard magic monster marker. Custom rules, game icons, and mod alerts retain priority. Use white icons for unrestricted tint colors.")]
    public MagicMonsterIconSettings MagicMonsterIcon { get; set; } = new();

    [Menu("Rare monster icon size")]
    public RangeNode<int> SizeEntityRareIcon { get; set; } = new RangeNode<int>(10, 1, 50);

    [Menu("Rare monster icon", "Choose the standard rare monster marker. Custom rules, game icons, and mod alerts retain priority. Use white icons for unrestricted tint colors.")]
    public RareMonsterIconSettings RareMonsterIcon { get; set; } = new();

    [Menu("Unique monster icon size")]
    public RangeNode<int> SizeEntityUniqueIcon { get; set; } = new RangeNode<int>(10, 1, 50);

    [Menu("Unique monster icon", "Choose the standard unique monster marker, including Legion uniques. Custom rules, game icons, mod alerts, and special spirit markers retain priority. Use white icons for unrestricted tint colors.")]
    public UniqueMonsterIconSettings UniqueMonsterIcon { get; set; } = new();

    [Menu("Delirium monster icon size")]
    public RangeNode<int> DeliriumMonsterIconSize { get; set; } = new RangeNode<int>(10, 1, 50);

    [Menu("Breach chest icon size")]
    public RangeNode<int> SizeBreachChestIcon { get; set; } = new RangeNode<int>(10, 1, 50);

    [Menu("Deepwater chest icon size")]
    public RangeNode<int> SizeDeepwaterChestIcon { get; set; } = new RangeNode<int>(20, 1, 50);

    [Menu("Heist chest icon size")]
    public RangeNode<int> SizeHeistChestIcon { get; set; } = new RangeNode<int>(30, 1, 50);

    public RangeNode<int> ExpeditionChestIconSize { get; set; } = new RangeNode<int>(30, 1, 50);
    public RangeNode<int> SanctumChestIconSize { get; set; } = new RangeNode<int>(30, 1, 50);
    public RangeNode<int> SanctumGoldIconSize { get; set; } = new RangeNode<int>(30, 1, 50);

    [Menu("Chest icon size")]
    public RangeNode<int> SizeChestIcon { get; set; } = new RangeNode<int>(10, 1, 50);

    [Menu("Show small chests")]
    public ToggleNode ShowSmallChest { get; set; } = new ToggleNode(false);

    [Menu("Size small chests icon")]
    public RangeNode<int> SizeSmallChestIcon { get; set; } = new RangeNode<int>(10, 1, 50);

    [Menu("Misc icon size")]
    public RangeNode<int> SizeMiscIcon { get; set; } = new RangeNode<int>(10, 1, 50);
    public RangeNode<int> MiscIngameIconSize { get; set; } = new RangeNode<int>(16, 1, 50);

    [Menu("Shrine icon size")]
    public RangeNode<int> SizeShrineIcon { get; set; } = new RangeNode<int>(10, 1, 50);

    public ToggleNode ShowNormalMonsters { get; set; } = new ToggleNode(true);
    public ToggleNode ShowMagicMonsters { get; set; } = new ToggleNode(true);

    [ConditionalDisplay(nameof(DisplayShowSleepingEntities))]
    public ToggleNode ShowSleepingEntities { get; set; } = new ToggleNode(false);

    public bool DisplayShowSleepingEntities => Core.Current?.GameController?.Settings?.CoreSettings?.DebugSettings?.CollectSleepingEntities?.Value == true;

    [JsonIgnore]
    public ButtonNode ResetIcons { get; set; } = new();

    [Menu(null, CollapsedByDefault = true)]
    public ContentNode<TextNode> MonstersWithIcons { get; set; } =
        new ContentNode<TextNode>()
        {
            Content =
            [
            ],
            EnableControls = true,
            ItemFactory = () => new TextNode(""),
            UseFlatItems = true,
        };

    public ContentNode<CustomIconSettings> CustomIcons { get; set; } = new ContentNode<CustomIconSettings> { ItemFactory = () => new CustomIconSettings(), };
}

[Submenu]
public class NormalMonsterIconSettings() : MonsterIconSettings("Normal monster icon", SharpDX.Color.Red);

[Submenu]
public class MagicMonsterIconSettings() : MonsterIconSettings("Magic monster icon", SharpDX.Color.Blue);

[Submenu]
public class RareMonsterIconSettings() : MonsterIconSettings("Rare monster icon", SharpDX.Color.Yellow);

[Submenu]
public class UniqueMonsterIconSettings : MonsterIconSettings
{
    public UniqueMonsterIconSettings() : base("Unique monster icon", SharpDX.Color.DarkOrange)
    {
        Icon = MapIconsIndex.LootFilterLargeWhiteHexagon;
    }
}

[Submenu]
public class LegionChestIconSettings : MonsterIconSettings
{
    public LegionChestIconSettings() : base("Legion chest icon", SharpDX.Color.LimeGreen)
    {
        Icon = MapIconsIndex.LootFilterLargeWhiteSquare;
    }

    public RangeNode<int> Size { get; set; } = new(10, 1, 50);
}

[Submenu]
public abstract class MonsterIconSettings
{
    // A white sprite allows the color picker to set any color instead of multiplying
    // the tint by the pixels of a pre-colored sprite.
    [JsonConverter(typeof(StringEnumConverter))]
    public MapIconsIndex Icon = MapIconsIndex.LootFilterLargeWhiteCircle;

    public ColorNode Color { get; set; }

    protected MonsterIconSettings(string label, SharpDX.Color color)
    {
        Color = new(color);
        IconNode = new PickerNode(this, label);
    }

    [Menu("Icon")]
    [JsonIgnore]
    public PickerNode IconNode { get; set; }

    [Submenu(RenderMethod = nameof(Render))]
    public class PickerNode(MonsterIconSettings settings, string label)
    {
        private string _filter = "";
        private bool _shown;

        public void Render()
        {
            if (ImGuiHelpers.IconButton("##" + label, Vector2.One * 20, settings.Icon, settings.Color.Value.ToImguiVec4()))
                _shown = true;

            if (_shown && ImGuiHelpers.IconPickerWindow(label, ref settings.Icon, settings.Color.Value.ToImguiVec4(), ref _filter))
                _shown = false;
        }
    }
}

[Submenu(CollapsedByDefault = false)]
public class LegionSettings
{
    [Menu("Show chest icons", "Draw plugin icons and labels for Legion monster chests and reward chests. Updates existing and cached icons immediately.")]
    public ToggleNode ShowChestIcons { get; set; } = new(true);

    [Menu("Chest icon", "Choose the Legion chest icon, color/opacity, and size. Custom metadata icons retain their appearance; Show Chest Icons also controls their visibility.")]
    public LegionChestIconSettings ChestIcon { get; set; } = new();

    [Menu(null, "Disabling this means legion monsters are treated as any other monster")]
    public ToggleNode ProcessSeparately { get; set; } = new ToggleNode(true);
    [Menu("Hide inactive legion icons", "Hide Legion monster icons and labels before activation, while the monsters cannot be damaged. Reward chests are unaffected.")]
    public ToggleNode HideInactiveLegionIcons { get; set; } = new ToggleNode(false);
    [Menu("Hide broken-out monsters", "Hide Legion monster icons and labels while their temporary HP is zero during the timer. Icons return when the monsters enter combat. Reward chests are unaffected.")]
    public ToggleNode HideBrokenOutMonsters { get; set; } = new ToggleNode(false);
    public ToggleNode ShowUniqueMonsterNames { get; set; } = new ToggleNode(true);
    [Menu(null, "Show Legion chest labels. Reward labels also require Show Monster Rewards.")]
    public ToggleNode ShowChestNames { get; set; } = new ToggleNode(true);
    [Menu(null, "Show reward text on Legion monsters and reward chests. Updates existing icons immediately.")]
    public ToggleNode ShowMonsterRewards { get; set; } = new ToggleNode(true);
}


[Submenu(CollapsedByDefault = false)]
public class MonsterNameSettings
{
    public ToggleNode ShowNormalNames { get; set; } = new ToggleNode(false);
    public ToggleNode ShowMagicNames { get; set; } = new ToggleNode(false);
    public ToggleNode ShowRareNames { get; set; } = new ToggleNode(false);
    public ToggleNode ShowUniqueNames { get; set; } = new ToggleNode(true);
    [Menu("Show Hazard Names", "Show names for known volatile-core and Delirium hazard families, independently of monster rarity names. Does not hide icons or change the Delirium 'Avoid' warning.")]
    public ToggleNode ShowHazardNames { get; set; } = new ToggleNode(true);
}

[Submenu]
public class CustomIconSettings
{
    public TextNode MetadataRegex { get; set; } = new("^$");
    public ColorNode Tint { get; set; } = new(Color.White);
    public RangeNode<float> Size { get; set; } = new(5, 1, 60);
    public ToggleNode OnlyShowAlive { get; set; } = new(false);
    public ToggleNode OnlyShowNotOpened { get; set; } = new(false);
    public ToggleNode OnlyShowNonHiddenIcons { get; set; } = new(false);
    public ToggleNode DisableDrawingHiddenIcon { get; set; } = new(false);
    public TextNode DisplayString { get; set; } = new("");
    public ColorNode TextColor { get; set; } = new(Color.White);

    [JsonConverter(typeof(StringEnumConverter))]
    public MapIconsIndex Icon;

    public CustomIconSettings()
    {
        IconNode = new PickerNode(this);
    }

    [Menu("Color")]
    [JsonIgnore]
    public PickerNode IconNode { get; set; }

    [Submenu(RenderMethod = nameof(Render))]
    public class PickerNode(CustomIconSettings customIconSettings)
    {
        private string _filter = "";
        private bool _shown = false;

        public void Render()
        {
            if (ImGuiHelpers.IconButton("##icon", Vector2.One * 15, customIconSettings.Icon, customIconSettings.Tint.Value.ToImguiVec4()))
            {
                _shown = true;
            }

            if (_shown)
            {
                if (ImGuiHelpers.IconPickerWindow(customIconSettings.MetadataRegex, ref customIconSettings.Icon, customIconSettings.Tint.Value.ToImguiVec4(), ref _filter))
                {
                    _shown = false;
                }
            }
        }
    }
}
