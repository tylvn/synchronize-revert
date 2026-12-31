using System;
using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;

namespace SynchronizeRevert;

internal static class SynchronizePatches
{
    private const string CalculationExtraKey = "CalculationExtra";

    [ThreadStatic]
    private static bool _inOnUpgrade;

    private static bool _canonicalVarMissingLogged;
    private static bool _runtimeVerifiedLogged;
    private static bool _selfHealLogged;

    /// <summary>
    /// CanonicalVars is the template for every Synchronize instance.
    /// Adjusting CalculationExtra here automatically updates card text in all 17 languages.
    /// </summary>
    public static void CanonicalVarsPostfix(IEnumerable<DynamicVar>? __result)
    {
        if (__result == null)
        {
            return;
        }

        bool found = false;
        decimal expected = Settings.BaseFocusPerOrb(Settings.Current);
        foreach (DynamicVar var in __result)
        {
            if (var == null || !(var is CalculationExtraVar || var.Name == CalculationExtraKey))
            {
                continue;
            }

            found = true;
            SetBasePreservingModifiers(var, expected);
        }

        if (!found && !_canonicalVarMissingLogged)
        {
            _canonicalVarMissingLogged = true;
            Log.Warn("[SynchronizeRevert] CanonicalVars has no CalculationExtra var (game changed?); relying on DynamicVars guard.", 2);
        }
    }

    /// <summary>
    /// Runtime self-heal guard: enforces the selected version's value on every DynamicVars read
    /// so save loading, upgrades, enchantments or other mods cannot silently revert it.
    /// </summary>
    public static void DynamicVarsPostfix(CardModel? __instance, DynamicVarSet? __result)
    {
        if (__instance == null || __result == null || !ModEntry.IsSynchronizeCard(__instance))
        {
            return;
        }

        if (_inOnUpgrade)
        {
            return;
        }

        if (Enforce(__instance, __result) && !_selfHealLogged)
        {
            _selfHealLogged = true;
            Log.Warn("[SynchronizeRevert] Self-healed Synchronize.CalculationExtra after an external change.", 2);
        }

        if (!_runtimeVerifiedLogged && __result.TryGetValue(CalculationExtraKey, out DynamicVar? var)
            && var != null && var.BaseValue == Settings.FocusPerOrb(__instance.CurrentUpgradeLevel > 0, Settings.Current))
        {
            _runtimeVerifiedLogged = true;
            Log.Info($"[SynchronizeRevert] Runtime check passed: Synchronize Focus/Orb = {var.IntValue} (version = {Settings.Current}).", 2);
        }
    }

    /// <summary>
    /// v0.104's upgrade removes Exhaust instead of increasing Focus; suppress vanilla +1 there.
    /// </summary>
    public static bool OnUpgradePrefix(CardModel? __instance)
    {
        if (__instance == null || !ModEntry.IsSynchronizeCard(__instance))
        {
            return true;
        }

        _inOnUpgrade = true;
        CallbackVersion version = Settings.Current;
        if (version != CallbackVersion.V0_104)
        {
            return true;
        }

        // Inside UpgradeInternal, _isUpgrading is true, so this keyword removal is recorded
        // as part of the upgrade itself (not as an external keyword override).
        try
        {
            __instance.RemoveKeyword(CardKeyword.Exhaust);
        }
        catch (Exception ex)
        {
            Log.Warn($"[SynchronizeRevert] Could not remove Exhaust on upgrade: {ex.GetType().Name}: {ex.Message}", 2);
        }

        return false;
    }

    public static void OnUpgradePostfix(CardModel? __instance)
    {
        _inOnUpgrade = false;
        if (__instance == null || !ModEntry.IsSynchronizeCard(__instance))
        {
            return;
        }

        Enforce(__instance, __instance.DynamicVars);
    }

    public static void UpgradeInternalPostfix(CardModel? __instance)
    {
        if (__instance == null || !ModEntry.IsSynchronizeCard(__instance))
        {
            return;
        }

        Enforce(__instance, __instance.DynamicVars);
    }

    /// <summary>
    /// Last guard before OnPlay reads CalculatedFocus to apply SynchronizePower.
    /// </summary>
    public static void OnPlayPrefix(CardModel? __instance)
    {
        if (__instance == null || !ModEntry.IsSynchronizeCard(__instance))
        {
            return;
        }

        Enforce(__instance, __instance.DynamicVars);
    }

    /// <summary>
    /// Base card keyword template. Only active for the Exhaust callback version.
    /// </summary>
    public static void CanonicalKeywordsPostfix(ref IEnumerable<CardKeyword>? __result)
    {
        if (Settings.Current != CallbackVersion.V0_104 || __result == null)
        {
            return;
        }

        List<CardKeyword> keywords = new List<CardKeyword>(__result);
        if (!keywords.Contains(CardKeyword.Exhaust))
        {
            keywords.Add(CardKeyword.Exhaust);
        }

        __result = keywords;
    }

    /// <summary>
    /// Covers cards whose LocalKeywords cache was created before a settings change or upgrade.
    /// Never removes keywords granted by other mods.
    /// </summary>
    public static void GetKeywordsWithSourcesPostfix(CardModel? __instance, KeywordSources sources, ref IReadOnlySet<CardKeyword>? __result)
    {
        if (__instance == null || !ModEntry.IsSynchronizeCard(__instance))
        {
            return;
        }

        if (Settings.Current != CallbackVersion.V0_104 || __result == null)
        {
            return;
        }

        if (!sources.HasFlag(KeywordSources.Local) || __instance.CurrentUpgradeLevel > 0 || __result.Contains(CardKeyword.Exhaust))
        {
            return;
        }

        HashSet<CardKeyword> keywords = new HashSet<CardKeyword>(__result) { CardKeyword.Exhaust };
        __result = keywords;
    }

    private static bool Enforce(CardModel card, DynamicVarSet vars)
    {
        if (!vars.TryGetValue(CalculationExtraKey, out DynamicVar? var) || var == null)
        {
            return false;
        }

        decimal expected = Settings.FocusPerOrb(card.CurrentUpgradeLevel > 0, Settings.Current);
        if (var.BaseValue == expected)
        {
            return false;
        }

        SetBasePreservingModifiers(var, expected);
        return true;
    }

    private static void SetBasePreservingModifiers(DynamicVar var, decimal target)
    {
        decimal previous = var.BaseValue;
        if (previous == target)
        {
            return;
        }

        // BaseValue's setter calls ResetToBase(), which would wipe enchantment/hook deltas.
        // Re-apply those deltas so other mods' dynamic-var modifiers survive.
        decimal enchantedDelta = var.EnchantedValue - previous;
        decimal previewDelta = var.PreviewValue - previous;
        var.BaseValue = target;
        if (enchantedDelta != 0m)
        {
            var.EnchantedValue = Math.Min(target + enchantedDelta, 999999999m);
        }

        if (previewDelta != 0m)
        {
            var.PreviewValue = Math.Min(target + previewDelta, 999999999m);
        }
    }
}
