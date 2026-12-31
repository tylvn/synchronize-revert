using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Logging;

namespace SynchronizeRevert;

/// <summary>
/// Optional in-game settings dropdown integration with BaseLib.
/// No compile-time or hard runtime dependency on BaseLib: the adapter type is emitted
/// at runtime only when BaseLib is actually present, and it delegates to
/// <see cref="Settings"/> so both standalone and BaseLib installs share one config file.
/// </summary>
internal static class BaseLibSettingsBridge
{
    private static bool _attempted;
    private static readonly object Gate = new object();

    public static void TryRegister()
    {
        lock (Gate)
        {
            if (_attempted)
            {
                return;
            }

            Assembly? baseLib = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => string.Equals(a.GetName().Name, "BaseLib", StringComparison.OrdinalIgnoreCase));

            if (baseLib == null)
            {
                try
                {
                    baseLib = Assembly.Load("BaseLib");
                }
                catch (Exception)
                {
                    // BaseLib is optional. Retry if it is loaded later.
                    AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
                    return;
                }
            }

            _attempted = true;
            try
            {
                Register(baseLib);
            }
            catch (Exception ex)
            {
                Log.Warn($"[SynchronizeRevert] Optional BaseLib settings registration skipped: {ex.GetType().Name}: {ex.Message}", 2);
            }
        }
    }

    private static void OnAssemblyLoad(object? sender, AssemblyLoadEventArgs args)
    {
        if (!string.Equals(args.LoadedAssembly.GetName().Name, "BaseLib", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
        _ = Task.Run(TryRegister);
    }

    private static void Register(Assembly baseLib)
    {
        Type? simpleConfig = baseLib.GetType("BaseLib.Config.SimpleModConfig", throwOnError: false);
        Type? modConfig = baseLib.GetType("BaseLib.Config.ModConfig", throwOnError: false);
        Type? registry = baseLib.GetType("BaseLib.Config.ModConfigRegistry", throwOnError: false);
        // Constructors are not inherited by reflection: ModConfig declares the string overload.
        ConstructorInfo? baseCtor = modConfig?.GetConstructor(
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            new[] { typeof(string) },
            null)
            ?? simpleConfig?.GetConstructor(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                null,
                new[] { typeof(string) },
                null);
        MethodInfo? register = registry?.GetMethod(
            "Register",
            BindingFlags.Public | BindingFlags.Static,
            null,
            new[] { typeof(string), modConfig ?? typeof(object) },
            null);

        if (simpleConfig == null || baseCtor == null || registry == null || register == null)
        {
            Log.Warn("[SynchronizeRevert] BaseLib config API was not found; using standalone config file only.", 2);
            return;
        }

        AssemblyName asmName = new("SynchronizeRevert.BaseLibSettingsBridge");
        AssemblyBuilder asm = AssemblyBuilder.DefineDynamicAssembly(asmName, AssemblyBuilderAccess.Run);
        ModuleBuilder module = asm.DefineDynamicModule("Main");

        // Root namespace 'SynchronizeRevert' makes BaseLib write to mod_configs/SynchronizeRevert.cfg.
        TypeBuilder typeBuilder = module.DefineType(
            "SynchronizeRevert.BaseLibSettings.SettingsMenu",
            TypeAttributes.Public | TypeAttributes.Class,
            simpleConfig);

        ConstructorBuilder ctor = typeBuilder.DefineConstructor(
            MethodAttributes.Public,
            CallingConventions.Standard,
            Type.EmptyTypes);
        ILGenerator ctorIl = ctor.GetILGenerator();
        ctorIl.Emit(OpCodes.Ldarg_0);
        ctorIl.Emit(OpCodes.Ldnull);
        ctorIl.Emit(OpCodes.Call, baseCtor);
        ctorIl.Emit(OpCodes.Ret);

        MethodInfo getVersion = typeof(Settings).GetProperty(nameof(Settings.Current), BindingFlags.Public | BindingFlags.Static)!.GetGetMethod()!;
        MethodInfo setVersion = typeof(Settings).GetMethod(nameof(Settings.Set), BindingFlags.Public | BindingFlags.Static)!;

        PropertyBuilder property = typeBuilder.DefineProperty("CallbackVersion", PropertyAttributes.None, typeof(CallbackVersion), Type.EmptyTypes);

        MethodBuilder getter = typeBuilder.DefineMethod(
            "get_CallbackVersion",
            MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.SpecialName | MethodAttributes.HideBySig,
            typeof(CallbackVersion),
            Type.EmptyTypes);
        ILGenerator getIl = getter.GetILGenerator();
        getIl.Emit(OpCodes.Call, getVersion);
        getIl.Emit(OpCodes.Ret);
        property.SetGetMethod(getter);

        MethodBuilder setter = typeBuilder.DefineMethod(
            "set_CallbackVersion",
            MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.SpecialName | MethodAttributes.HideBySig,
            typeof(void),
            new[] { typeof(CallbackVersion) });
        ILGenerator setIl = setter.GetILGenerator();
        setIl.Emit(OpCodes.Ldarg_0);
        setIl.Emit(OpCodes.Call, setVersion);
        setIl.Emit(OpCodes.Ret);
        property.SetSetMethod(setter);

        Type created = typeBuilder.CreateType()!;
        object config = Activator.CreateInstance(created)!;
        register.Invoke(null, new object[] { Settings.ModId, config });
        Log.Info("[SynchronizeRevert] Optional BaseLib settings dropdown registered.", 2);
    }
}
