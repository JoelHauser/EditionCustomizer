using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace NamePlate.Client
{
    /// <summary>Every Name Plate patch: SPT 5.0 requires patches to go through ModulePatch (its analyzer rule SPT0014: SPT will
    /// disable mods that patch with [HarmonyPatch], PatchAll or harmony.Patch). All of them share Name Plate's Harmony id, so the
    /// game log and Harmony's patch info still show them as Name Plate's.</summary>
    public abstract class NamePlatePatch : ModulePatch
    {
        private static readonly List<NamePlatePatch> Enabled = new List<NamePlatePatch>();

        protected NamePlatePatch() : base("com.mybutthasarash.nameplate")
        {
        }

        /// <summary>Set by a patch whose target may legitimately be missing: logged as this warning and skipped, not as an
        /// error (Harmony's Prepare returning false, before).</summary>
        protected virtual string MissingTarget => null;

        /// <summary>Every patch with a target of its own, in the order PatchAll used before (the assembly's type order), which
        /// decides the order of two patches on one method. Listed by hand so SPT's analyzer sees each one enabled (SPT0013). One
        /// failing patch is logged and skipped, the rest go on.</summary>
        internal static void EnableAll()
        {
            var failed = 0;
            // patch list (generated)
            Enable(new DeveloperConsoleLogScope(), ref failed);
            Enable(new DeveloperConsolePatch(), ref failed);
            Enable(new DogtagTilePatch(), ref failed);
            Enable(new DogtagInspectPatch(), ref failed);
            Enable(new FleaBuyerMessagePatch(), ref failed);
            Enable(new DialogueViewScopePatch(), ref failed);
            Enable(new MessageViewScopePatch(), ref failed);
            Enable(new ChatMemberScopePatch(), ref failed);
            Enable(new FleaSellerPatch(), ref failed);
            Enable(new FleaTraderRowPatch(), ref failed);
            Enable(new NamedIconScopePatch(), ref failed);
            Enable(new FriendRequestScopePatch(), ref failed);
            Enable(new GroupInviteScopePatch(), ref failed);
            Enable(new EquipmentWindowScopePatch(), ref failed);
            Enable(new RaidInviteScopePatch(), ref failed);
            Enable(new ProfileWindowScopePatch(), ref failed);
            Enable(new GetDataByMemberCategoryPatch(), ref failed);
            Enable(new ChatSpecialIconShowPatch(), ref failed);
            Enable(new PlayerNamePanelPatch(), ref failed);
            Enable(new ShowProfileIconsPatch(), ref failed);
            Enable(new ProfileIconLabelPatch(), ref failed);
            Enable(new DeathScreenPatch(), ref failed);
            Enable(new KillListPatch(), ref failed);
            Enable(new RealPlayerSeenPatch(), ref failed);
            if (failed > 0)
            {
                Plugin.Logger.LogError($"Name Plate: {failed} patch class(es) failed: see above");
            }
        }

        private static void Enable(NamePlatePatch patch, ref int failed)
        {
            if (!patch.TryEnable())
            {
                failed++;
            }
        }

        /// <summary>Enables this patch; false (and logged) when it can't be. A missing target with MissingTarget set only warns
        /// and counts as done.</summary>
        internal bool TryEnable()
        {
            var name = GetType().Name;
            try
            {
                if (MissingTarget != null && GetTargetMethod() == null)
                {
                    Plugin.Logger.LogWarning(MissingTarget);
                    return true;
                }

                Enable();
                Enabled.Add(this);
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogError($"Name Plate: patch {name} failed, skipped (the rest go on): {ex.InnerException?.Message ?? ex.Message}");
                return false;
            }
        }

        /// <summary>Takes every enabled Name Plate patch off again (hot reload).</summary>
        internal static void DisableAll()
        {
            foreach (var patch in Enabled)
            {
                try
                {
                    patch.Disable();
                }
                catch (Exception ex)
                {
                    Plugin.Logger.LogWarning($"Name Plate: patch {patch.GetType().Name} couldn't be taken off: {ex.InnerException?.Message ?? ex.Message}");
                }
            }

            Enabled.Clear();
        }
    }

    /// <summary>A patch on a method found at run time (several targets, a generic instantiation, a class in a later assembly):
    /// one instance per target. Its patch methods are declared on the subclass, as ModulePatch requires.</summary>
    public abstract class NamePlateTargetPatch : NamePlatePatch
    {
        private readonly MethodBase _target;

        protected NamePlateTargetPatch(MethodBase target)
        {
            _target = target;
        }

        protected override MethodBase GetTargetMethod() => _target;
    }
}
