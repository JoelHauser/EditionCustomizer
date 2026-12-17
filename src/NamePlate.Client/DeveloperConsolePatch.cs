using SPTushonka.Reflection.Patching;
using System.Reflection;
using System;
using EFT.UI;
using HarmonyLib;

namespace NamePlate.Client;

/// <summary>
/// The Developer icon is a real flag on the profile, and EFT gives Developer profiles one thing a
/// player notices: the console pops open on every error or exception (ConsoleScreen.PrintUnityLog
/// -> PullUpConsole, which shows only for Developer). Wearing the icon shouldn't do that, so it's
/// skipped unless the config asks for it. Opening the console yourself is a different path and
/// still works. Forge issue #4.
///
/// SPT 5 (EFT 1.3.5, IL2CPP): PullUpConsole is inlined into PrintUnityLog, so it can no longer be
/// patched itself. Instead, while PrintUnityLog runs, the console's SetVisible(true) is refused.
/// </summary>
public sealed class DeveloperConsoleLogScope : NamePlatePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(ConsoleScreen), nameof(ConsoleScreen.PrintUnityLog));

    [ThreadStatic] internal static bool Printing;

    [PatchPrefix]
    public static void Prefix() => Printing = true;

    [PatchFinalizer]
    public static Exception Finalizer(Exception __exception)
    {
        Printing = false;
        return __exception;
    }
}

public sealed class DeveloperConsolePatch : NamePlatePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(ConsoleScreen), nameof(ConsoleScreen.SetVisible));

    [PatchPrefix]
    public static bool Prefix(bool __0)
    {
        try
        {
            if (!__0 || !DeveloperConsoleLogScope.Printing)
            {
                return true;
            }
            return Plugin.DeveloperConsolePopup?.Value == true;
        }
        catch (Exception e)
        {
            Safe.Report("deciding whether errors open the console", e);
            return true;
        }
    }
}
