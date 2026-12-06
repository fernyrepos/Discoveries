using HarmonyLib;
using UnityEngine;
using Verse;
namespace Discoveries
{
    public class DiscoveriesMod : Mod
    {
        public static DiscoverySettings settings;
        public DiscoveriesMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<DiscoverySettings>();
            new Harmony("ferny.Discoveries").PatchAll(System.Reflection.Assembly.GetExecutingAssembly());
        }
        public override string SettingsCategory() => Content.Name;

        public override void WriteSettings()
        {
            base.WriteSettings();
            DiscoveryTracker.BuildDiscoveryCache();
            NiceBillTabCompat.InvalidateRecipeLists();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.CheckboxLabeled("Disc_EnableDiscoverySystem".Translate(), ref settings.discoveryEnabled);
            listing.CheckboxLabeled("Disc_EnableDiscoveryForThings".Translate(), ref settings.enableDiscoveryForThings);
            listing.CheckboxLabeled("Disc_EnableDiscoveryForPawns".Translate(), ref settings.enableDiscoveryForPawns);
            listing.CheckboxLabeled("Disc_ExcludeStartingScenario".Translate(), ref settings.excludeStartingScenario);
            listing.CheckboxLabeled("Disc_ExcludeStartingXenotypes".Translate(), ref settings.excludeStartingXenotypes);
            listing.CheckboxLabeled("Disc_ExcludeStartingAnimals".Translate(), ref settings.excludeStartingAnimals);
            listing.CheckboxLabeled("Disc_ObscureUnavailableResearch".Translate(), ref settings.obscureUnavailableResearch);
            listing.CheckboxLabeled("Disc_ObscureHigherTechLevel".Translate(), ref settings.obscureHigherTechLevel);
            listing.CheckboxLabeled("Disc_DisplayOnlyUnlocks".Translate(), ref settings.displayOnlyUnlocks);
            listing.CheckboxLabeled("Disc_DisableResearchUnlockSystem".Translate(), ref settings.disableResearchUnlockSystem);
            listing.CheckboxLabeled("Disc_PauseAfterDiscoveryClose".Translate(), ref settings.pauseAfterDiscoveryClose);
            listing.CheckboxLabeled("Disc_HideRecipesWithUndiscoveredIngredients".Translate(), ref settings.hideRecipesWithUndiscoveredIngredients, "Disc_HideRecipesWithUndiscoveredIngredientsTip".Translate());
            listing.CheckboxLabeled("Disc_SaveToClient".Translate(), ref settings.saveToClient);
            listing.Gap();
            var muteLabel = settings.muteDays == 0 ? "Disc_MuteDays_Off".Translate() : "Disc_MuteDays_On".Translate(settings.muteDays);
            listing.Label(muteLabel);
            var muteDaysFloat = listing.Slider(settings.muteDays, 0f, 30f);
            settings.muteDays = Mathf.RoundToInt(muteDaysFloat);
            listing.Gap();

            var snoozeLabel = DiscoveryTracker.IsSnoozed ? "Disc_CancelSnooze_On".Translate() : "Disc_CancelSnooze_Off".Translate();
            if (listing.ButtonText(snoozeLabel))
            {
                DiscoveryTracker.CancelSnooze();
            }
            listing.Gap();

            if (listing.ButtonText("Disc_ResetSaveFile".Translate()))
            {
                if (!settings.saveToClient)
                {
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("Disc_ConfirmResetSaveFile".Translate(), delegate
                    {
                        DiscoveryTracker.Reset();
                                }));
                }
            }
            if (listing.ButtonText("Disc_ResetClient".Translate()))
            {
                if (settings.saveToClient)
                {
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("Disc_ConfirmResetClient".Translate(), delegate
                    {
                        DiscoveryTracker.Reset();
                                }));
                }
            }
            listing.End();
            base.DoSettingsWindowContents(inRect);
        }
    }
}
