using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.Sound;
namespace Discoveries
{
    [HotSwappable]
    [StaticConstructorOnStartup]
    public static class DiscoveryTracker
    {
        public static HashSet<string> discoveredThingDefNames = new HashSet<string>();
        public static HashSet<string> discoveredXenotypeDefNames = new HashSet<string>();
        public static HashSet<string> discoveredCustomXenotypes = new HashSet<string>();
        public static HashSet<string> discoveredResearchProjectDefNames = new HashSet<string>();
        public static HashSet<string> discoveredFactionDefNames = new HashSet<string>();
        public static int snoozeUntilTick = 0;
        private static HashSet<ResearchProjectDef> lockedResearchCache = new HashSet<ResearchProjectDef>();
        static DiscoveryTracker()
        {
            EnsureNotNull();
            BuildDiscoveryCache();
        }
        public static void BuildDiscoveryCache()
        {
            lockedResearchCache.Clear();
            foreach (var thingDef in DefDatabase<ThingDef>.AllDefs)
            {
                foreach (var extension in thingDef.modExtensions?.OfType<UnlockResearchOnDiscovery>() ?? Enumerable.Empty<UnlockResearchOnDiscovery>())
                {
                    foreach (var project in extension.GetProjects())
                    {
                        if (project != null) lockedResearchCache.Add(project);
                    }
                }
            }
            foreach (var factionDef in DefDatabase<FactionDef>.AllDefs)
            {
                if (factionDef.HasModExtension<ExcludeFromDiscoveries>()) continue;
                foreach (var extension in factionDef.modExtensions?.OfType<UnlockResearchOnDiscovery>() ?? Enumerable.Empty<UnlockResearchOnDiscovery>())
                {
                    foreach (var project in extension.GetProjects())
                    {
                        if (project != null) lockedResearchCache.Add(project);
                    }
                }
            }
            foreach (var xenoDef in DefDatabase<XenotypeDef>.AllDefs)
            {
                if (xenoDef.HasModExtension<ExcludeFromDiscoveries>()) continue;
                foreach (var extension in xenoDef.modExtensions?.OfType<UnlockResearchOnDiscovery>() ?? Enumerable.Empty<UnlockResearchOnDiscovery>())
                {
                    foreach (var project in extension.GetProjects())
                    {
                        if (project != null) lockedResearchCache.Add(project);
                    }
                }
            }
        }
        public static bool IsDiscovered(Thing thing)
        {
            if (discoveredThingDefNames is null)
            {
                EnsureNotNull();
            }
            if (thing is Pawn pawn && pawn.RaceProps.Humanlike)
            {
                return IsXenotypeDiscovered(pawn);
            }
            else
            {
                return discoveredThingDefNames.Contains(thing.def.defName);
            }
        }
        public static bool IsDiscovered(FactionDef factionDef)
        {
            return discoveredFactionDefNames.Contains(factionDef.defName);
        }
        private static bool IsXenotypeDiscovered(Pawn pawn)
        {
            if (pawn.genes == null) return true;
            if (pawn.genes.Xenotype != null)
            {
                return discoveredXenotypeDefNames.Contains(pawn.genes.Xenotype.defName);
            }
            else if (!pawn.genes.xenotypeName.NullOrEmpty())
            {
                return discoveredCustomXenotypes.Contains(pawn.genes.xenotypeName);
            }
            return true;
        }
        public static void MarkDiscovered(Thing thing)
        {
            if (thing is Pawn pawn && pawn.RaceProps.Humanlike)
            {
                MarkXenotypeDiscovered(pawn);
            }
            else
            {
                discoveredThingDefNames.Add(thing.def.defName);
                ClientPersistence.MarkDirty();
            }
        }
        public static void MarkDiscovered(FactionDef factionDef)
        {
            discoveredFactionDefNames.Add(factionDef.defName);
            ClientPersistence.MarkDirty();
        }
        private static void MarkXenotypeDiscovered(Pawn pawn)
        {
            if (pawn.genes == null) return;
            if (pawn.genes.Xenotype != null)
            {
                discoveredXenotypeDefNames.Add(pawn.genes.Xenotype.defName);
                ClientPersistence.MarkDirty();
            }
            else if (!pawn.genes.xenotypeName.NullOrEmpty())
            {
                discoveredCustomXenotypes.Add(pawn.genes.xenotypeName);
                ClientPersistence.MarkDirty();
            }
        }
        public static void MarkStartingThingsDiscovered(List<Thing> startingThings)
        {
            if (!DiscoveriesMod.settings.excludeStartingScenario) return;
            foreach (var pawn in Find.GameInitData.startingAndOptionalPawns)
            {
                if (startingThings.Contains(pawn) is false)
                {
                    startingThings.Add(pawn);
                }
            }
            foreach (Thing thing in startingThings)
            {
                if (thing is Pawn pawn)
                {
                    if (pawn.RaceProps.Animal && !DiscoveriesMod.settings.excludeStartingAnimals)
                        continue;
                    if (pawn.RaceProps.Humanlike && !DiscoveriesMod.settings.excludeStartingXenotypes)
                        continue;
                }
                MarkDiscovered(thing);
                UnlockResearchForThing(thing, showMessage: false);
            }
        }
        public static bool IsResearchDiscovered(ResearchProjectDef research)
        {
            return research.IsFinished || discoveredResearchProjectDefNames.Contains(research.defName);
        }
        public static void MarkResearchDiscovered(ResearchProjectDef research)
        {
            discoveredResearchProjectDefNames.Add(research.defName);
            ClientPersistence.MarkDirty();
        }

        public static bool HasDiscoveryRequirement(ResearchProjectDef research)
        {
            return lockedResearchCache.Contains(research);
        }
        public static bool HasUndiscoveredResearchUnlock(Def def)
        {
            foreach (var extension in def.modExtensions?.OfType<UnlockResearchOnDiscovery>() ?? Enumerable.Empty<UnlockResearchOnDiscovery>())
            {
                foreach (var project in extension.GetProjects())
                {
                    if (project != null && !IsResearchDiscovered(project))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
        public static bool IsMuted()
        {
            if (Current.ProgramState != ProgramState.Playing) return false;
            if (IsSnoozed) return true;
            if (DiscoveriesMod.settings.muteDays > 0)
            {
                return Find.TickManager.TicksGame < DiscoveriesMod.settings.muteDays * GenDate.TicksPerDay;
            }
            return false;
        }
        public static bool IsSnoozed => Current.ProgramState == ProgramState.Playing && Find.TickManager.TicksGame < snoozeUntilTick;
        public static void Snooze(int ticks)
        {
            snoozeUntilTick = Find.TickManager.TicksGame + ticks;
        }
        public static void CancelSnooze()
        {
            snoozeUntilTick = 0;
        }
        public static bool TryDiscover(Thing thing, bool selectAfter = false)
        {
            if (!DiscoveriesMod.settings.discoveryEnabled) return false;
            var anyDiscovery = false;
            var discoveryThing = GetDiscoveryThing(thing);
            if (!IsDiscovered(discoveryThing) && !ShouldExcludeThing(discoveryThing))
            {
                Def targetDef = discoveryThing.def;
                if (discoveryThing is Pawn p && p.genes?.Xenotype != null)
                {
                    targetDef = p.genes.Xenotype;
                }
                var lockedRecipesBefore = SnapshotLockedRecipes();
                MarkDiscovered(discoveryThing);
                RecordUnlockedRecipes(targetDef, lockedRecipesBefore);
                var showPopup = !DiscoveriesMod.settings.displayOnlyUnlocks || HasUndiscoveredResearchUnlock(targetDef) || HasPendingRecipeUnlocks(targetDef);
                if (showPopup && !IsMuted())
                {
                    DiscoveryQueue.EnqueueDiscovery(targetDef, discoveryThing);
                    anyDiscovery = true;
                }
                else if (CheckAndQueueUnlocksFor(targetDef, IsMuted()))
                {
                    anyDiscovery = true;
                }
            }
            if (discoveryThing.Faction != null && discoveryThing.Faction.def != null)
            {
                var factionDef = discoveryThing.Faction.def;
                if (!IsDiscovered(factionDef))
                {
                    if (!discoveryThing.Faction.IsPlayer && !factionDef.HasModExtension<ExcludeFromDiscoveries>())
                    {
                        var lockedRecipesBefore = SnapshotLockedRecipes();
                        MarkDiscovered(factionDef);
                        RecordUnlockedRecipes(factionDef, lockedRecipesBefore);
                        var isUntextured = factionDef.factionIconPath.NullOrEmpty();
                        var showPopup = !isUntextured && (!DiscoveriesMod.settings.displayOnlyUnlocks || HasUndiscoveredResearchUnlock(factionDef) || HasPendingRecipeUnlocks(factionDef));
                        if (showPopup && !IsMuted())
                        {
                            DiscoveryQueue.EnqueueDiscovery(factionDef, discoveryThing);
                            anyDiscovery = true;
                        }
                        else if (CheckAndQueueUnlocksFor(factionDef, IsMuted()))
                        {
                            anyDiscovery = true;
                        }
                    }
                }
            }
            if (anyDiscovery && selectAfter)
            {
                DiscoveryQueue.StartDiscoverySequence(discoveryThing);
            }
            return anyDiscovery;
        }
        public static void UnlockResearchForThing(Thing thing, bool showMessage = true)
        {
            foreach (var extension in thing.def.modExtensions?.OfType<UnlockResearchOnDiscovery>() ?? Enumerable.Empty<UnlockResearchOnDiscovery>())
            {
                foreach (var project in extension.GetProjects())
                {
                    if (project == null || IsResearchDiscovered(project))
                    {
                        continue;
                    }
                    MarkResearchDiscovered(project);
                    if (showMessage && !IsMuted())
                    {
                        DefsOf.Disc_ResearchUnlock.PlayOneShotOnCamera();
                        string message = ShouldObscureResearch(project) ? "Disc_ResearchUnlockedFuture".Translate() : "Disc_ResearchUnlocked".Translate(project.LabelCap);
                        Find.WindowStack.Add(new Window_Message(message));
                    }
                }
            }
        }
        public static bool CheckAndQueueUnlocksFor(Def discoveredDef, bool silent = false)
        {
            var unlocks = new List<DiscoveryUnlock>();
            foreach (var extension in discoveredDef.modExtensions?.OfType<UnlockResearchOnDiscovery>() ?? Enumerable.Empty<UnlockResearchOnDiscovery>())
            {
                foreach (var project in extension.GetProjects())
                {
                    if (!IsResearchDiscovered(project))
                    {
                        MarkResearchDiscovered(project);
                        unlocks.Add(new DiscoveryUnlock(project, ShouldObscureResearch(project)));
                    }
                }
            }
            if (pendingRecipeUnlocks.TryGetValue(discoveredDef, out var recipes))
            {
                pendingRecipeUnlocks.Remove(discoveredDef);
                foreach (var recipe in recipes)
                {
                    unlocks.Add(new DiscoveryUnlock(recipe, ShouldObscureRecipe(recipe)));
                }
            }
            if (unlocks.Count == 0 || silent || IsMuted())
            {
                return false;
            }
            DiscoveryQueue.EnqueueUnlocks(unlocks);
            return true;
        }

        private static Dictionary<Def, List<RecipeDef>> pendingRecipeUnlocks = new Dictionary<Def, List<RecipeDef>>();

        public static bool HasPendingRecipeUnlocks(Def def)
        {
            return pendingRecipeUnlocks.ContainsKey(def);
        }

        private static HashSet<RecipeDef> SnapshotLockedRecipes()
        {
            var locked = new HashSet<RecipeDef>();
            foreach (var recipe in DefDatabase<RecipeDef>.AllDefs)
            {
                if (IsRecipeLockedByDiscovery(recipe))
                {
                    locked.Add(recipe);
                }
            }
            return locked;
        }

        private static void RecordUnlockedRecipes(Def discoveredDef, HashSet<RecipeDef> lockedBefore)
        {
            var unlocked = lockedBefore
                .Where(recipe => !recipe.label.NullOrEmpty() && !IsRecipeLockedByDiscovery(recipe) && recipe.AllRecipeUsers.Any())
                .OrderBy(recipe => recipe.label)
                .ToList();
            if (unlocked.Count > 0)
            {
                pendingRecipeUnlocks[discoveredDef] = unlocked;
            }
            if (lockedBefore.Any(recipe => !IsRecipeLockedByDiscovery(recipe)))
            {
                NiceBillTabCompat.InvalidateRecipeLists();
            }
        }

        public static bool ShouldObscureRecipe(RecipeDef recipe)
        {
            if (!IsRecipeUserDiscovered(recipe))
            {
                return true;
            }
            if (recipe.researchPrerequisite != null && !recipe.researchPrerequisite.IsFinished && ShouldObscureResearch(recipe.researchPrerequisite))
            {
                return true;
            }
            if (recipe.researchPrerequisites != null)
            {
                foreach (var prerequisite in recipe.researchPrerequisites)
                {
                    if (!prerequisite.IsFinished && ShouldObscureResearch(prerequisite))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
        public static bool ShouldExcludeThing(Thing thing)
        {
            if (thing is Blueprint || thing is Frame || thing is MinifiedThing)
            {
                return true;
            }
            if (thing.def.HasModExtension<ExcludeFromDiscoveries>())
            {
                return true;
            }
            if (thing is Pawn)
            {
                if (!DiscoveriesMod.settings.enableDiscoveryForPawns)
                {
                    return true;
                }
            }
            else
            {
                if (!DiscoveriesMod.settings.enableDiscoveryForThings)
                {
                    return true;
                }
            }
            return false;
        }
        public static bool ShouldObscureResearch(ResearchProjectDef research)
        {
            if (DiscoveriesMod.settings.obscureUnavailableResearch && !research.PrerequisitesCompleted)
            {
                return true;
            }
            if (DiscoveriesMod.settings.obscureHigherTechLevel && research.techLevel > Faction.OfPlayer.def.techLevel)
            {
                return true;
            }
            return false;
        }
        public static void DiscoverHarvestedThing(Thing harvested)
        {
            if (harvested != null && TryDiscover(harvested))
            {
                DiscoveryQueue.TryShowNext();
            }
        }
        public static void DiscoverCraftedProduct(Thing product)
        {
            var discoveryThing = product is MinifiedThing minified ? minified.InnerThing : product;
            if (discoveryThing != null && TryDiscover(discoveryThing))
            {
                DiscoveryQueue.TryShowNext();
            }
        }
        public static void DiscoverBoughtItems(Tradeable tradeable)
        {
            if (tradeable.ActionToDo != TradeAction.PlayerBuys) return;
            var anyDiscovery = false;
            foreach (var thing in tradeable.thingsTrader)
            {
                var discoveryThing = thing is MinifiedThing minified ? minified.InnerThing : thing;
                if (discoveryThing != null && TryDiscover(discoveryThing))
                {
                    anyDiscovery = true;
                }
            }
            if (anyDiscovery)
            {
                DiscoveryQueue.TryShowNext();
            }
        }
        public static Thing GetDiscoveryThing(Thing thing)
        {
            if (thing is Corpse corpse && corpse.InnerPawn != null)
            {
                return corpse.InnerPawn;
            }
            return thing;
        }
        public static void ExposeData()
        {
            Scribe_Collections.Look(ref discoveredThingDefNames, "discoveredThingDefNames", LookMode.Value);
            Scribe_Collections.Look(ref discoveredXenotypeDefNames, "discoveredXenotypeDefNames", LookMode.Value);
            Scribe_Collections.Look(ref discoveredCustomXenotypes, "discoveredCustomXenotypes", LookMode.Value);
            Scribe_Collections.Look(ref discoveredResearchProjectDefNames, "discoveredResearchProjectDefNames", LookMode.Value);
            Scribe_Collections.Look(ref discoveredFactionDefNames, "discoveredFactionDefNames", LookMode.Value);
            EnsureNotNull();
        }

        public static void ExposeSnooze()
        {
            Scribe_Values.Look(ref snoozeUntilTick, "snoozeUntilTick", 0);
        }

        private static void EnsureNotNull()
        {
            discoveredThingDefNames ??= new HashSet<string>();
            discoveredXenotypeDefNames ??= new HashSet<string>();
            discoveredCustomXenotypes ??= new HashSet<string>();
            discoveredResearchProjectDefNames ??= new HashSet<string>();
            discoveredFactionDefNames ??= new HashSet<string>();
        }

        public static bool IsResearchLockedByDiscovery(ResearchProjectDef research)
        {
            if (!DiscoveriesMod.settings.discoveryEnabled || DiscoveriesMod.settings.disableResearchUnlockSystem)
            {
                return false;
            }
            return HasDiscoveryRequirement(research) && !IsResearchDiscovered(research);
        }

        private static Dictionary<RecipeDef, List<ThingDef[]>> recipeIngredientSlots = new Dictionary<RecipeDef, List<ThingDef[]>>();

        public static bool IsRecipeLockedByDiscovery(RecipeDef recipe)
        {
            var settings = DiscoveriesMod.settings;
            if (!settings.discoveryEnabled)
            {
                return false;
            }
            if (HasResearchPrerequisite(recipe))
            {
                return false;
            }
            var extension = recipe.GetModExtension<LockRecipeOnDiscovery>();
            if (extension != null && !extension.IsSatisfied())
            {
                return true;
            }
            return settings.hideRecipesWithUndiscoveredIngredients
                && settings.enableDiscoveryForThings
                && Current.ProgramState == ProgramState.Playing
                && HasUndiscoveredIngredients(recipe);
        }

        private static bool HasResearchPrerequisite(RecipeDef recipe)
        {
            if (recipe.researchPrerequisite != null)
            {
                return true;
            }
            if (recipe.researchPrerequisites != null && recipe.researchPrerequisites.Any())
            {
                return true;
            }
            return false;
        }

        private static bool HasUndiscoveredIngredients(RecipeDef recipe)
        {
            foreach (var slot in GetIngredientSlots(recipe))
            {
                if (slot.Length == 0) continue;
                var anyDiscovered = false;
                foreach (var def in slot)
                {
                    if (IsIngredientDiscovered(def))
                    {
                        anyDiscovered = true;
                        break;
                    }
                }
                if (!anyDiscovered) return true;
            }
            return false;
        }

        private static bool IsIngredientDiscovered(ThingDef def)
        {
            if (def.IsCorpse)
            {
                return IsCorpseSourceDiscovered(def);
            }
            return def.HasModExtension<ExcludeFromDiscoveries>() || discoveredThingDefNames.Contains(def.defName);
        }

        private static Dictionary<ThingDef, List<ThingDef>> corpseSources;

        private static bool IsCorpseSourceDiscovered(ThingDef corpseDef)
        {
            if (!DiscoveriesMod.settings.enableDiscoveryForPawns)
            {
                return true;
            }
            if (corpseSources == null)
            {
                corpseSources = new Dictionary<ThingDef, List<ThingDef>>();
                foreach (var thingDef in DefDatabase<ThingDef>.AllDefs)
                {
                    var corpse = thingDef.race?.corpseDef;
                    if (corpse == null) continue;
                    if (!corpseSources.TryGetValue(corpse, out var races))
                    {
                        races = new List<ThingDef>();
                        corpseSources[corpse] = races;
                    }
                    races.Add(thingDef);
                }
            }
            if (!corpseSources.TryGetValue(corpseDef, out var sources) || sources.Count == 0)
            {
                return true;
            }
            foreach (var race in sources)
            {
                if (race.race.Humanlike || race.HasModExtension<ExcludeFromDiscoveries>() || discoveredThingDefNames.Contains(race.defName))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsRecipeUserDiscovered(RecipeDef recipe)
        {
            var settings = DiscoveriesMod.settings;
            if (!settings.discoveryEnabled || !settings.enableDiscoveryForThings)
            {
                return true;
            }
            var anyUser = false;
            foreach (var user in recipe.AllRecipeUsers)
            {
                anyUser = true;
                if (user.race != null || user.HasModExtension<ExcludeFromDiscoveries>() || discoveredThingDefNames.Contains(user.defName))
                {
                    return true;
                }
            }
            return !anyUser;
        }

        private static List<ThingDef[]> GetIngredientSlots(RecipeDef recipe)
        {
            if (recipeIngredientSlots.TryGetValue(recipe, out var slots))
            {
                return slots;
            }
            slots = new List<ThingDef[]>();
            var fixedFilter = recipe.fixedIngredientFilter;
            foreach (var ingredient in recipe.ingredients)
            {
                var allowed = ingredient.filter.AllowedThingDefs.ToArray();
                if (fixedFilter != null)
                {
                    var narrowed = allowed.Where(def => fixedFilter.Allows(def)).ToArray();
                    if (narrowed.Length > 0)
                    {
                        allowed = narrowed;
                    }
                }
                slots.Add(allowed);
            }
            recipeIngredientSlots[recipe] = slots;
            return slots;
        }

        public static void Reset()
        {
            EnsureNotNull();
            pendingRecipeUnlocks.Clear();
            discoveredThingDefNames.Clear();
            discoveredXenotypeDefNames.Clear();
            discoveredCustomXenotypes.Clear();
            discoveredResearchProjectDefNames.Clear();
            discoveredFactionDefNames.Clear();
            ClientPersistence.MarkDirty();
        }
    }
}
