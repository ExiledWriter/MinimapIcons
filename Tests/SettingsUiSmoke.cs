using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using Hexa.NET.ImGui;
using MinimapIcons;
using MinimapIcons.IconsBuilder;

internal static class SettingsUiSmoke
{
    internal static unsafe void Run(string root)
    {
        root = Path.GetFullPath(root);
        AssemblyLoadContext.Default.Resolving += (_, name) =>
        {
            var path = Path.Combine(root, name.Name + ".dll");
            return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        };
        NativeLibrary.Load(Path.Combine(root, "cimgui.dll"));
        NativeLibrary.SetDllImportResolver(typeof(ImGui).Assembly, (_, _, _) => NativeLibrary.Load(Path.Combine(root, "cimgui.dll")));
        var context = ImGui.CreateContext();
        try
        {
            var io = ImGui.GetIO();
            io.DisplaySize = new Vector2(1600, 1200);
            io.DeltaTime = 1f / 60;
            io.IniFilename = null;
            io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;
            io.Fonts.AddFontDefault();
            var settings = new MapIconsSettings();
            var plugin = new MinimapIcons.MinimapIcons();
            typeof(ExileCore.BaseSettingsPlugin<MapIconsSettings>).GetProperty("_Settings")!.SetValue(plugin, settings);
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var sectionMethod = typeof(MinimapIcons.MinimapIcons).GetMethod("DrawMenuSection", flags)!;
            var rendered = 0;
            void Frame(Action draw)
            {
                ImGui.NewFrame();
                ImGui.SetNextWindowSize(new Vector2(1000, 1100));
                ImGui.Begin("MinimapIcons settings smoke");
                try { draw(); }
                finally { ImGui.End(); }
                ImGui.Render();
                rendered += ImGui.GetDrawData().TotalVtxCount;
            }
            for (var frame = 0; frame < 3; frame++) Frame(plugin.DrawSettings);
            var sections = 0;
            foreach (var section in SettingsMenuLayout.Sections)
            {
                // Native icon previews require the live HUD graphics service.
                // Binding and persistence of these fields are covered by Program.
                if (section.Fields.Any(field => SettingsMenuLayout.Resolve(settings, field.Path) is MonsterIconSettings)) continue;
                Frame(() => sectionMethod.Invoke(plugin, new object[] { section, false }));
                sections++;
            }
            foreach (var search in new[] { "legion phase", "hazard names", "no-such-setting" })
            {
                typeof(MinimapIcons.MinimapIcons).GetField("_menuSearch", flags)!.SetValue(plugin, search);
                Frame(plugin.DrawSettings);
            }
            typeof(MinimapIcons.MinimapIcons).GetField("_menuSaveStatus", flags)!.SetValue(plugin, "%s %n %p 100% literal");
            Frame(plugin.DrawSettings);
            if (rendered == 0) throw new Exception("Settings UI produced no geometry.");
            Console.WriteLine($"Native UI smoke passed: {sections} sections, tab header, search results/empty state, and literal error text; {rendered:N0} vertices. No game input or settings files written.");
        }
        finally { ImGui.DestroyContext(context); }
    }
}
