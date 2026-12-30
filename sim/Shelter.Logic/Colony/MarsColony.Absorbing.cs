using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// Another colony becomes part of yours: beaten in a war, or an ally who agrees to join
    /// (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        /// <summary>Trust that trade and presents alone cannot buy. See <see cref="BoughtLimit"/>.</summary>
        public const double UnionAt = 60.0;
        public const int SolsBetweenUnionTalks = 20;
        private const double UnionOdds = .5, StrugglingHelps = .25, ProudMind = .2, TrustToCertainty = 100.0;
        private const double UnionBase = 60.0, UnionPerSoldier = 15.0; // never more than a new base can store
        private const int WorkersAfterWar = 3, WorkersInPeace = 4;

        /// <summary>What a colony has in store when it comes over. A war leaves half of it.</summary>
        private static readonly KeyValuePair<ResourceKind, double>[] TheirStores =
        {
            new KeyValuePair<ResourceKind, double>(ResourceKind.Materials, 80),
            new KeyValuePair<ResourceKind, double>(ResourceKind.Food, 80),
            new KeyValuePair<ResourceKind, double>(ResourceKind.LifeSupport, 80),
            new KeyValuePair<ResourceKind, double>(ResourceKind.Fuel, 40),
        };

        /// <summary>Settling a bigger colony in with yours takes more.</summary>
        public static double UnionCost(Rival rival) { return UnionBase + UnionPerSoldier * rival.Strength; }

        private string WhyNotUnite(Rival rival)
        {
            if (!rival.Stood) return "먼저 그들이 어려울 때 도와주세요";
            if (rival.Relation < UnionAt) return "그들이 당신을 더 신뢰해야 합니다";
            if (Sol < rival.NextUnionSol) return "거절했습니다. " + (rival.NextUnionSol - Sol) + "솔 뒤에 다시 물어보세요";
            double cost = UnionCost(rival);
            return Resources.Has(ResourceKind.Materials, cost) ? null : "자재 " + cost.ToString("F0") + "이(가) 필요합니다";
        }

        /// <summary>The more they trust you, and the worse things are at home, the sooner they agree.</summary>
        public double OddsOfUnion(Rival rival)
        {
            return Clamp(UnionOdds + (rival.Relation - UnionAt) / TrustToCertainty
                + (IsStruggling(rival) ? StrugglingHelps : 0.0) - (rival.Nature == Nature.Proud ? ProudMind : 0.0));
        }

        /// <summary>Null when they joined. A no costs nothing but time.</summary>
        private string AskToUnite(Rival rival)
        {
            if (_rng.NextDouble() >= OddsOfUnion(rival))
            {
                rival.NextUnionSol = Sol + SolsBetweenUnionTalks;
                return "당분간 혼자 있고 싶어 합니다";
            }
            Resources.Consume(ResourceKind.Materials, UnionCost(rival));
            rival.Strength = 0;
            Absorb(rival, WorkersInPeace, 1.0);
            return null;
        }

        // ------------------------------------------------------ when they ask you ---

        public const int PleaSols = 10;
        private const int SolsBetweenPleas = 40, SolsWithoutLeaders = 20;
        private const double LikesYou = 25.0, LooksUpToYou = 40.0;
        private const double PleaOddsLeaderless = .03, PleaOddsInTrouble = .012, LeftInTrouble = .25;

        /// <summary>Whether they have asked to become part of your colony, and still wait for an answer.</summary>
        public bool WantsToJoin(Rival rival) { return !rival.Beaten && Sol < rival.PleaUntilSol; }

        /// <summary>
        /// A colony that likes you may ask to join when it is in trouble, or has just thrown out its leaders
        /// (asked for, 2026-12-23).
        /// </summary>
        private void AdvancePleas(Rival rival, TickReport report)
        {
            if (rival.AtWar || Sol < rival.NextUnionSol || Sol < rival.RevoltUntilSol) return;
            double odds = PleaOdds(rival);
            if (odds <= 0.0 || _rng.NextDouble() >= odds) return;
            rival.PleaUntilSol = Sol + PleaSols;
            rival.NextUnionSol = Sol + SolsBetweenPleas;
            report.AddNews("plea", rival.Name + "이(가) 당신 콜로니에 합류하고 싶어 합니다");
        }

        private double PleaOdds(Rival rival)
        {
            bool isLeaderless = rival.RevoltUntilSol > 0 && Sol < rival.RevoltUntilSol + SolsWithoutLeaders;
            if (isLeaderless && rival.Relation >= LikesYou) return PleaOddsLeaderless;
            return IsStruggling(rival) && rival.Relation >= LooksUpToYou ? PleaOddsInTrouble : 0.0;
        }

        /// <summary>They come with their base and people, but were in trouble, so with little in store.</summary>
        public string LetThemJoin(string rivalId)
        {
            Rival rival = RivalById(rivalId);
            if (rival == null || !WantsToJoin(rival)) return "더 이상 요청하지 않습니다";
            rival.Strength = 0;
            Absorb(rival, WorkersInPeace, LeftInTrouble);
            return null;
        }

        /// <summary>A rival has nobody left to fight.</summary>
        private void Fall(Rival rival, TickReport report)
        {
            Absorb(rival, WorkersAfterWar, .5);
            report.AddNews("absorb", rival.Name + "이(가) 포기했습니다");
        }

        /// <summary>They are no colony of their own any more, so nobody there holds prisoners.</summary>
        private void LeaveTheMap(Rival rival)
        {
            foreach (CrewMember held in LivingCrew.Where(c => HeldBy(c.Id) == rival.Id).ToList()) BringBack(held);
            BreakOff(rival);
            rival.AtWar = false;
            rival.NeedAmount = 0.0;
            rival.PleaUntilSol = rival.BidsUntilSol = rival.RevoltUntilSol = 0;
        }

        /// <summary>Their base is one of yours, and the people and supplies in it.</summary>
        private void Absorb(Rival rival, int workers, double shareOfStores)
        {
            LeaveTheMap(rival);
            string outpostId = "won-" + rival.Id;
            if (OutpostById(outpostId) != null) return;
            MoveIn(rival, inPeace: workers == WorkersInPeace);
            foreach (KeyValuePair<ResourceKind, double> store in TheirStores)
                Resources.Add(store.Key, store.Value * shareOfStores);
            Welcome(workers, rival.Name);
        }
    }
}
