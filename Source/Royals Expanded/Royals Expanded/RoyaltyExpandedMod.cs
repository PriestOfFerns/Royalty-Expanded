using HarmonyLib;
using RimWorld;
using Verse;

namespace RoyaltyExpanded
{
    // The Static constructor automatically runs when the game loads the mod.
    [StaticConstructorOnStartup]
    public static class RATT_HarmonyPatches
    {
        static RATT_HarmonyPatches()
        {
            // Initialize the Harmony instance with a unique ID for your mod.
            var harmony = new Harmony("priestoffern.royaltyexpanded");

            // Apply all patches defined in this assembly.
            harmony.PatchAll();
            Log.Message("[RoyaltyExpanded] Harmony patches initialized.");
        }
    }

    // Harmony patch class targeting the method that sets a pawn's title.
    // We use SetTitle as it is called whenever a title is granted, upgraded, or renounced.
    [HarmonyPatch(typeof(Pawn_RoyaltyTracker), "SetTitle")]
    public static class PawnRoyaltyTracker_SetTitle_Patch
    {
        // Postfix runs after the original method (SetTitle) has executed.
        // The __instance argument gives us the Pawn_RoyaltyTracker, and Title is the title being set.
        public static void Postfix(Pawn_RoyaltyTracker __instance)
        {
            // Get the Pawn associated with this RoyaltyTracker instance.
            Pawn pawn = Traverse.Create(__instance).Field("pawn").GetValue<Pawn>();

            // Call the static notification method in our GameComponent.
            GameComponent_TitleTracker.NotifyPawnGainedTitle(pawn);
        }
    }

    [HarmonyPatch(typeof(Pawn_RoyaltyTracker), "ReduceTitle")]
    public static class PawnRoyaltyTracker_ReduceTitle_Patch
    {
        // Postfix runs after the original method (SetTitle) has executed.
        // The __instance argument gives us the Pawn_RoyaltyTracker, and Title is the title being set.
        public static void Postfix(Pawn_RoyaltyTracker __instance)
        {
            // Get the Pawn associated with this RoyaltyTracker instance.
            Pawn pawn = Traverse.Create(__instance).Field("pawn").GetValue<Pawn>();

            // Call the static notification method in our GameComponent.
            GameComponent_TitleTracker.NotifyPawnGainedTitle(pawn);
        }
    }
}
