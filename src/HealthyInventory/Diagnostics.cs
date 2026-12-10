using System;
using System.Reflection;
using EFT.HealthSystem;

namespace HealthyInventory
{
    /// <summary>
    /// Counts the handlers on the health controller's effect events, for the verbose log. Runs once
    /// per open, never per frame. On SPT 5 (IL2CPP) every controller class exposes the backing
    /// delegates as EffectStartedEventField / EffectRemovedEventField properties.
    /// </summary>
    internal static class Diagnostics
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        internal static string HandlerSummary(IHealthController health)
        {
            if (health == null) return "No health controller.";
            try
            {
                int s = Count(health, "EffectStartedEventField");
                int r = Count(health, "EffectRemovedEventField");
                if (s < 0 && r < 0) return "Effect handler counts unavailable for " + health.GetType().Name + ".";
                return $"Effect handlers: started {s}, removed {r}.";
            }
            catch (Exception e)
            {
                return "Effect handler count failed: " + e.GetType().Name;
            }
        }

        private static int Count(object target, string property)
        {
            PropertyInfo p = target.GetType().GetProperty(property, Instance);
            if (p == null) return -1;
            var d = p.GetValue(target) as Il2CppSystem.Delegate;
            return d == null ? 0 : d.GetInvocationList().Length;
        }
    }
}
