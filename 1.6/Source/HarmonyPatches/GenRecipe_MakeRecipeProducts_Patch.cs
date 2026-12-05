using System.Collections.Generic;
using HarmonyLib;
using Verse;
namespace Discoveries
{
    [HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
    public static class GenRecipe_MakeRecipeProducts_Patch
    {
        public static IEnumerable<Thing> Postfix(IEnumerable<Thing> __result)
        {
            foreach (var product in __result)
            {
                DiscoveryTracker.DiscoverCraftedProduct(product);
                yield return product;
            }
        }
    }
}
