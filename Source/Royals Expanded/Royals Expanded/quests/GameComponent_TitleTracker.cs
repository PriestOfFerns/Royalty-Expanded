using RimWorld;
using RimWorld.QuestGen;
using Verse;
using VFEEmpire;

namespace RoyaltyExpanded
{
    public class GameComponent_TitleTracker : GameComponent
    {

        public static GameComponent_TitleTracker Instance;
        // This flag is saved and ensures the quest only triggers once.
        private bool firstBaronQuestTriggered = false;

        // References to track the active quest and the pawn who triggered it.
        private Quest currentQuest = null;
        public Pawn baronPawn = null;


        public GameComponent_TitleTracker(Game game) => Instance = this;

        // --- NEW HARMONY INTEGRATION METHODS ---

        // STATIC ENTRY POINT: Called by the Harmony patch whenever a pawn's title changes.
        public static void NotifyPawnGainedTitle(Pawn pawn)
        {
            // Ensure the component is ready before accessing it.
            if (!pawn.IsColonist) return;
            if (Current.Game == null) return;
            
            var tracker = Current.Game.GetComponent<GameComponent_TitleTracker>();
            if (tracker == null) return;
            if (Faction.OfEmpire == null) return;

            // Delegate the triggering logic to the instance method
            tracker.TryTriggerFirstBaronQuestFromPatch(pawn);
        }

        public static void NotifyPawnLostTitle(Pawn pawn)
        {
            // Ensure the component is ready before accessing it.
            if (Current.Game == null) return;

            var tracker = Current.Game.GetComponent<GameComponent_TitleTracker>();
            if (tracker == null) return;

            // Delegate the triggering logic to the instance method
            tracker.HandleTitleRenounced(pawn);
        }

        // INSTANCE LOGIC: Contains the actual logic to check if the quest should fire.
        private void TryTriggerFirstBaronQuestFromPatch(Pawn pawn)
        {
            // Check if title is baron or above
            if (pawn.GetCurrentTitleSeniorityIn(Faction.OfEmpire) < 500) return;

            // If the quest has already been triggered, we stop.
            if (firstBaronQuestTriggered) return;
            
            TriggerFirstBaronQuest(pawn);
  
        }


        // Handles the quest generation and sends the notification.
        private void TriggerFirstBaronQuest(Pawn triggeringPawn)
        {
            // Set the flag immediately to prevent re-triggering.
            firstBaronQuestTriggered = true;
            
            // Save the generated quest and the pawn who triggered it.
            currentQuest = QuestNode_Root_RenounceTitle.TriggerQuest(triggeringPawn);
            baronPawn = triggeringPawn;

            // You can add additional quest parameters here if needed.
        }

        // Handles the automatic failure of the quest when the required title is lost.
        private void HandleTitleRenounced(Pawn triggeringPawn)
        {
            if (triggeringPawn != baronPawn) return;

            Log.Message($"[Royalty Expanded] Baron title lost by {baronPawn.NameShortColored}. Ending renouncement quest.");

            // End the quest as failed. This will fire any failure consequences defined in the QuestScriptDef.
            currentQuest.End(QuestEndOutcome.Unknown, true,true);

            // Clear references. Note: firstBaronQuestTriggered remains TRUE to prevent future triggers.
            currentQuest = null;
            baronPawn = null;
        }

        // Saves the state of the component.
        public override void ExposeData()
        {
            Scribe_Values.Look(ref firstBaronQuestTriggered, "firstBaronQuestTriggered", false);
            Scribe_References.Look(ref currentQuest, "currentQuest");
            Scribe_References.Look(ref baronPawn, "baronPawn");


        }
    }
}
