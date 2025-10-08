using RimWorld;
using Verse;

namespace RoyaltyExpanded
{
    internal class RivalHouse
    {
        public static Faction getRivalHouse() =>
            Find.FactionManager.FirstFactionOfDef(DefsOfRoyaltyExpanded.RoyaltyExpanded_RivalHouse);
    }
 
    
}
