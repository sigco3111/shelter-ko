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
    /// A DIPLOMAT COMES HOME WITH TERMS, never with goodwill for nothing (asked for, 2026-12-23). Whoever did the
    /// other wrong pays. When nobody did, it is a swap. Nothing changes until you accept.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const int TermsSols = 15;

        /// <summary>A wrong this small is nobody's fault.</summary>
        private const double FaultCounts = .5;
        private const double AttackWrong = 2.0, CaughtWrong = 1.0, RaidWrong = 1.5, RobberyWrong = 1.0;

        /// <summary>You did them wrong, and have not made up for it.</summary>
        public static bool YouOweThem(Rival rival) { return rival.Blame >= FaultCounts; }

        /// <summary>They attacked you, and have not made up for it.</summary>
        public static bool TheyOweYou(Rival rival) { return rival.Blame <= -FaultCounts; }

        /// <summary>
        /// How likely they are to offer anything. In peacetime they always do. Somebody at war has to be tired of it,
        /// and paying for what they did is harder to swallow than being paid.
        /// </summary>
        public static double TalksOdds(Rival rival)
        {
            if (TheyOweYou(rival)) return SomeChance(Willingness(rival) - (rival.Relation >= PeaceAt ? .1 : 0.0));
            if (!rival.AtWar) return 1.0;
            return SomeChance(Willingness(rival) + (YouOweThem(rival) ? .5 : .3));
        }

        private static double SomeChance(double odds) { return odds < .05 ? 0.0 : Math.Min(.95, odds); }

        /// <summary>In words: 0 no chance, 1 unlikely, 2 they might, 3 they will.</summary>
        public int TalksMood(Rival rival)
        {
            double odds = TalksOdds(rival, Diplomat);
            if (odds <= 0.0) return 0;
            if (odds < .4) return 1;
            return odds < .8 ? 2 : 3;
        }

        // ------------------------------------------------------ who you send ---

        /// <summary>
        /// Somebody who has seen a lot is listened to: up to .2 on the odds, and up to a fifth off the
        /// price. There is no separate skill for it (asked for, 2026-12-23).
        /// </summary>
        private const double HelpPerLevel = .02, MostHelp = .2;

        private static double HelpFrom(CrewMember diplomat)
        {
            return diplomat == null ? 0.0 : Math.Min(MostHelp, diplomat.OverallExperience * HelpPerLevel);
        }

        /// <summary>Nobody can talk round a colony that will not hear of it.</summary>
        internal double TalksOdds(Rival rival, CrewMember diplomat)
        {
            double odds = TalksOdds(rival);
            if (odds >= 1.0) return odds;
            if (Sol < rival.ListensUntilSol) odds += HearsYouOut;
            return odds <= 0.0 ? odds : Math.Min(.95, odds + HelpFrom(diplomat));
        }

        // ---------------------------------------------------- there and back ---

        /// <summary>Who would go: a person, not a guard or the only one in their job if it can be helped, and the most experienced of those.</summary>
        public CrewMember Diplomat
        {
            get
            {
                return People.Where(CanGoOnMission)
                    .OrderBy(c => RoleOf(c) == StandingOrder.Guard)
                    .ThenBy(c => People.Count(other => RoleOf(other) == RoleOf(c)) == 1)
                    .ThenByDescending(c => c.OverallExperience)
                    .FirstOrDefault();
            }
        }

        /// <summary>Why nobody can go and talk to them, or null.</summary>
        public string WhyNoDiplomat(Rival rival)
        {
            if (rival == null || rival.Beaten) return "그들은 사라졌습니다";
            if (_missions.Any(m => m.RivalId == rival.Id && m.Kind == MissionKind.Talks)) return "외교관이 이미 그곳에 있습니다";
            if (rival.Grudge) return Shuns;
            if (Sol < rival.NextOfferSol) return "they will not talk for " + (rival.NextOfferSol - Sol) + " sols";
            if (PendingRaid != null) return "기지가 공격받고 있습니다";
            if (Diplomat == null) return "지금은 아무도 갈 수 없습니다";
            double fuel = FuelFor(1, MissionKind.Talks);
            return Resources.Has(ResourceKind.Fuel, fuel) ? null : "needs " + fuel.ToString("F0") + " fuel";
        }

        /// <summary>Anybody but a robot can go. Left open, the best one does.</summary>
        public bool CanTalk(CrewMember member) { return !member.IsHumanoid && CanGoOnMission(member); }

        private CrewMember EnvoyOr(string crewId)
        {
            CrewMember picked = string.IsNullOrEmpty(crewId) ? null : CrewById(crewId);
            return picked != null && CanTalk(picked) ? picked : Diplomat;
        }

        public string SendDiplomat(string rivalId, string crewId = null)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNoDiplomat(rival);
            if (refusal != null) return refusal;
            Depart(rivalId, MissionKind.Talks, new[] { EnvoyOr(crewId).Id });
            return null;
        }

        private void FinishTalks(Rival rival, CrewMember diplomat, TickReport report)
        {
            if (rival.TalksAreAboutSale)
            {
                FinishSaleTalks(rival, diplomat, report);
                return;
            }
            string who = diplomat.Name;
            if (_rng.NextDouble() >= TalksOdds(rival, diplomat))
            {
                rival.NextOfferSol = Sol + (Testing ? 0 : OfferEverySols);
                report.AddNews("fail", rival.Name + "이(가) " + who + "을(를) 돌려보냈습니다. " + WhyTheySaidNo(rival));
                return;
            }
            rival.Terms = TermsOf(rival, HelpFrom(diplomat));
            report.AddNews("terms", rival.Name + "이(가) " + who + "에게 원하는 것을 말했습니다");
        }

        private static string WhyTheySaidNo(Rival rival)
        {
            if (TheyOweYou(rival)) return "그들은 자기들이 한 일의 값을 치르지 않을 것입니다";
            return rival.Losses < .3 ? "아직도 이길 수 있다고 생각합니다" : "손실이 아프지만 아직 충분하지 않습니다";
        }

        // ------------------------------------------------------------- terms ---

        private Terms TermsOf(Rival rival, double help)
        {
            TradeOffer swap = WhatTheyWant(rival);
            Terms terms = new Terms { Give = swap.Give, Get = swap.Get, UntilSol = Sol + TermsSols };
            if (YouOweThem(rival))
            {
                terms.Give = ResourceKind.Materials;
                terms.GiveAmount = Math.Round(Price(rival) * (1.0 - help));
            }
            else if (TheyOweYou(rival))
            {
                terms.Get = ResourceKind.Materials;
                terms.GetAmount = Math.Round(Price(rival) * (1.0 + help));
            }
            else
            {
                terms.GiveAmount = Math.Round(swap.GiveAmount * (1.0 - help));
                terms.GetAmount = Math.Round(swap.GetAmount * .9);
            }
            return terms;
        }

        /// <summary>It may be something you do not have yet, but never what keeps your own people alive.</summary>
        private TradeOffer WhatTheyWant(Rival rival)
        {
            IList<TradeOffer> offers = OffersFrom(rival);
            List<TradeOffer> fair = offers.Where(o => o.Give == ResourceKind.Materials || WhyNotTrade(o) == null).ToList();
            return fair.Count > 0 ? fair[_rng.NextInt(0, fair.Count)] : offers[offers.Count - 1];
        }

        /// <summary>What the damage comes to. Hatred makes it dearer.</summary>
        private static double Price(Rival rival)
        {
            double hatred = YouOweThem(rival) ? Math.Max(0.0, -rival.Relation) * .4 : 0.0;
            return Math.Round((30.0 + 20.0 * Math.Abs(rival.Blame) + hatred) / 5.0) * 5.0;
        }

        public bool HasTerms(Rival rival) { return !rival.Beaten && rival.Terms != null && Sol < rival.Terms.UntilSol; }

        /// <summary>Why their terms cannot be met today, or null.</summary>
        public string WhyNotAccept(Rival rival)
        {
            if (rival == null || !HasTerms(rival)) return "그 제안은 사라졌습니다";
            return rival.Terms.GiveAmount > 0.0 ? WhyNotTrade(rival.Terms) : null;
        }

        /// <summary>You both keep your word: what was wrong is settled, and a war is over.</summary>
        public string AcceptTerms(string rivalId)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNotAccept(rival);
            if (refusal != null) return refusal;

            Terms terms = rival.Terms;
            if (terms.GiveAmount > 0.0) Resources.Consume(terms.Give, terms.GiveAmount);
            if (terms.GetAmount > 0.0) Resources.Add(terms.Get, terms.GetAmount);
            rival.Terms = null;
            rival.Deals++;
            Reconcile(rival);
            return null;
        }

        private void Reconcile(Rival rival)
        {
            bool wasQuarrel = rival.AtWar || YouOweThem(rival) || TheyOweYou(rival);
            CrewMember held = CaptiveOf(rival);
            if (TheyOweYou(rival) && held != null) BringBack(held);
            foreach (OutpostInstance taken in _outposts.Where(o => o.RaidedBy == rival.Id)) taken.RaidedBy = null;
            rival.Blame = 0.0;
            Warm(rival, 8.0);
            if (wasQuarrel) rival.Relation = Math.Max(0.0, rival.Relation);
            if (!rival.AtWar) return;
            rival.AtWar = false;
            MakePeace(rival);
        }

        private void AdvanceTerms(Rival rival)
        {
            if (rival.Terms != null && Sol >= rival.Terms.UntilSol) rival.Terms = null;
        }
    }
}
