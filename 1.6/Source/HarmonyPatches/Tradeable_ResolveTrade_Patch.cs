using HarmonyLib;
using RimWorld;
namespace Discoveries
{
    [HarmonyPatch(typeof(Tradeable), nameof(Tradeable.ResolveTrade))]
    public static class Tradeable_ResolveTrade_Patch
    {
        public static void Prefix(Tradeable __instance)
        {
            DiscoveryTracker.DiscoverBoughtItems(__instance);
        }
    }

    [HarmonyPatch(typeof(Tradeable_Pawn), nameof(Tradeable_Pawn.ResolveTrade))]
    public static class TradeablePawn_ResolveTrade_Patch
    {
        public static void Prefix(Tradeable_Pawn __instance)
        {
            DiscoveryTracker.DiscoverBoughtItems(__instance);
        }
    }
}
