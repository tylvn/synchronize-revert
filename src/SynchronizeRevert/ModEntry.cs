using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;

namespace SynchronizeRevert;

[ModInitializer("Initialize")]
public static class ModEntry
{
    public const string ModId = Settings.ModId;
    public const string HarmonyId = "com.tylvn.sts2.SynchronizeRevert";

    private const string SynchronizeTypeName = "MegaCrit.Sts2.Core.Models.Cards.Synchronize";
    private const int GuardLayerCount = 9;

    public static Type? SynchronizeCardType { get; private set; }

    public static void Initialize()
    {
        Settings.Reload(force: true);
        Harmony harmony = new Harmony(HarmonyId);
        List<string> active = new List<string>();
        List<string> failed = new List<string>();

        Apply("ResolveSynchronizeType", delegate
        {
            SynchronizeCardType = FindSynchronizeType()
                ?? throw new TypeLoadException("Synchronize (CardModel) was not found in sts2.dll");
        }, active, failed);

        Apply("CanonicalVars", delegate
        {
            Patch(harmony, RequirePropertyGetter(SynchronizeCardType!, "CanonicalVars"), "CanonicalVarsPostfix", prefix: false, postfix: true);
        }, active, failed);

        Apply("DynamicVarsGuard", delegate
        {
            Patch(harmony, RequirePropertyGetter(typeof(CardModel), "DynamicVars"), "DynamicVarsPostfix", prefix: false, postfix: true);
        }, active, failed);

        Apply("OnUpgradeGuard", delegate
        {
            MethodInfo onUpgrade = RequireMethod(SynchronizeCardType!, "OnUpgrade");
            Patch(harmony, onUpgrade, "OnUpgradePrefix", prefix: true, postfix: false);
            Patch(harmony, onUpgrade, "OnUpgradePostfix", prefix: false, postfix: true);
        }, active, failed);

        Apply("UpgradeInternalGuard", delegate
        {
            Patch(harmony, RequireMethod(typeof(CardModel), "UpgradeInternal"), "UpgradeInternalPostfix", prefix: false, postfix: true);
        }, active, failed);

        Apply("OnPlayGuard", delegate
        {
            Patch(harmony, RequireMethod(SynchronizeCardType!, "OnPlay"), "OnPlayPrefix", prefix: true, postfix: false);
        }, active, failed);

        Apply("CanonicalKeywords", delegate
        {
            Patch(harmony, RequirePropertyGetter(typeof(CardModel), "CanonicalKeywords"), "CanonicalKeywordsPostfix", prefix: false, postfix: true);
        }, active, failed);

        Apply("KeywordsGuard", delegate
        {
            Patch(harmony, RequireMethod(typeof(CardModel), "GetKeywordsWithSources"), "GetKeywordsWithSourcesPostfix", prefix: false, postfix: true);
        }, active, failed);

        Apply("BaseLibSettings", delegate
        {
            BaseLibSettingsBridge.TryRegister();
        }, active, failed);

        if (failed.Count == 0)
        {
            Log.Info($"[SynchronizeRevert] Active: {active.Count}/{GuardLayerCount} guard layers. Version = {Settings.Current} (config: {Settings.ConfigPath})", 2);
        }
        else
        {
            Log.Error($"[SynchronizeRevert] Partially active: {active.Count}/{GuardLayerCount} layers ({string.Join(", ", active)}); failed: {string.Join(", ", failed)}.", 2);
        }
    }

    public static bool IsSynchronizeCard(CardModel? card)
    {
        if (card == null)
        {
            return false;
        }

        Type? known = SynchronizeCardType;
        if (known != null)
        {
            return card.GetType() == known;
        }

        return card.GetType().Name == "Synchronize";
    }

    private static void Apply(string name, Action install, List<string> active, List<string> failed)
    {
        try
        {
            install();
            active.Add(name);
        }
        catch (Exception ex)
        {
            failed.Add(name);
            Log.Error($"[SynchronizeRevert] Could not install '{name}': {ex.GetType().Name}: {ex.Message}", 2);
        }
    }

    private static void Patch(
        Harmony harmony,
        MethodInfo target,
        string patchMethodName,
        bool prefix,
        bool postfix)
    {
        MethodInfo patch = typeof(SynchronizePatches).GetMethod(
            patchMethodName,
            BindingFlags.Static | BindingFlags.Public)
            ?? throw new MissingMethodException("SynchronizePatches." + patchMethodName + " was not found");

        HarmonyMethod prefixMethod = prefix ? new HarmonyMethod(patch) { priority = Priority.High } : null!;
        HarmonyMethod postfixMethod = postfix ? new HarmonyMethod(patch) { priority = Priority.High } : null!;
        harmony.Patch(target, prefixMethod, postfixMethod, null, null);
    }

    private static MethodInfo RequirePropertyGetter(Type type, string propertyName)
    {
        return type.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?.GetGetMethod(nonPublic: true)
            ?? throw new MissingMethodException(type.Name + "." + propertyName + " getter was not found");
    }

    private static MethodInfo RequireMethod(Type type, string methodName)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        MethodInfo? exact = type.GetMethod(methodName, flags, null, Type.EmptyTypes, null);
        if (exact != null)
        {
            return exact;
        }

        MethodInfo? named = type.GetMethods(flags).FirstOrDefault(m => m.Name == methodName);
        return named ?? throw new MissingMethodException(type.Name + "." + methodName + " was not found");
    }

    private static Type? FindSynchronizeType()
    {
        Assembly assembly = typeof(CardModel).Assembly;
        Type? direct = assembly.GetType(SynchronizeTypeName, throwOnError: false);
        if (direct != null && typeof(CardModel).IsAssignableFrom(direct))
        {
            return direct;
        }

        try
        {
            foreach (Type type in assembly.GetTypes())
            {
                if (type.Name == "Synchronize" && typeof(CardModel).IsAssignableFrom(type))
                {
                    return type;
                }
            }
        }
        catch (ReflectionTypeLoadException ex)
        {
            foreach (Type? type in ex.Types)
            {
                if (type != null && type.Name == "Synchronize" && typeof(CardModel).IsAssignableFrom(type))
                {
                    return type;
                }
            }
        }

        return null;
    }
}
