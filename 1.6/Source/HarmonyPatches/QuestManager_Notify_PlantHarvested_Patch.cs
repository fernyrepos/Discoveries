using HarmonyLib;
using RimWorld;
using Verse;
namespace Discoveries
{
    [HarmonyPatch(typeof(QuestManager), nameof(QuestManager.Notify_PlantHarvested))]
    public static class QuestManager_Notify_PlantHarvested_Patch
    {
        public static void Postfix(Pawn worker, Thing harvested)
        {
            if (worker?.Faction != Faction.OfPlayer) return;
            DiscoveryTracker.DiscoverHarvestedThing(harvested);
        }
    }
}
