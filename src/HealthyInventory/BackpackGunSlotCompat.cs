using System;
using System.Reflection;
using EFT.UI;
using HarmonyLib;
using UnityEngine;

namespace HealthyInventory
{
    /// <summary>
    /// BackpackGunSlot (com.20fpsguy.backpackgunslot) builds its ON PACK slot by cloning a weapon
    /// slot from the inventory's gear panel, which it finds by walking up from the containers panel
    /// and taking the only active EquipmentTab, or the only one there is. The raid inventory's
    /// Left Panel holds two ("Gear Panel" and "Gear Panel Template", read from level44), and on the
    /// Health tab neither is active, so the search finds two, returns null, and the ON PACK slot
    /// disappears. That happens on the vanilla Health tab too; "health in place of gear slots" just
    /// puts you there. When its search comes back empty, this hands it the ItemsPanel's own gear
    /// panel, the one it finds on the Gear tab. Applied only if that mod is loaded; nothing else
    /// of it is touched.
    /// </summary>
    internal static class BackpackGunSlotCompat
    {
        internal const string Guid = "com.20fpsguy.backpackgunslot";

        private static FieldInfo _panelField;
        private static bool _logged;

        internal static void Apply(Harmony harmony)
        {
            Type binding = AccessTools.TypeByName("BackpackGunSlot.BackpackSlotBinding");
            if (binding == null) return;   // not installed
            MethodInfo find = AccessTools.DeclaredMethod(binding, "FindEquipmentTab");
            _panelField = AccessTools.Field(binding, "_panel");
            if (find == null || find.ReturnType != typeof(EquipmentTab) || _panelField == null)
            {
                Plugin.Logger.LogWarning("BackpackGunSlot is installed but not the version this was written for; " +
                                      "its ON PACK slot may not show on the Health tab.");
                return;
            }
            new FindEquipmentTabPatch(find).Enable();
            Plugin.Logger.LogInfo("BackpackGunSlot found: its ON PACK slot will also show on the Health tab.");
        }

        private static void FindEquipmentTabPostfix(object __instance, ref EquipmentTab __result)
        {
            if (__result != null) return;
            try
            {
                var panel = _panelField.GetValue(__instance) as Component;
                if (panel == null) return;
                ItemsPanel items = panel.GetComponentInParent<ItemsPanel>(true);
                if (items == null || items._equipmentPanel == null) return;
                __result = items._equipmentPanel;
                if (!_logged && Plugin.VerboseLog.Value)
                {
                    _logged = true;
                    Plugin.Logger.LogInfo("Gave BackpackGunSlot the inventory's gear panel (Health tab).");
                }
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError($"BackpackGunSlot gear-panel lookup failed; leaving its result alone. {e}");
            }
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        private sealed class FindEquipmentTabPatch : HealthyInventoryTargetPatch
        {
            internal FindEquipmentTabPatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPostfix]
            private static void Postfix(object __instance, ref EquipmentTab __result) => FindEquipmentTabPostfix(__instance, ref __result);
        }
    }
}
