using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// You do not have to beat everybody. A kept deal or two opens regular trade, trade opens peace, and a long
    /// peace with the trade kept up makes an ally who fights beside you (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        public const double GiftMaterials = 30.0;

        /// <summary>Below this they do not like you, and will sign nothing.</summary>
        public const double PeaceAt = -8.0;
        public const double AllyAt = 40.0;
        public const int PeaceSols = 60;
        public const int TradeEverySols = 6;
        public const int GiftEverySols = 12;
        public const int OfferEverySols = 10;

        /// <summary>
        /// As far as trade and presents go. Only helping them when they need it goes further.
        /// </summary>
        public const double BoughtLimit = 45.0;

        /// <summary>Sols of food or water a trade must leave behind for every person here.</summary>
        private const double SolsKeptBack = 12.0;

        /// <summary>True once there is nobody left to fear: all beaten, or on your side.</summary>
        public bool MarsIsSettled
        {
            get { return _strangers.All(r => r.Lands) && _rivals.Count > 0 && _rivals.All(r => r.Beaten || r.Treaty == Treaty.Allied); }
        }

        private static void Warm(Rival rival, double amount)
        {
            if (amount > 0.0 && !rival.Stood) amount = Math.Max(0.0, Math.Min(amount, BoughtLimit - rival.Relation));
            rival.Relation = Math.Max(-100.0, Math.Min(rival.Grudge ? GrudgeCap : 100.0, rival.Relation + amount));
        }

        // ------------------------------------------------------------- trade ---

        /// <summary>What they deal in. Better terms the more they like you.</summary>
        public IList<TradeOffer> OffersFrom(Rival rival)
        {
            double terms = .7 + .3 * Math.Max(0.0, rival.Relation) / 100.0;
            switch (rival.Nature)
            {
                case Nature.Kind:
                    return new[]
                    {
                        Offer(ResourceKind.LifeSupport, 80, ResourceKind.Materials, 45, terms),
                        Offer(ResourceKind.Materials, 25, ResourceKind.Food, 80, terms),
                    };
                case Nature.Proud:
                    return new[]
                    {
                        Offer(ResourceKind.Food, 60, ResourceKind.Materials, 60, terms),
                        Offer(ResourceKind.Materials, 30, ResourceKind.Fuel, 60, terms),
                    };
                default:
                    return new[]
                    {
                        Offer(ResourceKind.Materials, 40, ResourceKind.Food, 100, terms),
                        Offer(ResourceKind.Materials, 40, ResourceKind.LifeSupport, 260, terms),
                    };
            }
        }

        private static TradeOffer Offer(ResourceKind give, double giveAmount, ResourceKind get, double fullAmount, double terms)
        {
            return new TradeOffer { Give = give, GiveAmount = giveAmount, Get = get, GetAmount = Math.Round(fullAmount * terms) };
        }

        /// <summary>
        /// Why this trade cannot be made, or null. Nobody sells the water they need to live: one
        /// swap used to take 80 of 135 and people died of thirst for it (played, 2026-12-23).
        /// </summary>
        public string WhyNotTrade(TradeOffer offer)
        {
            if (!Resources.Has(offer.Give, offer.GiveAmount)) return "줄 만큼 가지고 있지 않습니다";

            bool keepsPeopleAlive = offer.Give == ResourceKind.LifeSupport || offer.Give == ResourceKind.Food;
            double left = Resources.AmountOf(offer.Give) - offer.GiveAmount;
            return keepsPeopleAlive && left < People.Count() * SolsKeptBack ? "당신 사람들에게 필요합니다" : null;
        }

        /// <summary>
        /// The same, looking at their side too. They keep enough for themselves, and what you give is worth more to
        /// them than what they part with, so no colony is ever traded into trouble (asked for, 2026-12-23).
        /// </summary>
        public string WhyNotTradeWith(Rival rival, TradeOffer offer)
        {
            if (rival.Stores < TheyKeepBack + TradeTakes) return "지금은 나눠 줄 것이 없습니다";
            return WhyNotTrade(offer);
        }

        private const double TheyKeepBack = 30.0, TradeTakes = 12.0, TradeBrings = 15.0, HelpBrings = 25.0;

        private static void Stock(Rival rival, double change)
        {
            rival.Stores = Math.Max(0.0, Math.Min(100.0, rival.Stores + change));
        }

        public string Trade(string rivalId, int index)
        {
            Rival rival = RivalById(rivalId);
            if (rival == null || rival.Beaten) return "그들은 사라졌습니다";
            if (!rival.Trading) return "아직 그들과 교역 협정이 없습니다";
            if (rival.Relation < -40.0) return rival.Name + "은(는) 당신과 거래하지 않습니다";
            if (Sol < rival.NextTradeSol) return "their next convoy leaves in " + (rival.NextTradeSol - Sol) + " sols";

            IList<TradeOffer> offers = OffersFrom(rival);
            if (index < 0 || index >= offers.Count) return "그런 제안은 없습니다";
            TradeOffer offer = offers[index];
            string refusal = WhyNotTradeWith(rival, offer);
            if (refusal != null) return refusal;

            Resources.Consume(offer.Give, offer.GiveAmount);
            Resources.Add(offer.Get, offer.GetAmount);
            Stock(rival, TradeBrings - TradeTakes);
            rival.NextTradeSol = Sol + TradeEverySols;
            rival.LastTradeSol = Sol;
            rival.Trades++;
            Warm(rival, 3.0);
            return null;
        }

        // ------------------------------------------------- presents ---

        /// <summary>The first present is a surprise. The fifth is a habit, until they need something and you are there.</summary>
        public static double GiftWorth(Rival rival) { return Math.Max(3.0, Math.Round(12.0 * Math.Pow(.65, rival.Gifts))); }

        public string Gift(string rivalId)
        {
            Rival rival = RivalById(rivalId);
            if (rival == null || rival.Beaten) return "그들은 사라졌습니다";
            if (rival.Grudge) return Shuns;
            if (Sol < rival.NextGiftSol) return "방금 받았습니다. " + (rival.NextGiftSol - Sol) + "솔 뒤에 다시";
            if (!Resources.Has(ResourceKind.Materials, GiftMaterials))
                return "자재가 " + GiftMaterials.ToString("F0") + " 필요합니다";

            Resources.Consume(ResourceKind.Materials, GiftMaterials);
            Warm(rival, GiftWorth(rival));
            rival.Gifts++;
            rival.Owed = Math.Max(0, rival.Owed - 1);
            rival.NextGiftSol = Sol + (Testing ? 0 : GiftEverySols);
            return null;
        }

        // --------------------------------------------------- what they need ---

        public const int NeedSols = 15;

        /// <summary>What a neighbour can run short of, and how much would help.</summary>
        private static readonly KeyValuePair<ResourceKind, double>[] Shortages =
        {
            new KeyValuePair<ResourceKind, double>(ResourceKind.Food, 60),
            new KeyValuePair<ResourceKind, double>(ResourceKind.LifeSupport, 80),
            new KeyValuePair<ResourceKind, double>(ResourceKind.Fuel, 40),
        };

        /// <summary>Whether they are short of something and have asked you for it.</summary>
        public bool IsAsking(Rival rival) { return !rival.Beaten && rival.NeedAmount > 0.0 && Sol < rival.NeedUntilSol; }

        /// <summary>Everybody runs short now and then. Turning up when it happens is worth more than any present.</summary>
        private void AdvanceNeeds(Rival rival, TickReport report)
        {
            if (rival.NextNeedSol == 0)
            {
                rival.NextNeedSol = Sol + 12 + _rng.NextInt(0, 25);
                return;
            }
            if (rival.NeedAmount > 0.0 && Sol >= rival.NeedUntilSol) GiveUpAsking(rival, report);
            if (Sol < rival.NextNeedSol) return;
            rival.NextNeedSol = Sol + 40 + _rng.NextInt(0, 20);
            if (rival.AtWar || rival.Relation < -30.0 || IsCutOff) return;

            KeyValuePair<ResourceKind, double> shortage = Shortages[_rng.NextInt(0, Shortages.Length)];
            rival.NeedKind = (int)shortage.Key;
            rival.NeedAmount = shortage.Value;
            rival.NeedUntilSol = Sol + NeedSols;
            report.AddNews("talk", rival.Name + "이(가) " + Everyday(shortage.Key) + "이(가) 모자라 도움을 청합니다");
        }

        /// <summary>Asking for favours and giving none is remembered.</summary>
        private static void GiveUpAsking(Rival rival, TickReport report)
        {
            rival.NeedAmount = 0.0;
            if (rival.Owed == 0) return;
            Warm(rival, -10.0);
            report.AddNews("fail", rival.Name + "이(가) 도움을 청했지만 받지 못했습니다. 당신을 위해 한 일이 있는데도");
        }

        private static string Everyday(ResourceKind kind)
        {
            return kind == ResourceKind.LifeSupport ? "water" : kind.ToString().ToLowerInvariant();
        }

        public string SendWhatTheyNeed(string rivalId)
        {
            Rival rival = RivalById(rivalId);
            if (rival == null || !IsAsking(rival)) return "그들은 아무것도 요청하지 않았습니다";
            ResourceKind needed = (ResourceKind)rival.NeedKind;
            if (!Resources.Has(needed, rival.NeedAmount)) return "다음이 부족합니다: " + Everyday(needed);

            Resources.Consume(needed, rival.NeedAmount);
            rival.NeedAmount = 0.0;
            rival.Gifts = 0;
            rival.Owed = 0;
            StandBeside(rival);
            Warm(rival, 18.0);
            Stock(rival, HelpBrings);
            Remember(rival, savedLives: false);
            return null;
        }

        /// <summary>You stood beside them. It makes a friend of them sooner.</summary>
        private static void StandBeside(Rival rival)
        {
            rival.Grudge = false;
            if (rival.Stood) return;
            rival.Stood = true;
            rival.Gifts = 0;
        }
    }
}
