using Verse;
namespace Discoveries
{
    public class DiscoveryUnlock
    {
        public Def def;
        public bool obscured;
        public DiscoveryUnlock(Def def, bool obscured)
        {
            this.def = def;
            this.obscured = obscured;
        }
    }
}
