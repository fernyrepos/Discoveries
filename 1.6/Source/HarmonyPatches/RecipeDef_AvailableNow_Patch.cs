using HarmonyLib;
using Verse;
namespace Discoveries
{
    [HarmonyPatch(typeof(RecipeDef), nameof(RecipeDef.AvailableNow), MethodType.Getter)]
    public static class RecipeDef_AvailableNow_Patch
    {
        public static void Postfix(RecipeDef __instance, ref bool __result)
        {
            if (__result && DiscoveryTracker.IsRecipeLockedByDiscovery(__instance))
            {
                __result = false;
            }
        }
    }
}
