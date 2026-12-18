using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace HealthyInventory
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    // Soft: only so BackpackGunSlot is loaded first and BackpackGunSlotCompat can find it.
    [BepInDependency(BackpackGunSlotCompat.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.mybutthasarash.healthyinventory";
        public const string PluginName = "Healthy Inventory";

        // Must match the csproj <Version>; scripts\pack.ps1 refuses to pack if they differ.
        public const string PluginVersion = "1.1.1";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<KeyboardShortcut> HealthKeybind;
        internal static ConfigEntry<KeyMode> HealthKeyMode;
        internal static ConfigEntry<bool> ColumnFrame;
        internal static ConfigEntry<bool> TemperatureColours;
        internal static ConfigEntry<bool> VerboseLog;

        private Harmony _harmony;
        private bool _active;

        // Everything Awake hooks into the game, undone on unload so ScriptEngine can hot-reload the plugin.
        private readonly HotReloadTeardown _teardown = new HotReloadTeardown();

        private void Awake()
        {
            Log = Logger;

            Enabled = Config.Bind("1. General", "Show health beside gear in raid", true,
                "When you open your own inventory in a raid (not while looting), show the Health panel in the right-hand column. " +
                "Turning it off restores the vanilla layout at once; turning it on applies the next time the inventory opens.");
            HealthKeybind = Config.Bind("1. General", "Health key", new KeyboardShortcut(KeyCode.H),
                "With your own inventory open in a raid, shows your health in place of your gear slots, or your gear slots again. " +
                "Only works while \"Show health beside gear in raid\" is off, and only while that inventory is open.");
            HealthKeyMode = Config.Bind("1. General", "Health key mode", KeyMode.Toggle,
                "Toggle: each press switches, and the inventory opens the same way next time. " +
                "Hold: health shows in place of gear slots while you hold the key, and your gear slots come back when you let go.");
            ColumnFrame = Config.Bind("2. Look", "Column background and frame", true,
                "Draw the gear column's own background, bottom strip and border behind the health column.");
            TemperatureColours = Config.Bind("2. Look", "Colour the temperature", true,
                "Colour your body temperature by how warm it is: blue when cold, white when normal (about 36.6), " +
                "yellow, orange, then red as it rises. Changes show within a second.");
            VerboseLog = Config.Bind("3. Diagnostics", "Log layout decisions", true,
                "Write one line to BepInEx\\LogOutput.log each time the inventory panel opens, saying which layout was used and why, " +
                "with open/close counts and effect handler counts for checking that nothing accumulates.");

            EventHandler onEnabled = (_, __) =>
            {
                if (!Enabled.Value) HealthColumn.EndCurrent();
                else InPlaceHealth.Exit();   // the key is off while the column is on
            };
            EventHandler onFrame = (_, __) => HealthColumn.ApplyDecorationsToCurrent();
            Enabled.SettingChanged += onEnabled;
            ColumnFrame.SettingChanged += onFrame;
            _teardown.Add(() => Enabled.SettingChanged -= onEnabled);
            _teardown.Add(() => ColumnFrame.SettingChanged -= onFrame);

            _harmony = new Harmony(PluginGuid);
            try
            {
                InventoryPatches.Apply(_harmony);
                try
                {
                    Temperature.Apply(_harmony);
                }
                catch (Exception e)
                {
                    Log.LogWarning($"Temperature colours could not be applied; the temperature keeps its usual colour. {e}");
                }
                try
                {
                    BackpackGunSlotCompat.Apply(_harmony);
                }
                catch (Exception e)
                {
                    Log.LogWarning($"BackpackGunSlot compatibility could not be applied; its ON PACK slot may not show on the Health tab. {e}");
                }
                // Teardown runs in reverse: the column is dismantled before the hooks come off.
                _teardown.Add(_harmony.UnpatchSelf);
                _teardown.Add(HealthColumn.TearDown);
                _active = true;
                Log.LogInfo($"{PluginName} {PluginVersion} loaded.");
            }
            catch (Exception e)
            {
                _harmony.UnpatchSelf();
                Log.LogError($"{PluginName} {PluginVersion} could not hook the inventory screen and is off; the game is unchanged. {e}");
            }
        }

        private void Update()
        {
            if (_active) HealthKey.Poll();   // one bool check unless your own raid inventory is open
        }

        private void LateUpdate()
        {
            if (_active) HealthColumn.PumpRefresh();   // one bool check unless a loot panel just toggled
        }

        private void OnDestroy()
        {
            _active = false;
            _teardown.Run(Logger);
        }
    }
}
