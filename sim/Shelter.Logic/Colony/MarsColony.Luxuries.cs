using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// LUXURIES (asked for, 2026-12-23): old bottles, tobacco, sweets and keepsakes. No use to a colony, but there
    /// are only so many left, and the right one says more to a leader than a load of steel.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const double EngravingCost = 15.0;

        private const char Engraved = '*', OnceOwnedBy = '@';
        private const double OwnerRaisesPrice = 1.5, OneOfAKindIsWorth = 2.0, HidingPlaceFound = .5;
        private const int CellarSize = 3, SolsBetweenFinds = 20, LuxuriesOnLanding = 3, FirstGunsSold = 40;
        private const double OddsOfAKeepsake = .15, PeacePipeWarms = 22.0, EngravingWarms = 4.0;
        private const double LovedWarms = 14.0, WineWarms = 9.0, OtherWarms = 5.0, TheirOwnWarms = 3.0, InsultCools = 8.0;
        private const string PeacePipe = "peacepipe";

        /// <summary>By rarity, from 1.</summary>
        private static readonly double[] Prices = { 0, 20, 45, 90 }, MakingCosts = { 0, 25, 60, 180 }, RarityWorth = { 0, 1.0, 1.4, 1.9 };

        /// <summary>What everybody at a colony likes, whoever leads it.</summary>
        private static readonly Dictionary<string, LuxuryKind> Customs = new Dictionary<string, LuxuryKind>
        {
            ["vostok"] = LuxuryKind.Brandy, ["tianlong"] = LuxuryKind.Treats, ["aurora"] = LuxuryKind.Treats,
            ["meridian"] = LuxuryKind.Tobacco, ["baikal"] = LuxuryKind.Spirits, ["solace"] = LuxuryKind.Wine,
            ["kestrel"] = LuxuryKind.Whisky, ["halcyon"] = LuxuryKind.Whisky, ["ironwood"] = LuxuryKind.Tobacco,
            ["cassini"] = LuxuryKind.Brandy,
            ["harmattan"] = LuxuryKind.Treats, ["olympia"] = LuxuryKind.Wine, ["lakshmi"] = LuxuryKind.Treats, ["pacifica"] = LuxuryKind.Whisky,
        };

        /// <summary>What a leader likes, in the order of Character.</summary>
        private static readonly LuxuryKind[] Favourites =
        {
            LuxuryKind.Keepsakes, LuxuryKind.Whisky, LuxuryKind.Tobacco, LuxuryKind.Treats, LuxuryKind.Spirits, LuxuryKind.Keepsakes,
        };

        private readonly List<string> _luxuries = new List<string>();
        private readonly HashSet<string> _everOwned = new HashSet<string>();

        /// <summary>What you own, by id. An engraved one has a star behind it, and a famous gun its last owner: "id*@Sable".</summary>
        public IReadOnlyList<string> Luxuries { get { return _luxuries; } }

        /// <summary>Everything you ever had, kept or given away.</summary>
        public IReadOnlyCollection<string> EverOwned { get { return _everOwned; } }

        /// <summary>Medals and titles other colonies gave you.</summary>
        public int Awards { get; internal set; }

        public static bool IsEngraved(string item) { return item.IndexOf(Engraved) >= 0; }

        private static string IdOf(string item) { return item.Split(Engraved, OnceOwnedBy)[0]; }

        /// <summary>The outlaw it was taken from, or null when nobody knows the name.</summary>
        public static string LastOwnerOf(string item)
        {
            int at = item.IndexOf(OnceOwnedBy);
            return at < 0 ? null : item.Substring(at + 1);
        }

        public static Luxury LuxuryOf(string item) { return LuxuryCatalog.Find(IdOf(item)); }

        public static double PriceOf(Luxury luxury)
        {
            return Prices[luxury.Rarity] * (luxury.Home == TreasureCatalog.Legends ? OneOfAKindIsWorth : 1.0);
        }

        public static double CostToMake(Luxury luxury) { return MakingCosts[luxury.Rarity]; }

        internal void Keep(string item)
        {
            if (LuxuryOf(item) == null) return;
            _luxuries.Add(item);
            _everOwned.Add(IdOf(item));
        }

        internal void RestoreLuxuries(IEnumerable<string> owned, IEnumerable<string> ever)
        {
            foreach (string item in owned ?? Enumerable.Empty<string>()) Keep(item);
            foreach (string id in ever ?? Enumerable.Empty<string>()) _everOwned.Add(id);
        }

        // ------------------------------------------------------- where they come from ---

        /// <summary>The few bottles that came down with you, and what each colony has. Old saves get theirs now.</summary>
        private void StockCellars(IRandomSource rng)
        {
            foreach (Rival rival in _rivals.Concat(_strangers).Where(r => r.NextCellarSol == 0))
            {
                for (int i = 0; i < CellarSize; i++) FindOneMore(rival, LuxuryCatalog.All.Where(l => l.Home == rival.Id), rng);
                rival.NextCellarSol = Sol + SolsBetweenFinds;
            }
            if (_everOwned.Count > 0) return;
            List<Luxury> modest = LuxuryCatalog.All.Where(l => l.Rarity == 1 && Customs.ContainsKey(l.Home) && !IsLatecomer(l.Home)).ToList();
            foreach (Luxury luxury in modest.OrderBy(_ => rng.NextDouble()).Take(LuxuriesOnLanding).ToList()) Keep(luxury.Id);
        }

        private static bool IsLatecomer(string home) { return ColonyRoster.Latecomers.Any(p => p.Id == home); }

        /// <summary>The rarer, the less often. Never two of the same.</summary>
        private static void FindOneMore(Rival rival, IEnumerable<Luxury> things, IRandomSource rng)
        {
            Luxury next = things.Where(l => !rival.Cellar.Contains(l.Id))
                .OrderByDescending(l => rng.NextDouble() / l.Rarity)
                .FirstOrDefault();
            if (next != null) rival.Cellar.Add(next.Id);
        }

        /// <summary>There is only one of each gun, and nobody sells guns to people they hardly know.</summary>
        private IEnumerable<Luxury> TheyWouldPartWith(Rival rival)
        {
            return LuxuryCatalog.From(rival.Id)
                .Where(l => l.Kind != LuxuryKind.Guns || (Sol >= FirstGunsSold && !_everOwned.Contains(l.Id)));
        }

        private void AdvanceCellar(Rival rival)
        {
            if (Sol < rival.NextCellarSol) return;
            rival.NextCellarSol = Sol + SolsBetweenFinds;
            if (rival.Cellar.Count >= CellarSize) return;
            FindOneMore(rival, TheyWouldPartWith(rival), _rng);
        }

        /// <summary>Now and then somebody on a trip picks up a thing too pretty for the lab.</summary>
        private void PickUpKeepsake(TickReport report)
        {
            if (_rng.NextDouble() >= OddsOfAKeepsake + (_hiddenGoods.Count > 0 ? HidingPlaceFound : 0.0)) return;
            if (_hiddenGoods.Count > 0)
            {
                string hidden = _hiddenGoods[0];
                _hiddenGoods.RemoveAt(0);
                Keep(hidden);
                report.AddNews("treasure", "팀이 무법자들이 숨긴 것을 찾았습니다: " + LuxuryOf(hidden).Name);
                return;
            }
            List<Luxury> unseen = LuxuryCatalog.From(LuxuryCatalog.Mars).Concat(LuxuryCatalog.From(TreasureCatalog.Wrecks))
                .Where(l => !_everOwned.Contains(l.Id)).ToList();
            if (unseen.Count == 0) return;
            Luxury find = unseen.OrderByDescending(l => _rng.NextDouble() / l.Rarity).First();
            Keep(find.Id);
            report.AddNews("treasure", "팀이 무언가를 찾았습니다: " + find.Name);
        }

        // --------------------------------------------------------------- trading ---

        /// <summary>Null, or why they part with nothing.</summary>
        public static string WhyNoLuxuries(Rival rival)
        {
            if (rival == null || rival.Beaten) return "그들은 사라졌습니다";
            if (rival.Grudge) return Shuns;
            return rival.Trading ? null : "교역 협정이 필요합니다";
        }

        public string BuyLuxury(string rivalId, string id)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNoLuxuries(rival);
            if (refusal != null) return refusal;
            if (!rival.Cellar.Contains(id)) return "그들은 이제 그것을 가지고 있지 않습니다";
            double price = PriceOf(LuxuryOf(id));
            if (!Affords(price)) return "자재가 " + price.ToString("F0") + " 필요합니다";
            Resources.Consume(ResourceKind.Materials, price);
            TakeFrom(rival, id);
            return null;
        }

        /// <summary>Whether they would give one for the other: at least as rare, and not something they make.</summary>
        public static bool WouldSwap(Rival rival, Luxury yours, Luxury theirs)
        {
            return yours.Rarity >= theirs.Rarity && yours.Home != rival.Id;
        }

        public string SwapLuxury(string rivalId, string yours, string theirs)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNoLuxuries(rival);
            if (refusal != null) return refusal;
            if (!_luxuries.Contains(yours) || !rival.Cellar.Contains(theirs)) return "사라졌습니다";
            if (!WouldSwap(rival, LuxuryOf(yours), LuxuryOf(theirs))) return "그들은 더 희귀한 것을 원합니다";
            _luxuries.Remove(yours);
            TakeFrom(rival, theirs);
            return null;
        }

        /// <summary>What they pay, in materials. More for what they like, little for what they make themselves.</summary>
        public static double SellingPrice(Rival rival, string item)
        {
            Luxury luxury = LuxuryOf(item);
            double engraved = IsEngraved(item) ? EngravingCost / 2.0 : 0.0;
            // gold is gold, whoever buys it
            double share = luxury.Kind == LuxuryKind.Jewellery ? 1.0 : PayByDelight[Delight(rival, luxury)];
            return Math.Round(PriceOf(luxury) * share * (LastOwnerOf(item) == null ? 1.0 : OwnerRaisesPrice) + engraved);
        }

        private static readonly double[] PayByDelight = { .3, .7, .8, 1.1 };

        public string SellLuxury(string rivalId, string item)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNoLuxuries(rival);
            if (refusal != null) return refusal;
            if (rival.AtWar) return "전쟁 중입니다";
            if (!_luxuries.Remove(item)) return "가지고 있지 않습니다";
            Resources.Add(ResourceKind.Materials, SellingPrice(rival, item));
            return null;
        }

        private void TakeFrom(Rival rival, string id)
        {
            rival.Cellar.Remove(id);
            Keep(id);
            Warm(rival, 1.0);
        }

        // --------------------------------------------------------------- sending ---

        /// <summary>In the order of Character. Somebody nervous wonders what you mean by it.</summary>
        private static readonly int[] GunDelight = { 1, 3, 1, 0, 2, 3 };

        /// <summary>A gun is no present for somebody who is afraid of you, or who will not have soldiers.</summary>
        public static bool IsInsult(Rival rival, Luxury luxury)
        {
            return luxury.Kind == LuxuryKind.Guns && luxury.Home != rival.Id && rival.Character == Character.Nervous;
        }

        /// <summary>From 0, not theirs to like, to 3, exactly right.</summary>
        public static int Delight(Rival rival, Luxury luxury)
        {
            if (luxury.Home == rival.Id) return 0;
            if (luxury.Kind == LuxuryKind.Guns) return GunDelight[(int)rival.Character];
            if (luxury.Kind == LuxuryKind.Jewellery) return rival.Character == Character.Vain ? 3 : 2;
            bool isLoved = Favourites[(int)rival.Character] == luxury.Kind
                || (Customs.TryGetValue(rival.Id, out LuxuryKind custom) && custom == luxury.Kind);
            if (isLoved) return 3;
            return luxury.Kind == LuxuryKind.Wine ? 2 : 1;
        }

        public string WhyNotSend(Rival rival, Luxury luxury)
        {
            if (rival == null || rival.Beaten) return "그들은 사라졌습니다";
            if (rival.AtWar && luxury?.Id != PeacePipe) return "전쟁 중입니다. 평화의 파이프만이 통합니다";
            return Sol < rival.NextGiftSol ? "방금 받았습니다. " + (rival.NextGiftSol - Sol) + "솔 뒤에 다시" : null;
        }

        public string SendLuxury(string rivalId, string item)
        {
            Rival rival = RivalById(rivalId);
            Luxury luxury = LuxuryOf(item);
            string refusal = WhyNotSend(rival, luxury);
            if (refusal != null) return refusal;
            if (!_luxuries.Remove(item)) return "가지고 있지 않습니다";

            Warm(rival, WarmthOf(rival, luxury) + (IsEngraved(item) ? EngravingWarms : 0.0));
            if (luxury.Id == PeacePipe)
            {
                rival.Grudge = false;
                Listen(rival);
            }
            rival.Tasted |= 1 << (int)luxury.Kind;
            RestFromGifts(rival);
            return null;
        }

        private static double WarmthOf(Rival rival, Luxury luxury)
        {
            if (IsInsult(rival, luxury)) return -InsultCools;
            if (luxury.Id == PeacePipe && (rival.AtWar || rival.Relation < 0.0)) return PeacePipeWarms;
            double[] byDelight = { TheirOwnWarms, OtherWarms, WineWarms, LovedWarms };
            return byDelight[Delight(rival, luxury)] * RarityWorth[luxury.Rarity];
        }

        private void RestFromGifts(Rival rival) { rival.NextGiftSol = Sol + (Testing ? 0 : GiftEverySols); }

        /// <summary>Whether you know how they feel about this kind, from having sent it before.</summary>
        public static bool HasTasted(Rival rival, LuxuryKind kind) { return (rival.Tasted & (1 << (int)kind)) != 0; }

        // -------------------------------------------------------------- your own hands ---

        /// <summary>Null, or why your workshop cannot do fine work now.</summary>
        public string WhyNoFineWork(double cost)
        {
            if (BestTier(ModuleType.Workshop) == 0) return "작동하는 작업장이 필요합니다";
            return Affords(cost) ? null : "needs " + cost.ToString("F0") + " materials";
        }

        /// <summary>Your name on it. There is no other like it now.</summary>
        public string Engrave(string item)
        {
            if (!_luxuries.Contains(item)) return "가지고 있지 않습니다";
            if (IsEngraved(item)) return "이미 각인되어 있습니다";
            string refusal = WhyNoFineWork(EngravingCost);
            if (refusal != null) return refusal;
            Resources.Consume(ResourceKind.Materials, EngravingCost);
            _luxuries[_luxuries.IndexOf(item)] = item.Insert(IdOf(item).Length, Engraved.ToString());
            return null;
        }

        public string MakeKeepsake(string id)
        {
            Luxury keepsake = LuxuryCatalog.Find(id);
            if (keepsake?.Home != LuxuryCatalog.Workshop) return "여기서는 아무도 그것을 만들 수 없습니다";
            string refusal = WhyNoFineWork(CostToMake(keepsake));
            if (refusal != null) return refusal;
            Resources.Consume(ResourceKind.Materials, CostToMake(keepsake));
            Keep(id);
            return null;
        }
    }
}
