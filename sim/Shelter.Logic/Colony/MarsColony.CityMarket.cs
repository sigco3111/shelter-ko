using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>The market. Selling is easy and pays less every time, so it can never replace a healthy colony.</summary>
    public sealed partial class MarsColony
    {
        /// <summary>How much of something goes in one load.</summary>
        public const double CityLoad = 20.0;
        private const int WaresOnShow = 4, SolsBetweenWares = 6;
        private const double DearerInTown = 2.0, PaysInTown = 1.4, LessForOneMore = .88, ForgottenPerSol = .2;

        /// <summary>Credits for a load, before anybody has had enough of it.</summary>
        private static readonly Dictionary<ResourceKind, double> LoadPrices = new Dictionary<ResourceKind, double>
        {
            [ResourceKind.Food] = 22.0, [ResourceKind.LifeSupport] = 14.0, [ResourceKind.Materials] = 24.0,
            [ResourceKind.Fuel] = 30.0, [ResourceKind.Stone] = 12.0,
        };

        public static IEnumerable<ResourceKind> SellableInCity { get { return LoadPrices.Keys; } }

        private void AdvanceMarket()
        {
            City.Glut = Math.Max(0.0, City.Glut - ForgottenPerSol);
            City.GoodsGlut = Math.Max(0.0, City.GoodsGlut - ForgottenPerSol);
            if (!CityHas(CityPlace.Market) || Sol < City.NextWaresSol) return;
            City.NextWaresSol = Sol + SolsBetweenWares;
            List<Luxury> choice = LuxuryCatalog.All.Concat(TreasureCatalog.Jewellery)
                .Where(l => l.Home != LuxuryCatalog.Workshop && !_luxuries.Any(item => IdOf(item) == l.Id) && !IsOutThere(l))
                .OrderBy(_ => _rng.NextDouble()).ToList();
            City.Wares = choice.Where(l => l.Rarity == 3).Take(1).Concat(choice.Where(l => l.Rarity < 3)).Take(WaresOnShow)
                .Select(l => new CityWare { Item = l.Id, Price = Math.Round(PriceOf(l) * DearerInTown * (.8 + _rng.NextDouble() * .5) / 5.0) * 5.0 })
                .ToList();
        }

        public string BuyInCity(string item)
        {
            if (!CityHas(CityPlace.Market)) return "아직 시장이 없습니다";
            CityWare ware = City.Wares.FirstOrDefault(w => w.Item == item);
            if (ware == null) return "누군가 방금 사 갔습니다";
            if (!PayCredits(ware.Price)) return ware.Price.ToString("F0") + " 크레딧이 필요합니다";
            City.Wares.Remove(ware);
            Keep(item);
            return null;
        }

        public double CityPays(string item)
        {
            Luxury luxury = LuxuryOf(item);
            double worth = PriceOf(luxury) * (LastOwnerOf(item) == null ? 1.0 : OwnerRaisesPrice) + (IsEngraved(item) ? EngravingCost / 2.0 : 0.0);
            return Math.Round(worth * PaysInTown * Math.Pow(LessForOneMore, City.Glut));
        }

        public string SellInCity(string item)
        {
            if (!CityHas(CityPlace.Market)) return "아직 시장이 없습니다";
            if (!_luxuries.Contains(item)) return "가지고 있지 않습니다";
            Credits += CityPays(item);
            _luxuries.Remove(item);
            City.Glut += 1.0;
            return null;
        }

        public double CityPaysForLoad(ResourceKind kind)
        {
            return Math.Round(LoadPrices[kind] * Math.Pow(LessForOneMore, City.GoodsGlut));
        }

        public string SellLoad(ResourceKind kind)
        {
            if (!CityHas(CityPlace.Market)) return "아직 시장이 없습니다";
            if (!LoadPrices.ContainsKey(kind)) return "아무도 사지 않습니다";
            if (!Resources.Has(kind, CityLoad)) return "한 짐도 되지 않습니다";
            Resources.Consume(kind, CityLoad);
            Credits += CityPaysForLoad(kind);
            City.GoodsGlut += 1.0;
            return null;
        }
    }
}
