using SPTushonka.Reflection.Patching;
using System.Reflection;
using System.Linq;
using EFT;
using EFT.UI;
using EFT.UI.Settings;
using HarmonyLib;
using IconsData = EFT.UI.ChatSpecialIconSettings.IconsData;

namespace NamePlate.Client;

/// <summary>
/// Every icon and nickname color the game draws is looked up here.
/// </summary>
public sealed class GetDataByMemberCategoryPatch : NamePlatePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(ChatSpecialIconSettings), nameof(ChatSpecialIconSettings.GetDataByMemberCategory));

    // The game's lookup only walks its own enum values, and since Is() is HasFlag, Default (0)
    // matches every category. A custom one would always come back as the Default icon.
    [PatchPrefix]
    public static bool Prefix(ChatSpecialIconSettings __instance, EMemberCategory category, ref IconsData __result)
    {
        try
        {
            IconTable.Apply(__instance);

            if (IconTable.OthersScope)
            {
                __result = IconTable.OriginalFor(__instance, category);
                return false;
            }

            foreach (var row in __instance.IconsSettings)
            {
                if (IconTable.IsCustom(row.Category) && (category & row.Category) == row.Category)
                {
                    __result = row;
                    return false;
                }
            }

            return true;
        }
        catch (System.Exception e)
        {
            Safe.Report("looking up a member icon", e);
            return true;
        }
    }
}

/// <summary>
/// Nickname labels next to an icon: the game sets one color, this adds the multi-color ones.
/// </summary>
// SPT 5 / EFT 1.3.5: Show gained accountLevel and EGameMode; this overload is the one the others are inlined into.
public sealed class ChatSpecialIconShowPatch : NamePlatePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(ChatSpecialIcon), nameof(ChatSpecialIcon.Show), new System.Type[] { typeof(EMemberCategory), typeof(string), typeof(bool), typeof(int), typeof(int), typeof(EGameMode) });

    [PatchPostfix]
    public static void Postfix(ChatSpecialIcon __instance, EMemberCategory category, string playerName, bool isNameColored)
    {
        try
        {
            var label = __instance._specialLabel;
            if (IconTable.OthersScope)
            {
                // Someone else: the look they share, if they run the mod too; else the game's
                var shared = SharedNamePlates.For(null, playerName ?? IconTable.OthersName);
                NameColorizer.AttachStyle(label, isNameColored ? shared?.Tagged : null);
                if (shared?.Icon != null && __instance._icon != null)
                {
                    BotLooks.ShowIcon(__instance._icon, shared);
                }
                else
                {
                    IconAnimator.Attach(__instance._icon, null);
                }

                return;
            }

            // Show returns early without coloring when there's no icon image
            var row = __instance._icon != null
                ? EFTHardSettings.Instance.ChatSpecialIconSettings.GetDataByMemberCategory(category)
                : null;
            NameColorizer.Attach(label, isNameColored ? row?.Category : null);
            IconAnimator.Attach(__instance._icon, row == null ? null : IconTable.MotionFor(row.Category));

            // The prestige badge: hidden, or a picture of your own in its place
            var prestige = row == null ? null : IconTable.PrestigeFor(row.Category);
            var badge = __instance._iconPrestige;
            if (prestige != null && badge != null)
            {
                if (prestige.Equals("hide", System.StringComparison.OrdinalIgnoreCase))
                {
                    badge.gameObject.SetActive(false);
                }
                else if (IconTable.FileSprite(prestige) is { } picture)
                {
                    badge.sprite = picture;
                    badge.gameObject.SetActive(true);
                }
            }
        }
        catch (System.Exception e)
        {
            Safe.Report("styling a name and icon", e);
        }
    }
}

/// <summary>
/// A name panel (main menu, death screen, raid countdown): the colors go on whichever of its two
/// labels shows the nickname. Normally the big one; a mod can rearrange the panel, as the deploy
/// screen does on the countdown, putting the map in the big line and the name in the small one.
/// </summary>
// SPT 5 / EFT 1.3.5: Set gained an EGameMode.
public sealed class PlayerNamePanelPatch : NamePlatePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(PlayerNamePanel), nameof(PlayerNamePanel.Set), new System.Type[] { typeof(bool), typeof(EMemberCategory), typeof(string), typeof(int), typeof(int), typeof(EGameMode) });

    // Someone else's panel (the death screen's killer) is drawn with the game's own icons, or the
    // look that player shares
    [PatchPrefix]
    public static void Prefix(string nickname, out LocalPlayer.Scope __state) =>
        __state = LocalPlayer.Enter(!LocalPlayer.IsYou(nickname), nickname);

    [PatchPostfix]
    public static void Postfix(PlayerNamePanel __instance, bool showDetails, EMemberCategory category, string nickname)
    {
        try
        {
            if (IconTable.OthersScope)
            {
                NameColorizer.Attach(__instance._name, null);
                NameColorizer.Attach(__instance._description, null);
                BotLooks.ApplyTo(__instance, SharedNamePlates.For(null, nickname), nickname);
                return;
            }

            var row = EFTHardSettings.Instance.ChatSpecialIconSettings.GetDataByMemberCategory(showDetails ? category : EMemberCategory.Default);
            NameColorizer.Attach(__instance._name, row?.Category, nickname);
            NameColorizer.Attach(__instance._description, row?.Category, nickname);
        }
        catch (System.Exception e)
        {
            Safe.Report("styling a name panel", e);
        }
    }

    [PatchFinalizer]
    public static System.Exception Finalizer(System.Exception __exception, LocalPlayer.Scope __state) => LocalPlayer.Leave(__exception, __state);
}

/// <summary>
/// The settings dropdown reads the table directly, without the lookup above.
/// </summary>
public sealed class ShowProfileIconsPatch : NamePlatePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(GameSettingsTab), nameof(GameSettingsTab.ShowProfileIcon));

    [PatchPrefix]
    public static void Prefix(GameSettingsTab __instance)
    {
        try
        {
            IconTable.Apply(__instance._iconsSettings);
        }
        catch (System.Exception e)
        {
            Safe.Report("preparing the settings dropdown", e);
        }
    }
}

/// <summary>
/// Dropdown label: the game writes an inline atlas sprite plus the translated category name in
/// one color. This writes our name and colors; a custom category has no atlas sprite, so it
/// gets none.
/// </summary>
public sealed class ProfileIconLabelPatch : NamePlatePatch
{
    protected override MethodBase GetTargetMethod() => FindTarget();

    /// <summary>
    /// SPT 5 (EFT 1.3.5): the label is a lambda in GameSettingsTab.ShowProfileIcon taking the
    /// category, not the IconsData. Its generated name (Method_Internal_String_EMemberCategory_PDM_0
    /// in 1.3.5) can change, so it is found by shape: the one method in GameSettingsTab's nested
    /// types that takes an EMemberCategory and returns a string.
    /// </summary>
    public static System.Reflection.MethodBase FindTarget() =>
        typeof(GameSettingsTab).GetNestedTypes(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            .SelectMany(t => t.GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static
                                          | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
                                          | System.Reflection.BindingFlags.DeclaredOnly))
            .First(m => m.ReturnType == typeof(string)
                        && m.GetParameters().Length == 1
                        && m.GetParameters()[0].ParameterType == typeof(EMemberCategory));

    [PatchPrefix]
    public static bool Prefix(object __instance, EMemberCategory __0, ref string __result)
    {
        try
        {
            var tab = (__instance as Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase)
                ?.TryCast<GameSettingsTab.__c__DisplayClass27_0>()?.__4__this;
            var data = tab?._iconsSettings?.GetDataByMemberCategory(__0);
            if (data == null)
            {
                return true;
            }

            var style = IconTable.StyleFor(data.Category);
            var named = IconTable.Named.Contains(data.Category);
            if (!named && style == null)
            {
                return true;
            }

            var text = named ? data.Name : data.Category.Localized(EStringCase.None);
            var body = style != null
                ? style.RichText(text)
                : $"<color=#{UnityEngine.ColorUtility.ToHtmlStringRGBA(data.IconColor)}>{text}</color>";
            var sprite = IconTable.IsCustom(data.Category)
                ? ""
                : $"<sprite index={ChatSpecialIconSettings.GetAtlasIconId(data.Category)} color=white>";
            __result = sprite + body;
            return false;
        }
        catch (System.Exception e)
        {
            Safe.Report("writing a settings dropdown label", e);
            return true;
        }
    }
}

/// <summary>
/// "Killed by" on the death screen: a PMC bot's own icon and colors, from its name.
/// </summary>
public sealed class DeathScreenPatch : NamePlatePatch
{
    protected override MethodBase GetTargetMethod() => FindTarget();

    public static System.Reflection.MethodBase FindTarget() =>
        AccessTools.GetDeclaredMethods(typeof(EFT.UI.SessionEnd.SessionResultExitStatus))
            .First(m => m.Name == nameof(EFT.UI.SessionEnd.SessionResultExitStatus.Show) && m.GetParameters().Length == 7);

    [PatchPostfix]
    public static void Postfix(EFT.UI.SessionEnd.SessionResultExitStatus __instance, Profile activeProfile, ExitStatus exitStatus)
    {
        try
        {
            // The profile keeps its last aggressor after a raid you survive, so only a death counts
            var panel = __instance._killerNamePanel;
            var aggressor = exitStatus == ExitStatus.Killed ? activeProfile?.EftStats?.Aggressor : null;
            if (panel == null || aggressor == null)
            {
                Marker.Set(panel != null ? panel._name : null, null);
                return;
            }

            if (Nemesis.IsPmc(aggressor.Role, aggressor.Side))
            {
                Nemesis.Count(aggressor.Name, aggressor.ProfileId, BotLooks.SideOf(aggressor.Side), activeProfile.EftStats.LastSessionDate);
            }

            // Anyone else was already put back to the game's own look by PlayerNamePanelPatch,
            // which also clears the last raid's bot colors off this reused panel. A real player
            // (Fika) gets the look they share.
            var look = BotLooks.IsPmcBot(aggressor.Role)
                ? BotLooks.For(aggressor.Name, BotLooks.SideOf(aggressor.Side), aggressor.ProfileId)
                : SharedNamePlates.For(aggressor.ProfileId, aggressor.Name);
            if (look != null)
            {
                BotLooks.ApplyTo(panel, look, panel._name != null ? panel._name.text : null);
            }

            // Last, so it sits after the tag too
            Nemesis.MarkKiller(panel._name, Nemesis.IsPmc(aggressor.Role, aggressor.Side) ? aggressor.Name : null);
        }
        catch (System.Exception e)
        {
            Safe.Report("styling the death screen's killer", e);
        }
    }
}

/// <summary>
/// The kill list after a raid: PMC bots you killed get their colors (the list has no icons).
/// </summary>
public sealed class KillListPatch : NamePlatePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(EFT.UI.SessionEnd.KillListVictim), nameof(EFT.UI.SessionEnd.KillListVictim.Show));

    [PatchPostfix]
    public static void Postfix(EFT.UI.SessionEnd.KillListVictim __instance, VictimStats victim, bool knownName)
    {
        try
        {
            // Rows are reused, so a row without a look is put back to plain
            var look = !knownName || victim == null ? null
                : BotLooks.IsPmcBot(victim.Role) ? BotLooks.For(victim.Name, BotLooks.SideOf(victim.Side), victim.ProfileId)
                : SharedNamePlates.For(victim.ProfileId, victim.Name);
            NameColorizer.AttachStyle(__instance._name, look?.Tagged);
            Nemesis.MarkVictim(__instance._name, knownName && victim != null && Nemesis.IsPmc(victim.Role, victim.Side) ? victim.Name : null);
        }
        catch (System.Exception e)
        {
            Safe.Report("styling the kill list", e);
        }
    }
}
