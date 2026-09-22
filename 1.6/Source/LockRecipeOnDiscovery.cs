using System.Collections.Generic;
using Verse;
namespace Discoveries
{
    public class LockRecipeOnDiscovery : DefModExtension
    {
        public List<string> things;
        public List<string> xenotypes;
        public List<string> factions;
        public bool requireAll = false;

        public bool IsSatisfied()
        {
            var total = 0;
            var found = 0;
            Count(things, DiscoveryTracker.discoveredThingDefNames, ref total, ref found);
            Count(xenotypes, DiscoveryTracker.discoveredXenotypeDefNames, ref total, ref found);
            Count(factions, DiscoveryTracker.discoveredFactionDefNames, ref total, ref found);
            if (total == 0) return true;
            return requireAll ? found == total : found > 0;
        }

        private static void Count(List<string> required, HashSet<string> discovered, ref int total, ref int found)
        {
            if (required == null) return;
            foreach (var name in required)
            {
                total++;
                if (discovered.Contains(name)) found++;
            }
        }
    }
}
