using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Content;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// WHAT YOUR PEOPLE THINK OF YOU (asked for, 2026-12-23). It drifts toward how well they live: enough to eat and
    /// drink, a bed each, light, and nobody buried lately. Happy people work faster and others hear of it. Unhappy
    /// ones slow down, and in the end one of them leaves.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const double Happy = 75.0, Unhappy = 35.0;

        private const double StartingApproval = 65.0, Content = 80.0, Drift = 3.0;
        private const double HappyWork = 1.1, UnhappyWork = .85;
        private const double TurnsOutlaw = .5;
        private const double Leaving = 15.0, WalkOutOdds = .08, MostShared = 14.0;
        private const int GrievingSols = 12, ShortageSols = 5, SolsBetweenTreats = 5, FewestToLeave = 5;

        public double Approval { get; internal set; } = StartingApproval;

        /// <summary>When a treat is a treat again.</summary>
        public int NextTreatSol { get; internal set; }

        /// <summary>What they complain about, the worst first, with how much it weighs.</summary>
        public IEnumerable<KeyValuePair<string, double>> Complaints
        {
            get
            {
                if (IsRunningOut(ResourceKind.LifeSupport)) yield return Complaint("물이 모자랍니다", 40.0);
                if (IsRunningOut(ResourceKind.Food)) yield return Complaint("식량이 모자랍니다", 35.0);
                if (Sol - LastDeathSol < GrievingSols) yield return Complaint("죽은 사람을 그리워합니다", 25.0);
                if (FreeBunks < 0) yield return Complaint("침상이 모자랍니다", 20.0);
                if (Resources.AmountOf(ResourceKind.Power) <= 0.0) yield return Complaint("전력이 끊겼습니다", 20.0);
                if (LivingCrew.Any(c => HeldBy(c.Id) != null)) yield return Complaint("한 명이 포로로 잡혀 있습니다", 10.0);
            }
        }

        private static KeyValuePair<string, double> Complaint(string text, double weight)
        {
            return new KeyValuePair<string, double>(text, weight);
        }

        /// <summary>Gone within days at the rate it is used.</summary>
        private bool IsRunningOut(ResourceKind kind)
        {
            double need = kind == ResourceKind.Food ? People.Count() * CrewNeeds.FoodPerSol : WaterLossPerSol;
            return Resources.AmountOf(kind) < need * ShortageSols;
        }

        private double WorkSpirit { get { return Approval >= Happy ? HappyWork : Approval <= Unhappy ? UnhappyWork : 1.0; } }

        private void AdvanceApproval(TickReport report)
        {
            double goal = Math.Max(0.0, Content - Complaints.Sum(c => c.Value));
            double before = Approval;
            Approval += Math.Max(-Drift, Math.Min(Drift, goal - Approval)) * (Approval > Content ? .3 : 1.0);
            if (before > Unhappy && Approval <= Unhappy)
                report.AddNews("fail", "사람들이 당신에게 불만이 있습니다. " + Complaints.Select(c => c.Key).FirstOrDefault());
            if (Approval < Leaving && _rng.NextDouble() < WalkOutOdds) WalkOut(report);
        }

        private void WalkOut(TickReport report)
        {
            if (_rng.NextDouble() < TurnsOutlaw && NextGangSol > 0)
            {
                TurnOutlaw(report);
                return;
            }
            Rival elsewhere = _rivals.Where(r => !r.Beaten).OrderByDescending(r => r.Relation).FirstOrDefault();
            if (elsewhere == null || People.Count() < FewestToLeave) return;
            CrewMember leaving = People.FirstOrDefault(c => CanDefend(c) && RoleOf(c) != StandingOrder.Guard);
            if (leaving == null) return;
            MoveAway(leaving);
            report.AddNews("fail", leaving.Name + "은(는) 여기서 불만을 품고 " + elsewhere.Name + "으로 떠났습니다");
        }

        /// <summary>Not to another colony, but to live by stealing. They know your base.</summary>
        private void TurnOutlaw(TickReport report)
        {
            CrewMember leaving = People.FirstOrDefault(c => CanDefend(c) && RoleOf(c) != StandingOrder.Guard);
            if (leaving == null || People.Count() < FewestToLeave) return;
            Gang gang = Gangs.OrderBy(g => g.Men).FirstOrDefault(g => g.Men < LargestGang) ?? TurnUp(0);
            gang.Men++;
            MoveAway(leaving);
            report.AddNews("fail", leaving.Name + "은(는) 여기서 불만을 품고 지금은 무법자로 살고 있습니다");
        }

        /// <summary>Gone for good, alive and well somewhere else.</summary>
        private void MoveAway(CrewMember member)
        {
            LeavePostFor(member, AssignmentKind.Idle);
            TakeGun(member.Id);
            _crew.Remove(member);
        }

        /// <summary>Opens a bottle or a box for everybody. A keepsake cannot be shared out.</summary>
        public string ShareWithPeople(string item)
        {
            if (LuxuryOf(item)?.Kind >= LuxuryKind.Keepsakes) return "하나뿐인 물건입니다";
            if (Sol < NextTreatSol) return "방금 파티를 했습니다. " + (NextTreatSol - Sol) + "솔 뒤에 다시";
            if (!_luxuries.Remove(item)) return "가지고 있지 않습니다";
            Approval = Math.Min(100.0, Approval + Math.Min(MostShared, 7.0 * RarityWorth[LuxuryOf(item).Rarity]));
            NextTreatSol = Sol + (Testing ? 0 : SolsBetweenTreats);
            return null;
        }
    }
}
