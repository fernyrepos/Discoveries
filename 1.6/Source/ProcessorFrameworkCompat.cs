using System.Collections.Generic;
using HarmonyLib;
using Verse;
namespace Discoveries
{
    [StaticConstructorOnStartup]
    public static class ProcessorFrameworkCompat
    {
        private static List<Thing> captured;

        static ProcessorFrameworkCompat()
        {
            var compType = AccessTools.TypeByName("ProcessorFramework.CompProcessor");
            var takeOut = compType == null ? null : AccessTools.Method(compType, "TakeOutProduct");
            var makeThing = AccessTools.Method(typeof(ThingMaker), nameof(ThingMaker.MakeThing), new[] { typeof(ThingDef), typeof(ThingDef) });
            if (takeOut == null || makeThing == null)
            {
                return;
            }
            var harmony = new Harmony("ferny.Discoveries.ProcessorFramework");
            harmony.Patch(takeOut,
                prefix: new HarmonyMethod(typeof(ProcessorFrameworkCompat), nameof(BeginCapture)),
                finalizer: new HarmonyMethod(typeof(ProcessorFrameworkCompat), nameof(EndCapture)));
            harmony.Patch(makeThing, postfix: new HarmonyMethod(typeof(ProcessorFrameworkCompat), nameof(Capture)));
        }

        public static void BeginCapture()
        {
            captured = new List<Thing>();
        }

        public static void Capture(Thing __result)
        {
            if (captured != null && __result != null)
            {
                captured.Add(__result);
            }
        }

        public static void EndCapture()
        {
            var things = captured;
            captured = null;
            if (things == null) return;
            var seen = new HashSet<ThingDef>();
            var anyDiscovery = false;
            foreach (var thing in things)
            {
                if (!seen.Add(thing.def)) continue;
                if (DiscoveryTracker.TryDiscover(thing))
                {
                    anyDiscovery = true;
                }
            }
            if (anyDiscovery)
            {
                DiscoveryQueue.TryShowNext();
            }
        }
    }
}
