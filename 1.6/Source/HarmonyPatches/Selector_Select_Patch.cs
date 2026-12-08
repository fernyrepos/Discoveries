using HarmonyLib;
using RimWorld;
using Verse;
using Verse.Sound;
namespace Discoveries
{
    [HarmonyPatch(typeof(Selector), nameof(Selector.Select))]
    public static class Selector_Select_Patch
    {
        public static bool showPending;
        public static void Postfix(Selector __instance, object obj)
        {
            if (obj is Thing thing && __instance.IsSelected(thing))
            {
                if (DiscoveryTracker.TryDiscover(thing, true))
                {
                    // Callers of Select may still read the selection, so clear it on the next update.
                    showPending = true;
                }
            }
        }
    }

    [HarmonyPatch(typeof(Game), nameof(Game.UpdatePlay))]
    public static class Game_UpdatePlay_Patch
    {
        public static void Postfix()
        {
            if (Selector_Select_Patch.showPending)
            {
                Selector_Select_Patch.showPending = false;
                Find.Selector.ClearSelection();
                DiscoveryQueue.TryShowNext();
            }
        }
    }
}
