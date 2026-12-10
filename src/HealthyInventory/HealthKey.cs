using System;
using BepInEx.Configuration;
using Comfort.Common;
using EFT.UI;
using UnityEngine;

namespace HealthyInventory
{
    /// <summary>
    /// The health key: on the own in-raid inventory's Gear tab, with the health column off, shows
    /// health in place of the gear slots (InPlaceHealth) or puts the gear slots back. Only listens
    /// while that tab is showing, so it never fires in gameplay; Plugin.Update calls Poll, which is
    /// one bool check otherwise.
    /// </summary>
    internal static class HealthKey
    {
        private static bool _holding;

        internal static void Poll()
        {
            if (!InPlaceHealth.Tracking || Plugin.Enabled.Value)
            {
                _holding = false;
                return;
            }

            KeyboardShortcut key = Plugin.HealthKeybind.Value;
            if (key.MainKey == KeyCode.None) return;
            bool pressed = key.IsDown();
            bool released = _holding && BepInEx.UnityInput.Current.GetKeyUp(key.MainKey);
            if (!pressed && !released) return;

            try
            {
                KeyMode mode = Plugin.HealthKeyMode.Value;
                KeyAction a = Rules.OnKey(mode, pressed, released, InPlaceHealth.On, _holding);
                if (released) _holding = false;
                if (a == KeyAction.None) return;

                bool health = a == KeyAction.ShowHealth;
                if (mode == KeyMode.Hold && health) _holding = true;
                if (mode == KeyMode.Toggle) InPlaceHealth.Remembered = health;
                if (health) InPlaceHealth.Enter();
                else InPlaceHealth.Exit();
                // The sound a click on an inventory tab makes (its ButtonFeedback).
                if (Singleton<GUISounds>.Instantiated) Singleton<GUISounds>.Instance.PlayUISound(EUISoundType.ButtonClick);

                if (Plugin.VerboseLog.Value)
                    Plugin.Logger.LogInfo($"Health key ({mode}): {(health ? "health in place of gear slots" : "gear slots")}.");
            }
            catch (Exception e)
            {
                _holding = false;
                Plugin.Logger.LogError($"The health key could not switch the view. {e}");
                try { InPlaceHealth.Exit(); } catch { /* logged above */ }
            }
        }
    }
}
