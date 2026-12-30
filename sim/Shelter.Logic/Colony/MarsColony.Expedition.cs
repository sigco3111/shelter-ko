using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Deployments;
using Shelter.Logic.Map;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>Teams away from the base: sent, left to get on with it, and home again.</summary>
    public sealed partial class MarsColony
    {
        /// <summary>Half of the falls are only a scare: the player did not pick the risk, so it bites less.</summary>
        public const double HurtOdds = 0.5;

        /// <summary>Air nobody touches: it is what they come home on.</summary>
        private const double OxygenKeptBack = 18.0;

        private readonly List<Expedition> _expeditions = new List<Expedition>();

        /// <summary>
        /// Every team that is out: one in each vehicle, and as many on foot or in the air as there are people for
        /// (asked for, 2026-12-23).
        /// </summary>
        public IReadOnlyList<Expedition> Expeditions { get { return _expeditions; } }

        public Expedition ExpeditionTo(string siteId) { return _expeditions.FirstOrDefault(e => e.SiteId == siteId); }

        internal void AddExpedition(Expedition team) { _expeditions.Add(team); }

        /// <summary>Sends a team and returns at once. False when the trip cannot be made.</summary>
        public bool SendExpedition(string siteId, IList<string> crewIds, IList<string> guardIds = null)
        {
            List<string> guards = (guardIds ?? new List<string>()).Where(id => !crewIds.Contains(id)).ToList();
            List<string> everyone = crewIds.Concat(guards).ToList();
            TripPlan plan = PlanTrip(siteId, everyone, guards.Count);
            if (plan.Refusal != null || PrepareTrip(everyone, plan.Fuel) == null) return false;
            AddExpedition(new Expedition
            {
                SiteId = siteId, CrewIds = everyone, GuardIds = guards, DueSol = Sol + plan.Sols, LegSols = plan.Sols, Way = plan.Way,
            });
            return true;
        }

        /// <summary>Turns a team around before it gets there: worth it with a flare on the way. Null, or why not.</summary>
        public string RecallTrip(string siteId)
        {
            Expedition team = ExpeditionTo(siteId);
            if (team == null) return "nobody is out there";
            if (team.Phase != ExpeditionPhase.Outbound) return "they are already on their way home";
            int solsOut = Math.Max(1, team.LegSols - (team.DueSol - Sol));
            team.Phase = ExpeditionPhase.Homebound;
            team.Recalled = true;
            team.DueSol = Sol + solsOut;
            team.LegSols = solsOut;
            return null;
        }

        private void AdvanceExpeditions(TickReport report)
        {
            foreach (Expedition team in _expeditions.Where(e => Sol >= e.DueSol).ToList())
            {
                _expeditions.Remove(team);
                if (team.Phase == ExpeditionPhase.Homebound) ComeHome(team, report);
                else ArriveAtSite(team);
            }
        }

        private void ArriveAtSite(Expedition arrived)
        {
            List<CrewMember> team = AliveAmong(arrived.CrewIds);
            if (team.Count == 0) return;
            List<CrewMember> guards = team.Where(c => arrived.GuardIds.Contains(c.Id)).ToList();
            List<CrewMember> workers = team.Except(guards).ToList();
            Deployment work = MakeDeployment(Map.ById(arrived.SiteId), workers.Count > 0 ? workers : team);
            Expedition homebound = WorkTheSite(work, guards, arrived.Way);
            AddExpedition(homebound);
            AmbushTeam(homebound, guards);
        }

        private void ComeHome(Expedition trip, TickReport report)
        {
            if (trip.Recalled)
            {
                foreach (CrewMember member in AliveAmong(trip.CrewIds)) Free(member);
                report.AddNews("trip", "팀이 돌아왔습니다. 목적지에는 닿지 못했습니다");
                return;
            }
            MapSite site = Map.ById(trip.SiteId);
            DeploymentOutcome outcome = Bank(site, trip);
            report.AddTripHome(outcome);
            if (trip.Trouble != null) outcome.Found.Add(trip.Trouble);
            // Pods and caches come back on the roof rack.
            outcome.Cargo = CollectSupplyDrop(site.Id) || OpenCargoCache(site.Id);
            if (trip.Lost) return;
            Discover(site, outcome);
            Unearth(site, outcome);
            PickUpKeepsake(report);
        }

        // ---------------------------------------------------------- at the site ---

        /// <summary>
        /// The team does its work and starts back. They take the job with the best return for the
        /// risk, and stop while there is still air to get home on. Nobody pushes their luck for you.
        /// </summary>
        private Expedition WorkTheSite(Deployment work, List<CrewMember> guards, TripWay way)
        {
            int skill = TeamSkill(work);
            while (work.State == DeploymentState.InProgress && work.Current != null)
            {
                int choice = BestChoice(work, skill);
                if (choice < 0) break;
                work.Choose(choice, skill);
            }
            if (work.State == DeploymentState.InProgress) work.Abort();

            int leg = LegBy(way, work.Target);
            double hurtOdds = HurtOdds * (1.0 - EscortSafety(guards));
            List<string> guardIds = guards.Select(g => g.Id).ToList();
            return new Expedition
            {
                SiteId = work.Target.Id,
                CrewIds = work.CrewIds.Concat(guardIds).Distinct().ToList(),
                GuardIds = guardIds,
                Phase = ExpeditionPhase.Homebound,
                DueSol = Sol + leg,
                LegSols = leg,
                Way = way,
                Haul = work.Haul.ToDictionary(entry => entry.Key, entry => entry.Value),
                Injured = work.Injured.Where(_ => _rng.NextDouble() < hurtOdds).ToList(),
                Dose = work.AccruedDose,
                Lost = work.State == DeploymentState.Lost,
            };
        }

        /// <summary>The choice worth most for its risk, or -1 when nothing is left they have the air for.</summary>
        private static int BestChoice(Deployment work, int skill)
        {
            IReadOnlyList<EncounterChoice> choices = work.Current.Choices;
            int best = -1;
            double bestWorth = double.MinValue;
            for (int i = 0; i < choices.Count; i++)
            {
                EncounterChoice choice = choices[i];
                if (choice.EndsDeployment || work.Oxygen - choice.OxygenCost < OxygenKeptBack) continue;
                double odds = work.OddsOf(choice, skill);
                double reward = 3.0 + choice.RewardOnSuccess.Values.Sum();
                double harm = (choice.InjuresOnFailure ? 22.0 : 0.0) + choice.DoseOnFailure * .4;
                double worth = odds * reward - (1.0 - odds) * harm;
                if (worth <= bestWorth) continue;
                bestWorth = worth;
                best = i;
            }
            return best;
        }

        // ----------------------------------------------------------- escorts ---

        /// <summary>Seats for guards, over and above the people doing the work.</summary>
        public const int EscortSeats = 2;
        public const double AmbushOdds = 0.16;

        /// <summary>How much of the danger guards take away: somebody watching the ropes and the ridge line.</summary>
        public static double EscortSafety(IEnumerable<CrewMember> guards)
        {
            return Math.Min(.8, guards.Sum(g => .25 + LevelBeside(g, Field.Combat, guards) * .05));
        }

        /// <summary>
        /// A rival who is no friend may be waiting at the same place. With nobody to fight them the
        /// team loses half of what it found; with guards it is their problem, and they learn from it.
        /// </summary>
        private void AmbushTeam(Expedition team, List<CrewMember> guards)
        {
            List<Rival> foes = _rivals.Where(r => !r.Beaten && WouldRob(r)).ToList();
            if (foes.Count == 0 || Sol < 30 || _rng.NextDouble() >= AmbushOdds) return;

            Rival attacker = foes[_rng.NextInt(0, foes.Count)];
            attacker.Blame -= RobberyWrong; // a diplomat can ask them to pay for it
            if (guards.Count > 0 && _rng.NextDouble() < OddsAgainstAmbush(guards, attacker)) DriveOffAmbush(team, guards, attacker);
            else LoseToAmbush(team, guards, attacker);
        }

        private double OddsAgainstAmbush(List<CrewMember> guards, Rival attacker)
        {
            double ours = guards.Sum(g => 1.0 + LevelBeside(g, Field.Combat, guards) * .5 + (FirepowerOf(g) + g.Armour) * .3)
                + (WeaponTier + ArmourTier) * .3;
            return Clamp(.45 + ours * .18 - attacker.Strength * .03);
        }

        private void DriveOffAmbush(Expedition team, List<CrewMember> guards, Rival attacker)
        {
            foreach (CrewMember guard in guards)
                Teach(guard, Field.Combat, Experience.PerFight * Lesson(guard, Field.Combat, guards), null);
            bool caughtOne = PrisonerOf == null && _rng.NextDouble() < .4;
            if (caughtOne) TakePrisoner(attacker);
            team.Trouble = attacker.Name + " jumped them. Your guards won" + (caughtOne ? " and brought one back" : "");
        }

        private void LoseToAmbush(Expedition team, List<CrewMember> guards, Rival attacker)
        {
            foreach (ResourceKind kind in team.Haul.Keys.ToList()) team.Haul[kind] *= .5;
            string hurt = guards.Count > 0 ? guards[0].Id : team.CrewIds[0];
            if (!team.Injured.Contains(hurt)) team.Injured.Add(hurt);
            team.Trouble = attacker.Name + " jumped them and took half of it. They owe you for that"
                + (guards.Count == 0 ? ". Nobody was there to guard them" : "");
        }
    }
}
