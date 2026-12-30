using System;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// BUYING A COLONY IS A NEGOTIATION (asked for, 2026-12-23: "kind of too easy just to buy the colony"). Your
    /// diplomat goes and asks. A colony that does well, or hardly trusts you, says no. Otherwise they name a price,
    /// and hard times and trust bring it down. You pay, or send the diplomat back once to ask for less, and then
    /// they may give in or walk away.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const int PriceStandsFor = 20, SolsUntilAskedAgain = 25, SolsAfterWalkingAway = 40;
        private const double BuyingCosts = 6.5, FriendsAskLess = .3, HardTimesAskLess = .25;
        private const double WillingAtAll = .3, TrustPerWilling = 200.0, HardTimesHelp = .3, ProudRefuse = .25;
        private const double HaggleOdds = .5, HaggleOff = .2, WalksAwayAt = .25;

        /// <summary>Whether you know them well enough to bring it up.</summary>
        public static bool CanBeBought(Rival rival)
        {
            bool isFree = !rival.Beaten && !rival.AtWar && rival.Treaty != Treaty.Allied && !IsUpForBids(rival);
            return isFree && rival.Trading && rival.Relation >= FriendlyAt;
        }

        public bool HasPrice(Rival rival) { return CanBeBought(rival) && rival.AskingPrice > 0.0 && Sol < rival.PriceUntilSol; }

        /// <summary>From 0 to 1: soldiers lost, angry people, or not enough to eat.</summary>
        private double HardTimes(Rival rival)
        {
            return Math.Min(1.0, rival.Losses + rival.Unrest / 200.0 + (IsStruggling(rival) ? .4 : 0.0));
        }

        /// <summary>How likely they are to name a price at all.</summary>
        public double OddsOfSelling(Rival rival, CrewMember diplomat = null)
        {
            double odds = WillingAtAll + rival.Relation / TrustPerWilling + HardTimes(rival) * HardTimesHelp
                - (rival.Nature == Nature.Proud ? ProudRefuse : 0.0) + HelpFrom(diplomat ?? Diplomat);
            return Math.Max(.05, Math.Min(.95, odds));
        }

        /// <summary>A whole colony with its people is the dearest thing there is.</summary>
        internal double PriceOf(Rival rival, CrewMember diplomat)
        {
            double trust = Math.Max(0.0, Math.Min(1.0, rival.Relation / 100.0));
            double asked = UnionCost(rival) * BuyingCosts;
            return ToTens(asked * (1.0 - FriendsAskLess * trust) * (1.0 - HardTimesAskLess * HardTimes(rival))
                * (1.0 - HelpFrom(diplomat)));
        }

        /// <summary>Why your diplomat cannot go and talk about it, or null.</summary>
        public string WhyNotAskToSell(Rival rival)
        {
            if (rival == null || !CanBeBought(rival)) return "그들은 팔 생각이 없습니다";
            if (HasPrice(rival) && rival.HasHaggled) return "그것이 그들의 마지막 값입니다";
            if (!HasPrice(rival) && Sol < rival.NextSaleSol) return "they will not talk about it for " + (rival.NextSaleSol - Sol) + " sols";
            return WhyNoDiplomat(rival);
        }

        /// <summary>The first time to ask for a price, and once more to ask for less.</summary>
        public string AskToSell(string rivalId, string crewId = null)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNotAskToSell(rival);
            if (refusal != null) return refusal;
            rival.TalksAreAboutSale = true;
            Depart(rivalId, MissionKind.Talks, new[] { EnvoyOr(crewId).Id });
            return null;
        }

        private void FinishSaleTalks(Rival rival, CrewMember diplomat, TickReport report)
        {
            rival.TalksAreAboutSale = false;
            if (!CanBeBought(rival)) report.AddNews("fail", rival.Name + "이(가) 지금은 " + diplomat.Name + "과 매매 이야기를 하지 않겠다고 합니다");
            else if (HasPrice(rival)) Haggle(rival, diplomat, report);
            else AskForPrice(rival, diplomat, report);
        }

        private void AskForPrice(Rival rival, CrewMember diplomat, TickReport report)
        {
            if (!Testing && _rng.NextDouble() >= OddsOfSelling(rival, diplomat))
            {
                rival.NextSaleSol = Sol + SolsUntilAskedAgain;
                string why = HardTimes(rival) < .2 ? "형편이 좋아 혼자 있고 싶어 합니다" : "아직 당신을 충분히 신뢰하지 않습니다";
                report.AddNews("fail", rival.Name + "이(가) 팔지 않겠다고 합니다. " + why);
                return;
            }
            rival.AskingPrice = PriceOf(rival, diplomat);
            rival.PriceUntilSol = Sol + PriceStandsFor;
            rival.HasHaggled = false;
            report.AddNews("price", rival.Name + "이(가) " + diplomat.Name + "에게 콜로니 값을 알려줬습니다");
        }

        private void Haggle(Rival rival, CrewMember diplomat, TickReport report)
        {
            double roll = _rng.NextDouble();
            rival.HasHaggled = true;
            if (roll < HaggleOdds + HelpFrom(diplomat))
            {
                rival.AskingPrice = ToTens(rival.AskingPrice * (1.0 - HaggleOff));
                rival.PriceUntilSol = Sol + PriceStandsFor;
                report.AddNews("price", rival.Name + "이(가) " + diplomat.Name + "에게 값을 낮췄습니다");
                return;
            }
            if (roll < 1.0 - WalksAwayAt * (1.0 - HelpFrom(diplomat)))
            {
                report.AddNews("price", rival.Name + "은(는) 더 낮추지 않겠다고 합니다");
                return;
            }
            rival.AskingPrice = 0.0;
            rival.NextSaleSol = Sol + SolsAfterWalkingAway;
            Warm(rival, -4.0);
            report.AddNews("fail", rival.Name + "이(가) 모욕을 느끼고 더는 팔지 않겠다고 합니다");
        }

        public string Buy(string rivalId)
        {
            Rival rival = RivalById(rivalId);
            if (rival == null || !HasPrice(rival)) return "아직 값을 부르지 않았습니다";
            double price = rival.AskingPrice;
            if (!Resources.Has(ResourceKind.Materials, price)) return "자재가 " + price.ToString("F0") + " 필요합니다";
            Resources.Consume(ResourceKind.Materials, price);
            rival.Strength = 0;
            Absorb(rival, WorkersInPeace, 1.0);
            return null;
        }
    }
}
