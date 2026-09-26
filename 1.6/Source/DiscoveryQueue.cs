using System;
using System.Collections.Generic;
using Verse;
using Verse.Sound;
namespace Discoveries
{
    public static class DiscoveryQueue
    {
        private static Queue<Action> windowQueue = new Queue<Action>();
        private static Queue<Action> unlockQueue = new Queue<Action>();
        private static Thing thingToReselect;
        public static void StartDiscoverySequence(Thing thing)
        {
            thingToReselect = thing;
        }
        public static void EnqueueDiscovery(Def def, Thing context = null)
        {
            windowQueue.Enqueue(() =>
            {
                DefsOf.Disc_Discovery.PlayOneShotOnCamera();
                Find.WindowStack.Add(new Window_Discovery(def, context));
            });
        }
        public static void EnqueueUnlocks(List<DiscoveryUnlock> unlocks)
        {
            unlockQueue.Enqueue(() =>
            {
                DefsOf.Disc_ResearchUnlock.PlayOneShotOnCamera();
                Find.WindowStack.Add(new Window_Unlocks(unlocks));
            });
        }
        public static void ClearQueue()
        {
            windowQueue.Clear();
            unlockQueue.Clear();
        }
        public static void TryShowNext()
        {
            if (unlockQueue.Count > 0)
            {
                var action = unlockQueue.Dequeue();
                action();
            }
            else if (windowQueue.Count > 0)
            {
                var action = windowQueue.Dequeue();
                action();
            }
            else if (thingToReselect != null)
            {
                Find.Selector.Select(thingToReselect);
                thingToReselect = null;
            }
        }
    }
}
