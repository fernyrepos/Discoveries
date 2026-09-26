using System.Collections;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
namespace Discoveries
{
    [StaticConstructorOnStartup]
    public static class NiceBillTabCompat
    {
        private static FieldInfo recipeField;
        private static FieldInfo lastSelTableField;

        static NiceBillTabCompat()
        {
            var utilsType = AccessTools.TypeByName("NiceBillTab.Utils");
            var holderType = AccessTools.TypeByName("NiceBillTab.RecipeHolder");
            var drawerType = AccessTools.TypeByName("NiceBillTab.TabBillsDrawer");
            if (utilsType == null || holderType == null || drawerType == null)
            {
                return;
            }
            var getAvailableRecipes = AccessTools.Method(utilsType, "GetAvailableRecipes", new[] { typeof(Building_WorkTable) });
            recipeField = AccessTools.Field(holderType, "recipe");
            lastSelTableField = AccessTools.Field(drawerType, "LastSelTable");
            if (getAvailableRecipes == null || recipeField == null)
            {
                return;
            }
            new Harmony("ferny.Discoveries.NiceBillTab").Patch(getAvailableRecipes, postfix: new HarmonyMethod(typeof(NiceBillTabCompat), nameof(RemoveLockedRecipes)));
        }

        public static void RemoveLockedRecipes(object __result)
        {
            if (__result is not IList holders)
            {
                return;
            }
            for (int i = holders.Count - 1; i >= 0; i--)
            {
                if (recipeField.GetValue(holders[i]) is RecipeDef recipe && DiscoveryTracker.IsRecipeLockedByDiscovery(recipe))
                {
                    holders.RemoveAt(i);
                }
            }
        }

        public static void InvalidateRecipeLists()
        {
            lastSelTableField?.SetValue(null, null);
        }
    }
}
