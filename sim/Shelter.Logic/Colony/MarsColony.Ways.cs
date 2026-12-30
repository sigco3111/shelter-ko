using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Colony
{
    /// <summary>How a team travels. The numbers are in saved games.</summary>
    public enum TripWay { Walk = 0, Jet = 1, Rover = 2, Hopper = 3, Rail = 4 }

    /// <summary>How a team would go, or why it cannot.</summary>
    public sealed class TripPlan
    {
        public TripWay Way;
        public double Fuel;
        public int Sols;

        /// <summary>Null when they can go.</summary>
        public string Refusal;
    }

    /// <summary>
    /// SEVERAL TEAMS AT ONCE (asked for, 2026-12-23). The rover stays when the hopper is built, so there are two
    /// vehicles. A team takes the best one that is free, and walks when it is not too far and nothing is.
    /// </summary>
    public sealed partial class MarsColony
    {
        /// <summary>As far as anybody walks when there is nothing to ride in.</summary>
        private const int LongWalkRing = 2;

        /// <summary>First sol the rover can leave again, for a colony that also has a hopper.</summary>
        public int RoverReadySol { get; internal set; }

        private TripWay BestVehicle { get { return Vehicle.CanFly ? TripWay.Hopper : TripWay.Rover; } }

        /// <summary>The team that has this vehicle, or null when it is at home.</summary>
        public Expedition InVehicle(TripWay way) { return _expeditions.FirstOrDefault(e => e.Way == way); }

        public TripPlan PlanTrip(string siteId, ICollection<string> crewIds, int escorts = 0)
        {
            MapSite site = Map.ById(siteId);
            if (site == null || !site.IsAvailable) return new TripPlan { Refusal = "그곳에서 할 일이 남아 있지 않습니다" };
            if (ExpeditionTo(siteId) != null) return new TripPlan { Refusal = "이미 팀이 가 있습니다" };
            List<TripPlan> plans = WaysTo(site, crewIds).Select(way => PlanBy(way, site, crewIds.Count, escorts)).ToList();
            if (plans.Count == 0) return new TripPlan { Refusal = "너무 멉니다" };
            return plans.FirstOrDefault(p => p.Refusal == null) ?? plans.OrderBy(p => p.Sols).First();
        }

        /// <summary>The ways there are at all, best first.</summary>
        private IEnumerable<TripWay> WaysTo(MapSite site, ICollection<string> crewIds)
        {
            if (IsWalk(site)) { yield return TripWay.Walk; yield break; }
            if (GoesByRail(site)) yield return TripWay.Rail;
            if (CanFlyTo(site, crewIds)) yield return TripWay.Jet;
            if (Vehicle.CanFly && (site.Ring <= EffectiveReach || IsNearWonBase(site))) yield return TripWay.Hopper;
            if (Vehicle.Tier >= VehicleTier.Rover && !site.RequiresFlight && (site.Ring <= RoverReach || IsNearWonBase(site))) yield return TripWay.Rover;
            if (!site.RequiresFlight && site.Ring <= LongWalkRing) yield return TripWay.Walk;
        }

        private int RoverReach { get { return Vehicle.CanFly ? VehicleCatalog.Rover.MaxRange : EffectiveReach; } }

        /// <summary>With a refusal, Sols says how long until that changes, so the soonest can be told.</summary>
        private TripPlan PlanBy(TripWay way, MapSite site, int people, int escorts)
        {
            TripPlan plan = new TripPlan { Way = way, Sols = LegBy(way, site), Fuel = FuelBy(way, site, people) };
            if (escorts > EscortSeats || (people > 0 && escorts >= people)) return Refuse(plan, "경비가 너무 많습니다", LongTime);
            int seats = SeatsIn(way);
            if (people - escorts > seats) return Refuse(plan, NameOf(way) + "에는 " + seats + "명만 탈 수 있습니다", LongTime);
            int wait = WaitFor(way);
            if (wait > 0) return Refuse(plan, "the " + NameOf(way) + " is ready in " + wait + (wait == 1 ? " sol" : " sols"), wait);
            if (Resources.Has(ResourceKind.Fuel, plan.Fuel)) return plan;
            return Refuse(plan, "연료가 " + Math.Ceiling(plan.Fuel) + " 필요합니다", 0);
        }

        private const int LongTime = 999;

        private static TripPlan Refuse(TripPlan plan, string why, int sols)
        {
            plan.Refusal = why;
            plan.Sols = sols;
            return plan;
        }

        private static string NameOf(TripWay way) { return way == TripWay.Hopper ? "hopper" : way == TripWay.Rover ? "rover" : "team"; }

        private int SeatsIn(TripWay way) { return way == TripWay.Rover ? VehicleCatalog.Rover.CrewCapacity : Vehicle.CrewCapacity; }

        private int LegBy(TripWay way, MapSite site)
        {
            if (Testing || way == TripWay.Jet || way == TripWay.Hopper) return 1;
            if (way == TripWay.Rail) return RingsFromWonBase(site, o => HasRail(o));
            return way == TripWay.Walk ? site.Ring : Math.Max(1, (site.Ring + 1) / 2);
        }

        private double FuelBy(TripWay way, MapSite site, int people)
        {
            switch (way)
            {
                case TripWay.Walk: case TripWay.Rail: return 0.0;
                case TripWay.Jet: return JetFuel * people;
                case TripWay.Rover: return VehicleCatalog.Rover.FuelCostFor(site.Ring);
                default: return VehicleCatalog.Lander.FuelCostFor(site.Ring);
            }
        }

        /// <summary>Sols until this vehicle can leave.</summary>
        private int WaitFor(TripWay way)
        {
            if (way != TripWay.Rover && way != TripWay.Hopper) return 0;
            Expedition team = InVehicle(way);
            if (team != null) return Math.Max(1, team.DueSol - Sol + (team.Phase == ExpeditionPhase.Homebound ? 0 : team.LegSols));
            return Math.Max(0, (way == BestVehicle ? VehicleReadySol : RoverReadySol) - Sol);
        }

        /// <summary>It is looked over before it leaves again, longer after a longer trip.</summary>
        private void ServiceAfter(TripWay way, MapSite site)
        {
            if (way != TripWay.Rover && way != TripWay.Hopper) return;
            int ready = Sol + 1 + (BestTier(ModuleType.VehicleBay) > 1 ? site.Ring / 2 : site.Ring);
            if (way == BestVehicle) VehicleReadySol = ready;
            else RoverReadySol = ready;
        }

        /// <summary>For saves from when a team only remembered whether it flew by jetpack.</summary>
        internal TripWay WayFromBefore(string siteId, bool byJet)
        {
            if (byJet) return TripWay.Jet;
            MapSite site = Map.ById(siteId);
            return site == null || IsWalk(site) ? TripWay.Walk : BestVehicle;
        }
    }
}
