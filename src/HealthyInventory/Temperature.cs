using System;
using System.Reflection;
using EFT.UI;
using EFT.UI.Health;
using HarmonyLib;
using UnityEngine;

namespace HealthyInventory
{
    /// <summary>
    /// Temperature belongs with the health stats (Joel, 2026-12-18):
    ///
    /// - The gear strip under the gear slots (ItemsPanel._healthParametersPanel) never shows its
    ///   temperature row on a Gear tab, in raid or out. Hidden with a CanvasGroup (layout and the
    ///   game's updates untouched) and put back by a disposable on ItemsPanel, so the next Show,
    ///   a tab switch or Close restores it.
    /// - Every temperature row (Health tab, health in place of gear, the column) is coloured by
    ///   the value, Rules.TemperatureBand. Painted after the game's own SetParameterValue and
    ///   SetWarningColor, the only two places that colour the row.
    ///
    /// SPT 5: patches through ModulePatch; private fields are interop properties; the row's real
    /// class is checked with TryCast (an interop wrapper's C# type is the declared one, so `is`
    /// can't see a BuffableHealthParameterPanel behind a HealthParameterPanel).
    /// </summary>
    internal static class Temperature
    {
        // Picked to sit with the game's own palette: the cold blue is BuffableHealthParameterPanel's
        // PositiveColor, the red its NegativeColor brightened a little to read on the dark strip.
        private static readonly Color Cold = new Color(0.349f, 0.667f, 0.835f);
        private static readonly Color Cool = new Color(0.62f, 0.82f, 0.92f);
        private static readonly Color Warm = new Color(0.93f, 0.80f, 0.36f);
        private static readonly Color Hot = new Color(0.95f, 0.52f, 0.20f);
        private static readonly Color Fever = new Color(0.86f, 0.16f, 0.12f);

        internal static void Apply()
        {
            MethodInfo set = AccessTools.DeclaredMethod(typeof(HealthParameterPanel), nameof(HealthParameterPanel.SetParameterValue))
                ?? throw new MissingMethodException("Not found in this game build: HealthParameterPanel.SetParameterValue");
            MethodInfo warn = AccessTools.DeclaredMethod(typeof(HealthParameterPanel), nameof(HealthParameterPanel.SetWarningColor))
                ?? throw new MissingMethodException("Not found in this game build: HealthParameterPanel.SetWarningColor");
            new PaintPatch(set).Enable();
            new PaintPatch(warn).Enable();
        }

        /// <summary>From the UpdateEquipment postfix on any Gear tab.</summary>
        internal static void HideInGearStrip(ItemsPanel items)
        {
            var strip = items._healthParametersPanel;
            if (strip == null || strip._temperature == null) return;
            var go = strip._temperature.gameObject;
            // Kept once added, never destroyed (a Destroy lands at the end of the frame, and the row
            // is often hidden again in the same frame). At alpha 1 with raycasts on it is neutral.
            var g = go.GetComponent<CanvasGroup>();
            if (g == null) g = go.AddComponent<CanvasGroup>();
            float alpha = g.alpha;
            bool blocks = g.blocksRaycasts, interactable = g.interactable;
            g.alpha = 0f;
            g.blocksRaycasts = false;   // no tooltip from an invisible row
            g.interactable = false;
            items.AddDisposable((Action)(() =>
            {
                if (g == null) return;
                g.alpha = alpha;
                g.blocksRaycasts = blocks;
                g.interactable = interactable;
            }));
        }

        private static void Paint(HealthParameterPanel row)
        {
            try
            {
                // Only BuffableHealthParameterPanel rows can be temperature; the cheap check first.
                if (row == null || row.TryCast<BuffableHealthParameterPanel>() == null || row._currentValue == null) return;
                var owner = row.GetComponentInParent<HealthParametersPanel>();
                if (owner == null || owner._temperature == null || owner._temperature.Pointer != row.Pointer) return;

                float t = row._cachedCurrentValue;
                if (t == float.MinValue) return;   // never set yet
                TemperatureBand band = Plugin.TemperatureColours.Value ? Rules.TemperatureBandOf(t) : TemperatureBand.Normal;
                // The game's own warning (at or below 10 degrees) keeps its colour.
                if (band == TemperatureBand.Normal && (int)t <= 10) return;

                Color c = ColorOf(band, row._defaultColor);
                row._currentValue.color = c;
                if (row._icon != null) row._icon.color = c;
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError($"Colouring the temperature failed: {e}");
            }
        }

        private static Color ColorOf(TemperatureBand band, Color normal)
        {
            switch (band)
            {
                case TemperatureBand.Cold: return Cold;
                case TemperatureBand.Cool: return Cool;
                case TemperatureBand.Warm: return Warm;
                case TemperatureBand.Hot: return Hot;
                case TemperatureBand.Fever: return Fever;
                default: return normal;
            }
        }

        /// <summary>SPT 5: ModulePatch, one instance per target; forwards to Paint.</summary>
        private sealed class PaintPatch : HealthyInventoryTargetPatch
        {
            internal PaintPatch(MethodBase target) : base(target)
            {
            }

            [SPTushonka.Reflection.Patching.PatchPostfix]
            private static void Postfix(HealthParameterPanel __instance) => Paint(__instance);
        }
    }
}
