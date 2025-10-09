using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using RoyaltyExpanded;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using Verse.Grammar;
using VFEEmpire;

namespace RoyaltyExpanded
{
    public class QuestNode_Root_RenounceTitle : QuestNode
    {

        private static readonly SimpleCurve pointAdjust = new SimpleCurve()
            {
                new CurvePoint(35f, 850f),
                new CurvePoint(400f, 1000f),
                new CurvePoint(1000f, 1000f),
                new CurvePoint(2000f, 1200f),
                new CurvePoint(3000f, 1400f),
                new CurvePoint(5000f, 1800f),
                new CurvePoint(10000f, 2000f)
            };


        private static readonly FloatRange timeLimitDays = new FloatRange(2f, 5f);

        public static Quest TriggerQuest(Pawn triggeringPawn)
        {
            Log.Message("[RoyaltyExpanded] First Baron title achieved. Triggering renouce quest.");

            var slate = new Slate();

            // Prepare all the data the quest will need
            var timeoutTime = (int)(timeLimitDays.RandomInRange * 1f); // 60k ticks per day

            slate.Set("askerFactionName", RivalHouse.getRivalHouse().NameColored);
            slate.Set("baron", Current.Game.GetComponent<GameComponent_TitleTracker>().baronPawn);
            slate.Set("mapParent", triggeringPawn.Map.Parent); // Use MapParent for quests
            slate.Set("timeoutTime", timeoutTime);
            slate.Set("points", 500f); // Pass points in the slate

            // Generate the quest. The game will now automatically call RunInt() below.
            Quest quest = QuestUtility.GenerateQuestAndMakeAvailable(
                DefsOfRoyaltyExpanded.RoyaltyExpanded_RenounceTitleQuest,
                slate);

            if (quest != null)
            {
                QuestUtility.SendLetterQuestAvailable(quest);
            }

            return quest;
        }

        // THIS IS WHERE THE QUEST LOGIC NOW LIVES
        protected override void RunInt()
        {
            // Get the static QuestGen and Slate instances
            Slate slate = QuestGen.slate;
            Quest quest = QuestGen.quest;

            // Retrieve the variables we set in TriggerQuest
            int timeoutTime = slate.Get<int>("timeoutTime");
            MapParent mapParent = slate.Get<MapParent>("mapParent");
            float points = slate.Get<float>("points");
            Faction rivalFaction = RivalHouse.getRivalHouse();

            // Use the QuestGen "Delay" tool
            
            QuestGen.quest.Delay(timeoutTime, () =>
            {
                // This code will run after the delay.
                // Use the QuestGen "Raid" tool.
                QuestGen.quest.Raid(mapParent, points, rivalFaction);

            }, QuestGen.slate.Get<string>("inSignal")); // This starts the timer when the quest begins
        }

        protected override bool TestRunInt(Slate slate)
        {
            var titleTracker = Current.Game.GetComponent<GameComponent_TitleTracker>();
            if (titleTracker == null || titleTracker.baronPawn == null || titleTracker.baronPawn.Dead)
            {
                return false;
            }
            // Ensure the rival house exists
            if (RivalHouse.getRivalHouse() == null)
            {
                return false;
            }

            return true;
        }
    }
}


    class QuestPart_DelayTillRaid: QuestPart_Delay
    {

        
        public Faction faction;

        public Quest quest;

        public MapParent map;

        public QuestPart_DelayTillRaid(int delayTicks)
        {
            this.delayTicks = delayTicks;
        }

        protected override void Complete(SignalArgs signalArgs)
        {
            Log.Message("RAID INCOMING!!!!!!!!");
            quest.Raid(map, quest.points, faction);

            base.Complete(signalArgs);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref faction, "faction");
            Scribe_References.Look(ref map, "map");
            Scribe_References.Look(ref quest, "quest");
        }

    
}
