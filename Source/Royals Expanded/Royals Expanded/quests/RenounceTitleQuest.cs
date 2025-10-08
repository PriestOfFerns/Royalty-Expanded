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
            Log.Message("[RoyaltyExpanded] First Baron title achieved. Triggering initial governance quest.");

            var slate = new Slate();

            slate.Set("askerFactionName", RivalHouse.getRivalHouse().NameColored);
            slate.Set("baron", Current.Game.GetComponent<GameComponent_TitleTracker>().baronPawn);
            slate.Set("map", triggeringPawn.Map);

            var timeoutTime = (int)(timeLimitDays.RandomInRange * 100);
            slate.Set("timeoutTime", timeoutTime);

            // Generate the quest using the defined QuestScriptDef.
            Quest quest = QuestUtility.GenerateQuestAndMakeAvailable(
                DefsOfRoyaltyExpanded.RoyaltyExpanded_RenounceTitleQuest,
                slate);

            quest.points = 500f;

            var delayPart = new QuestPart_DelayTillRaid(timeoutTime);
            delayPart.quest = quest;
            delayPart.map = triggeringPawn.Map.Parent;
            delayPart.faction = RivalHouse.getRivalHouse();
            
            quest.AddPart(delayPart);
            quest.SignalPass(null,quest.InitiateSignal);



            QuestUtility.SendLetterQuestAvailable(quest);

            return quest;

        }

        protected override void RunInt()
        {
           // This is all handled in [GameComponent_TitleTracker.cs]
        }

  
        protected override bool TestRunInt(Slate slate)
        {
            var titleTracker = Current.Game.GetComponent<GameComponent_TitleTracker>();
            if (titleTracker == null) return false;
            if (titleTracker.baronPawn == null) return false;
            if (titleTracker.baronPawn.Dead) return false;

            return true;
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
}
