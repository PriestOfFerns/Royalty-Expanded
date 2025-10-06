using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using Verse.AI.Group;
using Verse.Noise;


public class PawnComp : WorldObjectComp
{
    private Pawn pawn;

    public void setPawn(Pawn pawn) { this.pawn = pawn; }

    public Pawn GetPawn() { return this.pawn; }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref pawn, "pawn");
    }
}

namespace RoyaltyExpanded
{

    [DefOf]
    public static class DefsOfRoyaltyExpanded
    {
        public static WorldObjectDef HuntingTripDef;
    }
     public class IncidentWorker_HuntingTrip : IncidentWorker
    {
        
       

        private static readonly IntRange TimeoutDaysRange = new IntRange(16, 20);

        private static readonly int minDist = 8;
        private static readonly int maxDist = 14;

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = QuestGen_Get.GetMap(false, null);
            if (map == null) return false;

            // Check if there's at least one pawn with knight title (or above)
            bool title = map.mapPawns.FreeColonistsSpawned.Select(x => x.royalty.MostSeniorTitle).Any(x => x?.def.seniority >= 200); 
            return title && !Faction.OfEmpire.HostileTo(Faction.OfPlayer);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {

            if (Faction.OfEmpire.defeated || Faction.OfEmpire.deactivated)
            {
                return false;
            }
            PlanetTile tile;
            if (!TileFinder.TryFindNewSiteTile(out tile, minDist, maxDist, false, tileFinderMode: TileFinderMode.Random, exitOnFirstTileFound: false))
            {
                return false;
            }
            
            Map map = QuestGen_Get.GetMap();
            var colonyTitle = map.mapPawns.FreeColonistsSpawned.Select(x => x.royalty.MostSeniorTitle)
               .Where(x => x != null)
               .RandomElement()
               .def;

            RoyalTitleDef title = DefDatabase<RoyalTitleDef>.AllDefs.Where(x => x.seniority > colonyTitle.seniority).RandomElementByWeight(x => x.commonality);
            // This is the noble
            Pawn noble = VFEEmpire.EmpireUtility.GenerateNoble(title);

            WorldObject_HuntingTrip huntingTrip = (WorldObject_HuntingTrip)WorldObjectMaker.MakeWorldObject(DefsOfRoyaltyExpanded.HuntingTripDef);

            huntingTrip.Tile = tile;
            huntingTrip.SetFaction(Faction.OfEmpire);
            huntingTrip.GetComponent<TimeoutComp>().StartTimeout(TimeoutDaysRange.RandomInRange * 60000);
            huntingTrip.noble = noble;

            Find.WorldObjects.Add(huntingTrip);

            string text = string.Format(this.def.letterText.AdjustedFor(noble, "PAWN"), title.ToString(), Faction.OfEmpire.Name, TimeoutDaysRange.RandomInRange).CapitalizeFirst();
            Find.LetterStack.ReceiveLetter(this.def.letterLabel, text, this.def.letterDef, huntingTrip, null);
            return true;
        }

    }

    public class WorldObject_HuntingTrip : WorldObject
    {
        public Pawn noble;

        public override void ExposeData()
        {
            base.ExposeData();
            // Scribe_References saves a link to the pawn.
            // The pawn itself is saved by the game's world pawn manager.
            Scribe_References.Look(ref noble, "noble");
        }

        private static readonly SimpleCurve BadOutcomeFactorAtHuntingSkill = new SimpleCurve
        {
            {
                new CurvePoint(0f, 4f),
                true
            },
            {
                new CurvePoint(50f, 0.5f),
                true
            },
            {
                new CurvePoint(100f, 0f),
                true
            }
        };

        private const float BaseWeight_Disaster = 0.1f;

        private const float BaseWeight_Backfire = 0.15f;

        private const float BaseWeight_Success = 0.50f;

        private const float BaseWeight_Triumph = 0.15f;

        private static readonly IntRange DisasterHonorAmount = new IntRange(-6, -3);

        private static readonly IntRange BackfireHonorAmount = new IntRange(-2, -1);

        private static readonly IntRange SuccessHonorAmount = new IntRange(2, 5);

        private static readonly IntRange TriumphHonorAmount = new IntRange(5, 10);

        private static List<Pair<Action, float>> tmpPossibleOutcomes = new List<Pair<Action, float>>();
        private static int honorGainAmount = 0;

        public void Notify_CaravanArrived(Caravan caravan)
        {
            Pawn pawn = BestCaravanPawnUtility.FindPawnWithBestStat(caravan, StatDefOf.HuntingStealth);
            if (pawn == null)
            {
                Messages.Message("MessagePeaceTalksNoDiplomat".Translate(), caravan, MessageTypeDefOf.NegativeEvent);
                return;
            }
            float badOutcomeWeightFactor = GetBadOutcomeWeightFactor(pawn);
            float num = 1f / badOutcomeWeightFactor;

            tmpPossibleOutcomes.Clear();
            tmpPossibleOutcomes.Add(new Pair<Action, float>(delegate
            {
                this.Outcome_Disaster(pawn, noble);
            }, BaseWeight_Disaster * badOutcomeWeightFactor));
            tmpPossibleOutcomes.Add(new Pair<Action, float>(delegate
            {
                this.Outcome_Backfire(pawn, noble);
            }, BaseWeight_Backfire * badOutcomeWeightFactor));
            tmpPossibleOutcomes.Add(new Pair<Action, float>(delegate
            {
                this.Outcome_Success(pawn, noble);
            }, BaseWeight_Success * num));
            tmpPossibleOutcomes.Add(new Pair<Action, float>(delegate
            {
                this.Outcome_Triumph(pawn, noble);
            }, BaseWeight_Triumph * num));
            Action first = tmpPossibleOutcomes.RandomElementByWeight((Pair<Action, float> x) => x.Second).First;
            first();
            pawn.royalty.SetFavor(Faction.OfEmpire, pawn.royalty.GetFavor(Faction.OfEmpire) + honorGainAmount);
            Find.WorldObjects.Remove(this);
            
        }

        private void Outcome_Disaster(Pawn pawn, Pawn noble)
        {
            honorGainAmount = DisasterHonorAmount.RandomInRange;
            Find.LetterStack.ReceiveLetter("LetterLabelHuntingTrip_Disaster".Translate(), this.GetLetterText("LetterContentHuntingTrip_Disaster".Translate(noble), pawn), LetterDefOf.NeutralEvent, pawn, null);

        }

        private void Outcome_Backfire(Pawn pawn, Pawn noble)
        {
            honorGainAmount = BackfireHonorAmount.RandomInRange;
            Find.LetterStack.ReceiveLetter("LetterLabelHuntingTrip_Backfire".Translate(), this.GetLetterText("LetterContentHuntingTrip_Backfire".Translate(noble), pawn), LetterDefOf.NeutralEvent, pawn, null);
        }

        private void Outcome_Success(Pawn pawn, Pawn noble)
        {
            honorGainAmount = SuccessHonorAmount.RandomInRange;
            Find.LetterStack.ReceiveLetter("LetterLabelHuntingTrip_Success".Translate(), this.GetLetterText("LetterContentHuntingTrip_Success".Translate(noble), pawn), LetterDefOf.NeutralEvent, pawn, null);
        }

        private void Outcome_Triumph(Pawn pawn, Pawn noble)
        {
            honorGainAmount = TriumphHonorAmount.RandomInRange;
            Find.LetterStack.ReceiveLetter("LetterLabelHuntingTrip_Triumph".Translate(), this.GetLetterText("LetterContentHuntingTrip_Triumph".Translate(noble), pawn), LetterDefOf.NeutralEvent, pawn, null);
        }

        private string GetLetterText(string baseText, Pawn pawn)
        {
            string text = baseText;
            if (pawn != null)
            {
                if (honorGainAmount > 0) text = text + "\n\n" + "HonorGainedRE".Translate(pawn.LabelShort, honorGainAmount);
                else text = text + "\n\n" + "HonorLostRE".Translate(pawn.LabelShort, -honorGainAmount);
            }
            return text;
        }

        private static float GetBadOutcomeWeightFactor(Pawn diplomat)
        {
            
            float statValue = diplomat.GetStatValue(StatDefOf.HackingStealth, true);
            return GetBadOutcomeWeightFactor(statValue);
        }

        private static float GetBadOutcomeWeightFactor(float HuntingStealth)
        {
            return BadOutcomeFactorAtHuntingSkill.Evaluate(HuntingStealth);
        }

        [DebuggerHidden]
        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Caravan caravan)
        {
            //Old Stuff that gets removed the apparently produced errors
            /*
            yield return new FloatMenuOption("VisitPeaceTalks".Translate(new object[]
            {
                this.Label
            }), delegate
            {
                caravan.pather.StartPath(this.Tile, new CaravanArrivalAction_VisitDoctorRequest(this), true);
            }, MenuOptionPriority.Default, null, null, 0f, null, this);
            if (Prefs.DevMode)
            {
                yield return new FloatMenuOption("VisitPeaceTalks".Translate(new object[]
                {
                    this.Label
                }) + " (Dev: instantly)", delegate
                {
                    caravan.Tile = this.Tile;
                    caravan.pather.StopDead();
                    new CaravanArrivalAction_VisitDoctorRequest(this).Arrived(caravan);
                }, MenuOptionPriority.Default, null, null, 0f, null, this);
            }
            */

            foreach (FloatMenuOption o in base.GetFloatMenuOptions(caravan))
            {
                yield return o;
            }
            foreach (FloatMenuOption f in CaravanArrivalAction_HuntingTrip.GetFloatMenuOptions(caravan, this))
            {
                yield return f;
            }
            yield break;
        }

    }

    public class CaravanArrivalAction_HuntingTrip : CaravanArrivalAction
    {
        private WorldObject_HuntingTrip huntingTrip;

        //I can leave Peacetalks here because it just says Visit {0} and I can piggyback on already existing translations this way
        public override string Label => "VisitPeaceTalks".Translate(huntingTrip.Label);

        public override string ReportString => "CaravanVisiting".Translate(huntingTrip.Label);

        public static FloatMenuAcceptanceReport CanVisit(Caravan caravan, WorldObject_HuntingTrip huntingTrip)
        {
            return huntingTrip != null && huntingTrip.Spawned;
        }

        public CaravanArrivalAction_HuntingTrip()
        {
        }

        public CaravanArrivalAction_HuntingTrip(WorldObject_HuntingTrip huntingTrip)
        {
            this.huntingTrip = huntingTrip;
        }

        public override FloatMenuAcceptanceReport StillValid(Caravan caravan, PlanetTile destinationTile)
        {
            FloatMenuAcceptanceReport floatMenuAcceptanceReport = base.StillValid(caravan, destinationTile);
            if (!(bool)floatMenuAcceptanceReport)
            {
                return floatMenuAcceptanceReport;
            }
            if (huntingTrip != null && huntingTrip.Tile != destinationTile)
            {
                return false;
            }
            return CanVisit(caravan, huntingTrip);
        }

        public override void Arrived(Caravan caravan)
        {
            this.huntingTrip.Notify_CaravanArrived(caravan);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look<WorldObject_HuntingTrip>(ref this.huntingTrip, "doctorRequest", false);
        }

        public static IEnumerable<FloatMenuOption> GetFloatMenuOptions(Caravan caravan, WorldObject_HuntingTrip researchRequest)
        {
            return CaravanArrivalActionUtility.GetFloatMenuOptions<CaravanArrivalAction_HuntingTrip>(() => CanVisit(caravan, researchRequest), () => new CaravanArrivalAction_HuntingTrip(researchRequest), "VisitPeaceTalks".Translate(researchRequest.Label), caravan, researchRequest.Tile, researchRequest);
        }
    }
}