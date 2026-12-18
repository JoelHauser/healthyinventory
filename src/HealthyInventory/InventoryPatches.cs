using System;
using System.Reflection;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;

namespace HealthyInventory
{
    /// <summary>
    /// Four hooks, all on BSG-named members that the SPT delta leaves alone:
    ///
    ///   InventoryScreen.Show(InventoryScreenController)  prefix   remember which screen and controller
    ///   InventoryScreen.Close()                           postfix  forget them (raid end, death, Tab)
    ///   ItemsPanel.UpdateEquipment(...)                   prefix   hand the health panel back first
    ///   ItemsPanel.UpdateEquipment(...)                   postfix  decide, and borrow it if eligible
    ///
    /// UpdateEquipment is only called from ItemsPanel.Show, which every open and every Gear/Health
    /// tab switch goes through, and which disposes ItemsPanel's UI first. It is async: Harmony's
    /// postfix runs when the method returns its Task, after the synchronous part that closes
    /// _healthPanel and shows the equipment panel, so the postfix always sees the panel closed.
    /// </summary>
    internal static class InventoryPatches
    {
        private static InventoryScreen _screen;
        private static InventoryScreen.InventoryScreenController _controller;
        private static bool _brokenThisSession;

        // Private in the game. Resolved once; a missing name fails Apply, not a frame.

        internal static void Apply(Harmony harmony)
        {

            MethodInfo show = Require(AccessTools.DeclaredMethod(typeof(InventoryScreen), nameof(InventoryScreen.Show),
                new[] { typeof(InventoryScreen.InventoryScreenController) }), "InventoryScreen.Show(controller)");
            MethodInfo close = Require(AccessTools.DeclaredMethod(typeof(InventoryScreen), nameof(InventoryScreen.Close), Type.EmptyTypes),
                "InventoryScreen.Close()");
            MethodInfo update = Require(AccessTools.DeclaredMethod(typeof(ItemsPanel), nameof(ItemsPanel.UpdateEquipment)),
                "ItemsPanel.UpdateEquipment");

            new ScreenShowPatch(show).Enable();
            new ScreenClosePatch(close).Enable();
            new UpdateEquipmentPatch(update).Enable();
        }

        private static MethodInfo Require(MethodInfo m, string what) =>
            m ?? throw new MissingMethodException("Not found in this game build: " + what);

        private static void ScreenShowPrefix(InventoryScreen __instance, InventoryScreen.InventoryScreenController controller)
        {
            _screen = __instance;
            _controller = controller;
        }

        private static void ScreenClosePostfix(InventoryScreen __instance)
        {
            if (__instance != _screen) return;
            // ItemsPanel.Close has already run through CloseAction and handed the panel back;
            // this is the backstop for any path that skips it.
            HealthColumn.EndFor(__instance._itemsPanel);
            InPlaceHealth.UntrackFor(__instance._itemsPanel);
            _screen = null;
            _controller = null;
        }

        private static void UpdateEquipmentPrefix(ItemsPanel __instance)
        {
            try
            {
                HealthColumn.EndFor(__instance);
                InPlaceHealth.UntrackFor(__instance);
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError($"Restoring the health panel failed: {e}");
            }
        }

        private static void UpdateEquipmentPostfix(ItemsPanel __instance, bool inRaid)
        {
            // Any Gear tab, in raid or out: the gear strip shows no temperature (it is with the health stats).
            try
            {
                if (__instance._currentTab == ItemsPanel.EItemsTab.Gear) Temperature.HideInGearStrip(__instance);
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError($"Hiding the gear strip's temperature failed: {e}");
            }

            if (_brokenThisSession) return;
            try
            {
                var facts = new ScreenFacts
                {
                    PanelBelongsToInventoryScreen = _screen != null && _screen._itemsPanel == __instance,
                    RaidController = _controller?.TryCast<InventoryScreen.RaidInventoryScreenController>() != null,
                    ControllerHasLoot = _controller != null && _controller.LootItem != null,
                    ScreenHasLoot = _screen != null && _screen._lootItem != null,
                    GearTab = __instance._currentTab == ItemsPanel.EItemsTab.Gear,
                    InRaidArgument = inRaid,
                };
                Decision d = Rules.Decide(Plugin.Enabled.Value, facts);

                if (Plugin.VerboseLog.Value && facts.PanelBelongsToInventoryScreen)
                    Plugin.Logger.LogInfo($"Inventory panel shown ({_controller?.GetType().Name ?? "no controller"}, " +
                                       $"{__instance._currentTab} tab): {Describe(d)}");

                // The own in-raid inventory on its Gear tab, column or not: the health key's scope.
                if (Rules.OwnRaidGearTab(facts))
                {
                    InPlaceHealth.Track(__instance, __instance._health, __instance._inventory, __instance._skills);
                    if (Rules.OpenInPlace(Plugin.Enabled.Value, Plugin.HealthKeyMode.Value, InPlaceHealth.Remembered))
                    {
                        InPlaceHealth.Enter();
                        if (Plugin.VerboseLog.Value) Plugin.Logger.LogInfo("Health shown in place of the gear slots (as last left).");
                    }
                }

                if (d != Decision.Combine) return;

                HealthColumn column = HealthColumn.For(__instance);
                if (column == null) return;

                column.Begin(__instance._health, __instance._inventory, __instance._skills);
                // Tied to ItemsPanel's own disposables: runs on Close (Tab, Esc, death, raid end,
                // tab switch) and at the top of the next Show.
                __instance.AddDisposable(column.End);
            }
            catch (Exception e)
            {
                _brokenThisSession = true;
                Plugin.Logger.LogError($"Combined layout failed and is off until restart; the inventory stays vanilla. {e}");
                try { HealthColumn.EndFor(__instance); } catch { /* already logged */ }
                try { InPlaceHealth.UntrackFor(__instance); } catch { /* already logged */ }
            }
        }

        private static string Describe(Decision d)
        {
            switch (d)
            {
                case Decision.Combine: return "combined layout.";
                case Decision.Disabled: return "vanilla layout (mod switched off).";
                case Decision.NotRaid: return "vanilla layout (not the in-raid inventory).";
                case Decision.Looting: return "vanilla layout (looting).";
                case Decision.HealthTab: return "vanilla layout (Health tab).";
                default: return "vanilla layout (" + d + ").";
            }
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        private sealed class ScreenShowPatch : HealthyInventoryTargetPatch
        {
            internal ScreenShowPatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPrefix]
            private static void Prefix(InventoryScreen __instance, InventoryScreen.InventoryScreenController controller) => ScreenShowPrefix(__instance, controller);
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        private sealed class ScreenClosePatch : HealthyInventoryTargetPatch
        {
            internal ScreenClosePatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPostfix]
            private static void Postfix(InventoryScreen __instance) => ScreenClosePostfix(__instance);
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to the method that always did this.</summary>
        private sealed class UpdateEquipmentPatch : HealthyInventoryTargetPatch
        {
            internal UpdateEquipmentPatch(System.Reflection.MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPrefix]
            private static void Prefix(ItemsPanel __instance) => UpdateEquipmentPrefix(__instance);

            [SPTushonka.Reflection.Patching.PatchPostfix]
            private static void Postfix(ItemsPanel __instance, bool inRaid) => UpdateEquipmentPostfix(__instance, inRaid);
        }
    }
}
