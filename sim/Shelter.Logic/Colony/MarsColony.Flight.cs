using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Presentation;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// FLYING IT YOURSELF. The clock stops while the player flies; what limits them is the battery.
    /// The screen says where the drone is, because only the screen has hills; everything it sees,
    /// what it costs and when it falls out of the sky is decided here.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const double SightRadius = 0.15;
        public const double HomeRadius = 0.09;
        public const int LostDroneSols = 10;
        public const double LostDroneMaterials = 15.0;
        public const int MaxTags = 6;

        /// <summary>The drone in the player's hands, or null.</summary>
        public Flight Flying { get; private set; }

        /// <summary>True when it is close enough to the pad to put down.</summary>
        public bool CanLand
        {
            get { return Flying != null && !Flying.Down && DistanceFromHome(Flying.X, Flying.Y) <= HomeRadius; }
        }

        /// <summary>Null, or why it stays on the ground.</summary>
        public string TakeOff()
        {
            if (Flying != null) return "이미 비행 중입니다";
            string refusal = WhyDronesAreGrounded();
            if (refusal != null) return refusal;
            Resources.Consume(ResourceKind.Power, DronePower);
            double full = BestTier(ModuleType.DronePad) > 1 ? 130.0 : 85.0;
            Flying = new Flight { Battery = full, Full = full, Missiles = DronesArmed ? MissilesPerFlight : 0 };
            return null;
        }

        /// <summary>Moves on by dt seconds. push is 0 hovering, 1 cruising, 2 flat out. Returns what came into view.</summary>
        public List<News> Fly(double dt, double x, double y, double push)
        {
            List<News> seen = new List<News>();
            Flight flight = Flying;
            if (flight == null || flight.Down || dt <= 0.0) return seen;
            flight.X = x;
            flight.Y = y;
            flight.Battery -= dt * (.55 + .45 * Math.Max(0.0, Math.Min(2.0, push)));

            LookAtPlacesBelow(flight, seen);
            foreach (Rival rival in _rivals)
            {
                LookAtRival(rival, flight, dt, seen);
                DodgeShots(rival, flight, dt);
            }
            CheckForCrash(flight);
            return seen;
        }

        private void LookAtPlacesBelow(Flight flight, List<News> seen)
        {
            foreach (MapMarker marker in MapPresenter.Layout(this))
            {
                if (Distance(marker.X, marker.Y, flight.X, flight.Y) > SightRadius) continue;
                MapSite site = Map.ById(marker.SiteId);
                bool isMystery = site.State == MapSiteState.Detected && !site.Charted && marker.Kind == MapMarkerKind.Unknown;
                if (site.State == MapSiteState.Hidden || isMystery)
                {
                    Chart(site);
                    seen.Add(new News(site.Id, "발견: " + Plainly(site.Kind)));
                }
                LookAtQuietOutpost(site.Id, seen);
            }
        }

        private void LookAtQuietOutpost(string siteId, List<News> seen)
        {
            OutpostInstance quiet = _outposts.FirstOrDefault(o => o.SiteId == siteId && o.Silent && !o.Seen);
            if (quiet != null) seen.Add(new News(siteId, Overfly(quiet).Text));
        }

        private void LookAtRival(Rival rival, Flight flight, double dt, List<News> seen)
        {
            double distance = DistanceTo(rival, flight);
            if (distance < SightRadius) LookAtQuietOutpost(rival.Id, seen);
            if (rival.Beaten || distance > SightRadius) return;

            if (Sol + 20 > rival.KnownUntilSol)
            {
                rival.KnownUntilSol = Sol + 30;
                seen.Add(new News(rival.Id, rival.Name + " 병력 " + rival.Strength + ", " + Plans(rival)));
            }
            bool theyShootBack = !rival.HasAgreement && distance < SightRadius * .75;
            if (theyShootBack) flight.Hull -= dt * .09;
        }

        private static void CheckForCrash(Flight flight)
        {
            if (flight.Hull <= 0.0)
            {
                flight.Hull = 0.0;
                flight.Down = true;
                flight.Why = "격추됨";
                return;
            }
            if (flight.Battery > 0.0) return;

            // Over the pad there is always enough left to put it down.
            flight.Down = DistanceFromHome(flight.X, flight.Y) > HomeRadius;
            flight.Battery = flight.Down ? 0.0 : 0.01;
            flight.Why = flight.Down ? "배터리가 방전되었습니다" : null;
        }

        /// <summary>
        /// Marks the ground below as a place for a second base. rough is 0 flat .. 1 broken: broken
        /// ground is easy to hold and slow to build on. Returns the new place's id, or null.
        /// </summary>
        public string Tag(double x, double y, double rough)
        {
            double distance = Math.Sqrt(x * x + y * y);
            if (Flying == null || Flying.Down || distance < .22 || distance > 1.1) return null;
            int tagged = Map.Sites.Count(s => s.Kind == MapSiteKind.BaseSpot && s.State != MapSiteState.Exploited);
            if (tagged >= MaxTags) return null;
            if (MapPresenter.Markers(this).Any(m => Distance(m.X, m.Y, x, y) < .1)) return null;

            int number = 1;
            while (Map.ById("tag" + number) != null) number++;
            int ring = Math.Max(1, Math.Min(6, 1 + (int)Math.Round((distance - .25) / .15)));
            MapSite spot = new MapSite("tag" + number, "표시 지점 " + number, ring, MapSiteKind.BaseSpot, 1.0,
                Math.Round(x * 100, 1), Math.Round(y * 100, 1), null,
                rough > .5 ? TerrainKind.Highland : TerrainKind.Plain);
            Map.Add(spot);
            Chart(spot);
            Flying.Tagged.Add(spot.Id);
            return spot.Id;
        }

        /// <summary>
        /// Ends the flight. On the pad it recharges for a sol. Anywhere else the drone is lost and the
        /// workshop makes another, which takes time and materials. What it saw is kept either way.
        /// </summary>
        public bool Land()
        {
            if (Flying == null) return false;
            bool isHome = CanLand;
            Flying = null;
            if (!isHome)
            {
                double price = Math.Min(LostDroneMaterials, Resources.AmountOf(ResourceKind.Materials));
                Resources.Consume(ResourceKind.Materials, price);
            }
            _drones.Add(new DroneFlight
            {
                TargetId = isHome ? DroneFlight.Charging : DroneFlight.Rebuilding,
                BackSol = Sol + (isHome ? 1 : LostDroneSols),
            });
            if (Testing) Refresh();
            return isHome;
        }

        private static double DistanceFromHome(double x, double y) { return Distance(x, y, 0, 0); }

        private static double Distance(double ax, double ay, double bx, double by)
        {
            return Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
        }
    }
}
