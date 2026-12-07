using System;
using System.Linq;
using System.Numerics;
using ExileCore.Shared.Nodes;
using MinimapIcons.IconsBuilder;
using Color = SharpDX.Color;

namespace MinimapIcons;

public partial class MinimapIcons
{
    private string _menuSearch = "";
    private bool _menuDirty;
    private long _menuSaveAt;
    private string _menuSaveStatus = "";

    public override void DrawSettings()
    {
        ImGui.PushID("MinimapIconsSettings");
        try
        {
            var enabled = Settings.Enable.Value;
            if (ImGui.Checkbox("Enable MinimapIcons", ref enabled)) { Settings.Enable.Value = enabled; MenuChanged(); }
            DrawToggleShortcut(Settings.Enable);
            ImGui.SameLine();
            if (ImGui.Button("Rebuild icons")) Settings.IconsBuilderSettings.ResetIcons.OnPressed?.Invoke();
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Re-evaluate custom rules and existing entities. Standard appearance and visibility controls update live.");
            ImGui.SameLine();
            if (ImGui.Button("Save")) { _menuDirty = true; SaveMenuSettings(); }

            ImGui.SetNextItemWidth(-1);
            ImGui.InputTextWithHint("##search", "Search all settings...", ref _menuSearch, 160);
            ImGui.Spacing();
            if (!string.IsNullOrWhiteSpace(_menuSearch))
            {
                var found = false;
                foreach (var section in SettingsMenuLayout.Sections) found |= DrawMenuSection(section, true);
                if (!found) ImGui.TextDisabled("No settings match your search.");
            }
            else if (ImGui.BeginTabBar("##tabs", ImGuiTabBarFlags.FittingPolicyScroll))
            {
                try
                {
                    foreach (var tab in SettingsMenuLayout.Tabs)
                    {
                        if (!ImGui.BeginTabItem(tab)) continue;
                        try
                        {
                            ImGui.Spacing();
                            foreach (var section in SettingsMenuLayout.Sections.Where(section => section.Tab == tab))
                                DrawMenuSection(section, false);
                        }
                        finally { ImGui.EndTabItem(); }
                    }
                }
                finally { ImGui.EndTabBar(); }
            }

            if (Settings.PatternError is { } error) WrappedText("Invalid regex entry skipped: " + error);
            if (Settings.ShowPerformanceStats)
            {
                ImGui.Separator();
                ImGui.TextUnformatted($"Tick {_lastTickMs:F2} ms  |  List {_lastListBuildMs:F2} ms  |  Render {_lastRenderMs:F2} ms");
                ImGui.TextUnformatted($"Drawn {_lastDrawn}  |  Terrain reads {_lastTerrainReads}  |  Reused {_lastTerrainHits}");
            }
            ImGui.Spacing();
            ImGui.TextDisabled("Changes save automatically. Right-click a switch to assign a shortcut.");
            if (_menuSaveStatus.Length > 0) WrappedText(_menuSaveStatus);
            if (_menuDirty && Environment.TickCount64 >= _menuSaveAt && !ImGui.IsAnyItemActive()) SaveMenuSettings();
        }
        finally { ImGui.PopID(); }
    }

    private bool DrawMenuSection(MenuSection section, bool searching)
    {
        var context = section.Tab + " " + section.Title + " " + section.Help;
        var fields = section.Fields.Where(field => !searching || SettingsMenuLayout.Matches(_menuSearch,
            context + " " + field.Label + " " + field.Help + " " + field.Path)).ToArray();
        if (fields.Length == 0) return false;
        ImGui.PushID(section.Tab + "/" + section.Title);
        try
        {
            if (searching) ImGui.SeparatorText(section.Tab + " / " + section.Title);
            else if (!ImGui.CollapsingHeader(section.Title, section.Open ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None)) return true;
            if (section.Help.Length > 0) ImGui.TextWrapped(section.Help);
            var controls = fields.Select(field => (Field: field, Node: SettingsMenuLayout.Resolve(Settings, field.Path))).ToArray();
            var rows = controls.Where(control => !IsCollection(control.Node)).ToArray();
            ImGui.PushStyleVar(ImGuiStyleVar.CellPadding, new Vector2(7, 5));
            try
            {
                if (rows.Length > 0 && ImGui.BeginTable("##fields", 2, ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.RowBg))
                {
                    try
                    {
                        ImGui.TableSetupColumn("Setting", ImGuiTableColumnFlags.WidthStretch, 1.1f);
                        ImGui.TableSetupColumn("Value", ImGuiTableColumnFlags.WidthStretch, 1f);
                        foreach (var (field, node) in rows)
                        {
                            ImGui.PushID(field.Path);
                            try
                            {
                                RowLabel(field.Label, field.Help);
                                ImGui.BeginDisabled(!SettingsMenuLayout.Enabled(Settings, field));
                                try
                                {
                                    if (DrawSettingControl(node)) MenuChanged();
                                }
                                finally { ImGui.EndDisabled(); }
                            }
                            finally { ImGui.PopID(); }
                        }
                    }
                    finally { ImGui.EndTable(); }
                }
            }
            finally { ImGui.PopStyleVar(); }
            // Lists and rule editors use the whole panel, not half a table row.
            foreach (var (field, node) in controls.Where(control => IsCollection(control.Node)))
            {
                ImGui.PushID(field.Path);
                try
                {
                    ImGui.SeparatorText(field.Label);
                    if (field.Help.Length > 0) ImGui.TextWrapped(field.Help);
                    if (DrawSettingControl(node)) MenuChanged();
                }
                finally { ImGui.PopID(); }
            }
            return true;
        }
        finally { ImGui.PopID(); }
    }

    private static bool IsCollection(object node) => node is ContentNode<TextNode> or ContentNode<CustomIconSettings>;

    private static void WrappedText(string text)
    {
        ImGui.PushTextWrapPos(0);
        try { ImGui.TextUnformatted(text); }
        finally { ImGui.PopTextWrapPos(); }
    }

    private static void RowLabel(string label, string help = "")
    {
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(label);
        if (help.Length > 0 && ImGui.IsItemHovered()) ImGui.SetTooltip(help);
        ImGui.TableNextColumn();
        ImGui.SetNextItemWidth(-1);
    }

    private bool DrawSettingControl(object node)
    {
        switch (node)
        {
            case ToggleNode toggle:
                var enabled = toggle.Value;
                var changed = ImGui.Checkbox("##value", ref enabled);
                if (changed) toggle.Value = enabled;
                DrawToggleShortcut(toggle);
                ImGui.SameLine(); ImGui.TextUnformatted(enabled ? "On" : "Off");
                return changed;
            case RangeNode<int> integer:
                var number = integer.Value;
                if (!ImGui.DragInt("##value", ref number, 1, integer.Min, integer.Max, "%d", ImGuiSliderFlags.AlwaysClamp)) return false;
                integer.Value = number;
                return true;
            case RangeNode<float> floating:
                var real = floating.Value;
                if (!ImGui.DragFloat("##value", ref real, 0.1f, floating.Min, floating.Max, "%.1f", ImGuiSliderFlags.AlwaysClamp)) return false;
                floating.Value = float.IsFinite(real) ? Math.Clamp(real, floating.Min, floating.Max) : floating.Min;
                return true;
            case ColorNode color:
                var current = color.Value;
                var rgba = new Vector4(current.R / 255f, current.G / 255f, current.B / 255f, current.A / 255f);
                if (!ImGui.ColorEdit4("##value", ref rgba, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.AlphaPreviewHalf | ImGuiColorEditFlags.AlphaBar)) return false;
                color.Value = new Color(rgba.X, rgba.Y, rgba.Z, rgba.W);
                return true;
            case TextNode text:
                var value = text.Value ?? "";
                if (!ImGui.InputText("##value", ref value, 1024)) return false;
                text.Value = value;
                return true;
            case MonsterIconSettings appearance:
                var before = appearance.Icon;
                appearance.IconNode.Render();
                ImGui.SameLine(); ImGui.TextUnformatted(appearance.Icon.ToString());
                return before != appearance.Icon;
            case CustomIconSettings custom:
                var previous = custom.Icon;
                custom.IconNode.Render();
                return previous != custom.Icon;
            case ContentNode<TextNode> patterns:
                return DrawRegexList(patterns);
            case ContentNode<CustomIconSettings> rules:
                return DrawCustomRules(rules);
            default:
                throw new ArgumentException("Missing settings editor for " + node.GetType().Name);
        }
    }

    private void DrawToggleShortcut(ToggleNode node)
    {
        if (!ImGui.BeginPopupContextItem("##shortcut")) return;
        try
        {
            ImGui.TextUnformatted("Toggle shortcut");
            if (node.AttachedHotkey.DrawPickerButton("##key")) MenuChanged();
        }
        finally { ImGui.EndPopup(); }
    }

    private static bool DrawRegexList(ContentNode<TextNode> patterns)
    {
        var changed = false;
        for (var i = 0; i < patterns.Content.Count; i++)
        {
            ImGui.PushID(i);
            var pattern = patterns.Content[i].Value ?? "";
            ImGui.SetNextItemWidth(Math.Max(60, ImGui.GetContentRegionAvail().X - 35));
            if (ImGui.InputText("##pattern", ref pattern, 1024)) { patterns.Content[i].Value = pattern; changed = true; }
            ImGui.SameLine();
            var remove = ImGui.SmallButton("x");
            ImGui.PopID();
            if (remove) { patterns.Remove(patterns.Content[i]); changed = true; break; }
        }
        if (ImGui.SmallButton("Add pattern")) { patterns.Content.Add(new TextNode("^$")); changed = true; }
        return changed;
    }

    private bool DrawCustomRules(ContentNode<CustomIconSettings> rules)
    {
        var changed = false;
        for (var i = 0; i < rules.Content.Count; i++)
        {
            var rule = rules.Content[i];
            ImGui.PushID(i);
            try
            {
                if (!ImGui.TreeNodeEx($"{i + 1}. {rule.MetadataRegex.Value}###rule")) continue;
                try
                {
                    if (ImGui.SmallButton("Remove")) { rules.Remove(rule); changed = true; break; }
                    if (i > 0)
                    {
                        ImGui.SameLine();
                        if (ImGui.SmallButton("Move up"))
                        { (rules.Content[i - 1], rules.Content[i]) = (rule, rules.Content[i - 1]); changed = true; break; }
                    }
                    if (i + 1 < rules.Content.Count)
                    {
                        ImGui.SameLine();
                        if (ImGui.SmallButton("Move down"))
                        { (rules.Content[i + 1], rules.Content[i]) = (rule, rules.Content[i + 1]); changed = true; break; }
                    }
                    if (!ImGui.BeginTable("##ruleFields", 2, ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.RowBg)) continue;
                    try
                    {
                        (string Label, object Node)[] fields =
                        [
                            ("Metadata pattern", rule.MetadataRegex), ("Icon", rule), ("Color and opacity", rule.Tint),
                            ("Size", rule.Size), ("Only show alive", rule.OnlyShowAlive), ("Only show unopened", rule.OnlyShowNotOpened),
                            ("Only show non-hidden game icons", rule.OnlyShowNonHiddenIcons),
                            ("Disable hidden highlight", rule.DisableDrawingHiddenIcon),
                            ("Label", rule.DisplayString), ("Label color", rule.TextColor)
                        ];
                        foreach (var (label, control) in fields)
                        {
                            ImGui.PushID(label);
                            try { RowLabel(label); changed |= DrawSettingControl(control); }
                            finally { ImGui.PopID(); }
                        }
                    }
                    finally { ImGui.EndTable(); }
                }
                finally { ImGui.TreePop(); }
            }
            finally { ImGui.PopID(); }
        }
        if (ImGui.SmallButton("Add custom rule")) { rules.Content.Add(new CustomIconSettings()); changed = true; }
        return changed;
    }

    private void MenuChanged()
    {
        _menuDirty = true;
        _menuSaveAt = Environment.TickCount64 + 600;
        _menuSaveStatus = "";
    }

    private void SaveMenuSettings()
    {
        if (!_menuDirty) return;
        try { _SaveSettings(); _menuDirty = false; _menuSaveStatus = "Settings saved."; }
        catch (Exception exception)
        {
            _menuDirty = true;
            _menuSaveAt = Environment.TickCount64 + 5000;
            _menuSaveStatus = "Could not save settings: " + exception.Message;
        }
    }

    public override void OnSaveSettings() { _menuDirty = false; base.OnSaveSettings(); }
    public override void OnClose() { SaveMenuSettings(); base.OnClose(); }
}
