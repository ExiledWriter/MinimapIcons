using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;

namespace MinimapIcons;

/// <summary>Pattern changes publish a new snapshot; tick/render may safely share matches.</summary>
internal sealed class RegexListMatcher
{
    private string[] _patterns = Array.Empty<string>();
    private Snapshot _snapshot = new(Array.Empty<Regex>());

    internal void Update<T>(IReadOnlyList<T> items, Func<T, string> value)
    {
        var changed = items.Count != _patterns.Length;
        if (!changed)
            for (var i = 0; i < items.Count; i++)
                if (!string.Equals(_patterns[i], value(items[i]), StringComparison.Ordinal)) { changed = true; break; }
        if (!changed) return;

        var patterns = new string[items.Count];
        var regexes = new Regex[items.Count];
        string error = null;
        for (var i = 0; i < items.Count; i++)
        {
            patterns[i] = value(items[i]);
            try { regexes[i] = IconsBuilder.IconsBuilder.GetRegex(patterns[i]); }
            catch (ArgumentException exception) { error ??= exception.Message; }
        }
        _patterns = patterns;
        Volatile.Write(ref _snapshot, new Snapshot(regexes, error));
    }

    internal bool Matches(string path) => Volatile.Read(ref _snapshot).Matches(path);
    internal string Error => Volatile.Read(ref _snapshot).Error;
    // Clear only the current result table. Replacing the snapshot here could race
    // a pattern edit and accidentally publish its older regex array again.
    internal void ClearMatches() => Volatile.Read(ref _snapshot).ClearMatches();

    private sealed class Snapshot(Regex[] regexes, string error = null)
    {
        internal readonly Regex[] Regexes = regexes;
        internal readonly string Error = error;
        private readonly ConcurrentDictionary<string, bool> _results = new(StringComparer.Ordinal);
        internal void ClearMatches() => _results.Clear();
        internal bool Matches(string path)
        {
            if (path == null || Regexes.Length == 0) return false;
            if (_results.TryGetValue(path, out var cached)) return cached;
            var result = false;
            foreach (var regex in Regexes)
                if (regex?.IsMatch(path) == true) { result = true; break; }
            // Bound unusual maps/configurations with many distinct entity paths.
            if (_results.Count < 8192) _results.TryAdd(path, result);
            return result;
        }
    }
}
