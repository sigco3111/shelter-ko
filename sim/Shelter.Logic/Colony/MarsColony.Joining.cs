using System;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// People of other colonies who come to live here: some leave by themselves, and some are asked while they
    /// are your prisoners. Children would take twenty years to be any use (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        public const int SolsBetweenArrivals = 30;
        private const int QuietSols = 20;
        private const double LeavingOdds = .06, LeavingCosts = 5.0, WellStocked = .3, LosingBadly = .3;
        private const double JoinOdds = .3, JoinOddsWhenStruggling = .75;
        private const int Restless = 2;

        /// <summary>First sol somebody may turn up again.</summary>
        public int NextJoinSol { get; internal set; }

        /// <summary>The one waiting for a decision was asked to join, and said no.</summary>
        public bool PrisonerRefused { get; internal set; }

        /// <summary>Hungry, restless or losing a war: people there wonder whether life is better elsewhere.</summary>
        public bool IsStruggling(Rival rival)
        {
            return !rival.Beaten && (IsAsking(rival) || TemperOf(rival) >= Restless || rival.Losses >= LosingBadly);
        }

        /// <summary>A free bed, and enough food and water to look like a better life.</summary>
        public bool HasRoomForMore
        {
            get
            {
                return FreeBunks > Waiting
                    && Resources.FractionOf(ResourceKind.Food) >= WellStocked
                    && Resources.FractionOf(ResourceKind.LifeSupport) >= WellStocked;
            }
        }

        private void LetPeopleJoin(TickReport report)
        {
            if (Sol < QuietSols || Sol < NextJoinSol || !HasRoomForMore) return;
            Rival from = _rivals.FirstOrDefault(r => Sol >= r.MeetSol && IsStruggling(r));
            if (from == null || _rng.NextDouble() >= (Approval >= Happy ? 2.0 : 1.0) * LeavingOdds) return;

            int people = FreeBunks - Waiting > 1 && _rng.NextDouble() < .4 ? 2 : 1;
            NextJoinSol = Sol + SolsBetweenArrivals;
            Welcome(people, from.Name);
            LoseSomeTrust(from);
            report.AddNews("join", (people > 1 ? "두 사람이" : "누군가가") + " " + from.Name + "을(를) 떠나 당신과 살러 왔습니다");
        }

        /// <summary>They mind, but nobody goes to war over somebody who walked out.</summary>
        private void LoseSomeTrust(Rival from)
        {
            if (from.Relation - LeavingCosts > WarAt) Warm(from, -LeavingCosts);
        }

        /// <summary>Asked once. Somebody from a colony in trouble has less to go back to.</summary>
        private string AskToJoin(Rival sender)
        {
            if (PrisonerRefused || FreeBunks <= Waiting) return null;
            if (_rng.NextDouble() >= (IsStruggling(sender) ? JoinOddsWhenStruggling : JoinOdds))
            {
                PrisonerRefused = true;
                return "그들은 " + sender.Name + "으로 돌아가고 싶어 합니다";
            }
            PrisonerOf = null;
            Welcome(1, sender.Name);
            LoseSomeTrust(sender);
            return "They left " + sender.Name + " behind and joined you";
        }
    }
}
