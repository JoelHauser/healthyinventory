using System;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using EFT.UI;
using UnityEngine;

namespace HealthyInventory
{
    /// <summary>
    /// Health in place of the gear slots, on the Gear tab, for the player's own inventory in a raid
    /// while the health column is off. The vanilla health panel already lives in Left Panel over
    /// the gear slots (the Health tab shows it there), so this shows it with the game's own Show and
    /// fades the gear slots and the gear strip out with CanvasGroups. Nothing is closed, rebuilt or
    /// re-laid out: the containers, special slots and tab bar never change, which is why it doesn't
    /// flash the way switching tabs did (each tab switch closes and rebuilds the whole ItemsPanel).
    ///
    /// Also hides the gear strip's temperature row on the Gear tab (Joel, 2026-12-10: temperature
    /// belongs with the health stats; the health panel and column show it).
    ///
    /// Everything is undone by a disposable on ItemsPanel, so Tab, Esc, a tab change, death and
    /// raid end put it back with no polling.
    /// </summary>
    internal static class InPlaceHealth
    {
        private static ItemsPanel _items;
        private static IHealthController _health;
        private static Inventory _inventory;
        private static SkillManager _skills;
        private static bool _on;
        private static readonly Fade GearFade = new Fade();
        private static readonly Fade StripFade = new Fade();
        private static readonly Fade TemperatureFade = new Fade();

        /// <summary>Toggle mode's choice, kept for the next open this session.</summary>
        internal static bool Remembered;

        /// <summary>The own in-raid inventory is showing its Gear tab: the key's scope.</summary>
        internal static bool Tracking => _items != null;
        internal static bool On => _on;

        /// <summary>From the UpdateEquipment postfix, on the own in-raid inventory's Gear tab.</summary>
        internal static void Track(ItemsPanel items, IHealthController health, Inventory inventory, SkillManager skills)
        {
            Untrack();
            _items = items;
            _health = health;
            _inventory = inventory;
            _skills = skills;
            items.AddDisposable(Untrack);
            var strip = items._healthParametersPanel;
            if (strip != null && strip._temperature != null) TemperatureFade.Hide(strip._temperature.gameObject);
        }

        internal static void UntrackFor(ItemsPanel items)
        {
            if (_items != null && _items == items) Untrack();
        }

        internal static void Untrack()
        {
            if (_items == null) return;
            try { Exit(); }
            finally
            {
                TemperatureFade.Restore();
                _items = null;
                _health = null;
                _inventory = null;
                _skills = null;
            }
        }

        internal static void Enter()
        {
            if (_items == null || _on) return;
            var panel = _items._healthPanel;
            var gear = _items._equipmentPanel;
            if (panel == null || gear == null) return;
            _on = true;   // before anything changes, so a failure below is undone by Exit
            try
            {
                GearFade.Hide(gear.gameObject);
                if (_items._healthParametersPanel != null) StripFade.Hide(_items._healthParametersPanel.gameObject);
                panel.Show(_health, _inventory, _skills);
            }
            catch
            {
                Exit();
                throw;
            }
        }

        internal static void Exit()
        {
            if (!_on) return;
            _on = false;
            try
            {
                if (_items != null && _items._healthPanel != null) _items._healthPanel.Close();
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError($"Closing the health panel over the gear slots failed: {e}");
            }
            GearFade.Restore();
            StripFade.Restore();
        }

        /// <summary>Hides one object with a CanvasGroup (alpha 0, no raycasts) and puts back
        /// exactly what was there. Not SetActive: layout and the game's updates stay as they are.</summary>
        private sealed class Fade
        {
            private CanvasGroup _group;
            private float _alpha;
            private bool _blocks, _interactable;

            internal void Hide(GameObject go)
            {
                Restore();
                // Kept once added, never destroyed: a Destroy lands at the end of the frame, and the
                // panel is often hidden again in the same frame (every Gear refresh). At alpha 1
                // with raycasts on it changes nothing.
                _group = go.GetComponent<CanvasGroup>();
                if (_group == null) _group = go.AddComponent<CanvasGroup>();
                _alpha = _group.alpha;
                _blocks = _group.blocksRaycasts;
                _interactable = _group.interactable;
                _group.alpha = 0f;
                _group.blocksRaycasts = false;
                _group.interactable = false;
            }

            internal void Restore()
            {
                var g = _group;
                _group = null;
                if (g == null) return;
                g.alpha = _alpha;
                g.blocksRaycasts = _blocks;
                g.interactable = _interactable;
            }
        }
    }
}
