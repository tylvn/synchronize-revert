# Synchronize Revert (同步回调)

English | [简体中文](README.zh-CN.md)

A settings-selectable revert mod for the Defect uncommon skill card **Synchronize** in *Slay the Spire 2*. It patches the **vanilla card in place** — no new card IDs, no disabled duplicate cards, no save or compendium pollution. Switch between historical balance versions at any time in the mod settings; changes take effect immediately.

## Selectable callback versions

| Setting value | Historical version | Base effect | Upgraded effect | Notes |
| --- | --- | --- | --- | --- |
| `V0_110` (default) | v0.110.0 Beta / original Early Access | Gain **2** Focus this turn for each unique Orb you have. | Gain **3** Focus this turn for each unique Orb you have. | No Exhaust; the pre-v0.111.0 nerf version |
| `V0_104` | v0.104.0–v0.109.x Beta / pre-v0.111.1 main | Gain **2** Focus this turn for each unique Orb you have. **Exhaust.** | Gain **2** Focus this turn for each unique Orb you have. | Upgrade removes Exhaust instead of increasing Focus |
| `Vanilla` | v0.111.1+ (current game) | Gain **1** Focus this turn for each unique Orb you have. | Gain **2** Focus this turn for each unique Orb you have. | No Exhaust; lets you switch back for comparison |

Card descriptions in all 17 languages update automatically through the vanilla `{CalculationExtra:diff()}` dynamic variable and keyword rendering — no localization card text override, so there is no conflict with localization or font mods.

## Installation

- **Steam Workshop**: subscribe to "Synchronize Revert (同步回调)" and enable it.
- **Manual**: copy `SynchronizeRevert.dll`, `SynchronizeRevert.json` and `SynchronizeRevert.pck` into:
  `C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\SynchronizeRevert\`

Requires game version `v0.115.0` or newer.

## Configuration

### In-game dropdown (when BaseLib is installed)

Open **Mod Config** from the main menu / settings, find **Synchronize Revert**, and pick **Callback version** from the dropdown. No restart required — the change is applied immediately to new and existing card instances.

### Config file (works standalone, no framework required)

Edit `%AppData%\SlayTheSpire2\mod_configs\SynchronizeRevert.cfg`:

```json
{
  "CallbackVersion": "V0_110"
}
```

Accepted values: `V0_110`, `V0_104`, `Vanilla` (also accepts `0` / `1` / `2`, `v0.110`, `v0.104`, `Exhaust`, etc.). The mod watches the file's modification timestamp and reloads automatically.

> BaseLib is **optional**: when it is present, a settings dropdown is registered at runtime via reflection/Reflection.Emit; when it is absent, the mod runs standalone using the same config file.

## Compatibility

- **No framework dependency**: compiled only against `sts2.dll`, `0Harmony.dll` and `GodotSharp.dll`. There is no hard dependency on BaseLib, RitsuLib or JmcModLib.
- **Relic-stat mods untouched**: no patches to relic models, stat fields, ledger entries or save serialization. Fully compatible with **StatTheRelics**, **RelicLedger**, **RelicTracker**, **StatsTheSpire** and similar tracking mods.
- **Isolated Harmony ID**: `com.tylvn.sts2.SynchronizeRevert` — does not share a Harmony namespace with other mods.
- **Seven idempotent guard layers**: `CanonicalVars`, `DynamicVars`, `OnUpgrade`, `UpgradeInternal`, `OnPlay`, `CanonicalKeywords`, `GetKeywordsWithSources`. Save loading, upgrades, enchantments or third-party dynamic-var edits cannot silently revert the chosen version.
- **Non-destructive**: updating `CalculationExtra.BaseValue` preserves enchantment/hook deltas; `CardKeyword.Exhaust` is only managed for the `V0_104` preset and keywords granted by other mods are never removed.
- **In-place only**: the vanilla card ID, rarity, cost, type and artwork stay unchanged; cards already in your deck follow the selected version automatically.

## Build from source

Requires the .NET 9 SDK and a local installation of *Slay the Spire 2*:

```bash
dotnet build src/SynchronizeRevert/SynchronizeRevert.csproj -c Release -o release
python build/pack_pck.py
python build/make_images.py
```

Copy `SynchronizeRevert.dll`, `SynchronizeRevert.json` and `SynchronizeRevert.pck` from `release/` to the game's `mods/SynchronizeRevert/` folder.

## License

MIT — see [LICENSE](LICENSE).
