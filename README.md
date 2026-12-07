# MinimapIcons

Custom minimap and overlay-map icons for ExileCore, including cached entities, game-icon replacements, monsters, chests, NPCs, players, shrines, and custom metadata rules.

## Monster appearance

On the **Monsters** tab, open the **Normal monsters**, **Magic monsters**, **Rare monsters**, or **Unique monsters** group to select a marker with the visual icon picker and change its size (1–50) and color/opacity. These controls apply immediately to existing standard markers, including cached icons and Legion/Delirium monsters of each rarity; no **Rebuild icons** is required.

The defaults are white circles tinted red for normal, blue for magic, and yellow for rare monsters, plus a white hexagon tinted dark orange for uniques. White sprites allow any tint color; colored sprites multiply their existing colors by the selected tint. Existing saved sizes and appearance settings are retained. Custom metadata rules, game icons, mod alerts, Legion chests and reward labels, friendly minion markers, and special spirit markers retain their existing priority and behavior. Standard Legion markers also use these settings when mod data is unavailable.

The old Legion rule hardcoded a lime-green square for both unique monsters and `Metadata/Monsters/LegionLeague/MonsterChest...` entities, independently of saved settings. Unique Legion monsters now use **Unique monster icon**. Legion chests have separate appearance and visibility controls described below. Unique/chest name toggles and encounter phase filtering keep their existing behavior.

## Legion chest icons

On the **Legion** tab, open **Chest appearance** to choose its icon, color/opacity, and size (1–50). The default remains a green square, using a white square sprite tinted lime green so arbitrary colors work. This appearance applies to both frozen monster chests and released Legion reward chests, replacing their built-in marker choices.

Turn off **Show chest icons** to hide the plugin's icons and labels for those chests. Both controls update existing/cached chests immediately, including when **Process Separately** is off. Custom metadata icon rules retain their selected appearance, but the visibility toggle also hides them. **Show Chest Names** and **Show Monster Rewards** still govern text when chest icons are enabled. The controls affect the plugin's drawing; native game minimap markers are drawn by the game.

## Monster and hazard names

The **Show names** switch in each rarity's **Monsters** group controls automatic monster names. These toggles update existing and cached regular monster icons immediately. Delirium unique names now honor the unique-name toggle instead of being assigned unconditionally. Legion's unique-name and reward/chest text options are under **Legion → Names and rewards**.

**Monsters → Hazards and highlights → Show hazard names** independently controls names for known volatile-core and Delirium hazard metadata families, including Volatile Core. It defaults on to retain hazard labels; turn it off to hide those names while keeping their icons. Classification uses specific metadata paths, not arbitrary display-name matches or the entire Delirium league. Custom metadata-rule display strings are unchanged. Volatile Core metadata variants are documented by [PoEDB](https://poedb.tw/us/Volatile_Core).

**Show Delirium 'Avoid' warning** controls the existing **Avoid** warning on BloodBag hazards independently of hazard names. Both options update live; neither requires **Rebuild icons**.

## Legion breakout filtering

Under **Legion → Encounter phases**, the two independent visibility options default off and update existing icons without **Rebuild icons**:

- **Hide inactive legion icons** hides monster icons and labels before activation, while `CannotBeDamaged` marks the monsters as invulnerable.
- During the encounter timer, monsters with positive temporary HP remain eligible to draw, including at just one HP.
- **Hide broken-out monsters** hides monsters whose temporary HP reaches zero while `FrozenInTime` is set. This is a temporary hide: icons return when the frozen phase ends and real HP is restored for combat.

The filters apply to standard, custom, and game-replacement monster icons even when **Process Separately** is off. Existing text toggles still control labels; Legion reward chests retain their icons. Invalid cached entities retain their last observed phase until fresh data is available; phase history clears on area change. Missing data leaves new entities unclassified rather than guessing a breakout. Regression checks simulate the full lifecycle with component caches; current game/HUD stat transitions still need live verification.

## Performance changes

Legion text settings are evaluated when labels are read, so toggling them updates existing and cached icons immediately. **Show Monster Rewards** controls reward text on Legion monsters and reward chests. Reward chest labels also require **Show Chest Names**; ordinary chest names and unique monster names follow their corresponding toggles. Missing reward stats produce no label.

- Removed per-icon callback allocations from ignored-path checks and replacement-icon visibility checks.
- Regex lists publish immutable snapshots when their text changes and reuse path-match results. Cached matching remains safe between worker ticks and rendering, and area changes clear result caches.
- Invalid entries in the always-shown, ignore-hidden, and monster-icon regex lists are reported in settings and skipped until edited, rather than being recompiled and failing on every tick.
- Icon-list refreshes reuse stable priority buckets and buffers. Equal-priority ordering, duplicate handling, sleeping entities, cached entities, and Breach filtering retain their previous behavior.
- Builder skip checks no longer allocate a new entity-type array. Ignored paths are cached, permanent skips are remembered, and unfinished/failed builds retry after 250 ms rather than being fully evaluated on every builder pass. **Rebuild icons** overrides these cached decisions. Retry timing is also subject to the configured **Run Every X Ticks** interval.
- Moving icons still read their current positions and terrain heights each rendered frame. Stationary icons reuse the last terrain height until their position, area, or terrain-data address changes. Map scrolling, player movement/height, map scale, and small-map clipping remain live.
- The small-map rectangle and frame-level settings are read once per render, rather than for every icon.
- Missing/malformed configuration lines and repeated build failures no longer produce an error for every entity on every pass. Alert-file entries are cleared before reloading so removed entries do not accumulate across zones.
