using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Map
{
    /// <summary>
    /// Generates a plausible patch of Mars.
    ///
    /// PROCEDURAL BY DESIGN, not by laziness: "there is always another site" is the
    /// anti-stagnation engine, and hand-authoring enough territory to sustain that
    /// is the content risk flagged in §8. Only the story beats are hand-placed.
    ///
    /// The generator works in two passes, and the order is the whole point:
    ///
    ///   1. lay down REGIONS of terrain in rings around the colony
    ///   2. scatter sites INSIDE each region, weighted by what that terrain holds
    ///
    /// Doing it that way means ice sits in crater floors and ice margins, lava tubes
    /// only exist in volcanic provinces, and wrecks cluster on the low flat plains
    /// where a lander could actually survive. Uniform random scatter would produce
    /// the same site counts and none of the meaning.
    /// </summary>
    public static class MapGenerator
    {
        /// <summary>
        /// World units between concentric rings. Sites sit at roughly
        /// <c>ring * WorldUnitsPerRing</c> from the colony, plus jitter.
        ///
        /// Named because the map VIEW has to normalise against it, and a 40.0 duplicated
        /// across the generator and the presenter is a silent misdraw waiting to happen —
        /// the first version of the presenter assumed coordinates were ring numbers and
        /// pushed markers eight times off the edge of the screen.
        /// </summary>
        public const double WorldUnitsPerRing = 40.0;

        /// <summary>
        /// Most a site can stray beyond its ring radius: radial scatter plus the jitter
        /// that spreads sites around their region centre. The view adds this as margin so
        /// the outermost sites still land inside the widget.
        /// </summary>
        public const double MaxJitterFromRing = 30.0;

        /// <summary>Radians, as rounded as the first saved map had them. Changing it moves everything.</summary>
        private const double FullCircle = 6.28318;

        /// <summary>Regions per ring. The world widens as it gets further away.</summary>
        private static readonly int[] RegionsPerRing = { 0, 2, 3, 3, 4, 4, 5 };

        /// <summary>Sites per region, by ring. Distance pays.</summary>
        private static readonly int[] SitesPerRegion = { 0, 2, 2, 3, 3, 4, 4 };

        public static ColonyMap Generate(IRandomSource rng, int rings = 6)
        {
            return Generate(rng, LandingSites.UtopiaPlanitia, rings);
        }

        /// <summary>
        /// Generates the terrain around a REAL landing site. The region's actual
        /// geology drives what is out there — canyon country at Melas Chasma, lava
        /// tubes on the Tharsis flank, crater floors and ice in Hellas.
        /// </summary>
        public static ColonyMap Generate(IRandomSource rng, LandingSite site, int rings = 6)
        {
            ColonyMap map = new ColonyMap(rng);
            map.SetLandingSite(site);
            for (int ring = 1; ring <= rings && ring < RegionsPerRing.Length; ring++)
            {
                for (int i = 0; i < RegionsPerRing[ring]; i++) AddRegion(map, rng, site, ring, i);
            }
            AddHighGround(map, rng, site);
            AddCargoLanders(map, rng);
            AddStoryBeats(map, rings);
            return map;
        }

        private static void AddRegion(ColonyMap map, IRandomSource rng, LandingSite site, int ring, int index)
        {
            // Spread regions around the colony, jittered so rings do not look
            // like clock faces.
            int count = RegionsPerRing[ring];
            double baseAngle = (2.0 * Math.PI * index) / count;
            double angle = baseAngle + (rng.NextDouble() - 0.5) * (Math.PI / count);
            double radius = ring * WorldUnitsPerRing + rng.NextDouble() * 18.0;

            TerrainKind terrain = PickTerrain(rng, ring, site);
            MapRegion region = new MapRegion(
                "r" + (map.Regions.Count + 1),
                RegionName(terrain, rng),
                terrain,
                Math.Round(Math.Cos(angle) * radius, 1),
                Math.Round(Math.Sin(angle) * radius, 1),
                ring);
            map.AddRegion(region);
            for (int i = 0; i < SitesPerRegion[ring]; i++) AddSite(map, rng, region, site.YieldMultiplier);
        }

        private static void AddSite(ColonyMap map, IRandomSource rng, MapRegion region, double yieldMultiplier)
        {
            MapSiteKind kind = PickKindFor(region.Terrain, rng);
            // Yield scales with distance — the far map must be worth the fuel.
            double yield = Math.Round(
                (0.6 + 0.35 * region.Ring) * (0.7 + rng.NextDouble() * 0.6) * yieldMultiplier, 2);
            double jitterX = (rng.NextDouble() - 0.5) * 22.0;
            double jitterY = (rng.NextDouble() - 0.5) * 22.0;
            bool requiresFlight = IsFlightOnly(region.Terrain, rng);
            int number = map.Sites.Count + 1;

            map.Add(new MapSite(
                "s" + number,
                SiteLabel(kind) + " " + number.ToString("D2"),
                region.Ring, kind, yield,
                Math.Round(region.X + jitterX, 1),
                Math.Round(region.Y + jitterY, 1),
                region.Id, region.Terrain, requiresFlight));
        }

        /// <summary>
        /// Canyon floors and steep crater interiors are flight-only —
        /// no wheel gets down there, whatever the distance.
        /// </summary>
        private static bool IsFlightOnly(TerrainKind terrain, IRandomSource rng)
        {
            switch (terrain)
            {
                case TerrainKind.Canyon: return rng.NextDouble() < 0.55;
                case TerrainKind.CraterField: return rng.NextDouble() < 0.25;
                default: return false;
            }
        }

        /// <summary>
        /// Transmission sites: somewhere with clear sky. Where they sit depends on the ground —
        /// a plain has ridges close by, a canyon floor means climbing out.
        /// </summary>
        private static void AddHighGround(ColonyMap map, IRandomSource rng, LandingSite site)
        {
            bool boxedIn = site.TerrainWeights.TryGetValue(TerrainKind.Canyon, out double canyon) && canyon > 0.35;
            for (int i = 0; i < 2; i++)
            {
                int ring = boxedIn ? 2 + i : 1 + i;
                MapRegion host = map.Regions.FirstOrDefault(r => r.Ring == ring);
                double angle = rng.NextDouble() * FullCircle;
                double radius = ring * WorldUnitsPerRing;
                MapSite ridge = new MapSite(
                    "ridge" + (i + 1),
                    (boxedIn ? "협곡 가장자리 " : "능선 ") + (i + 1),
                    ring, MapSiteKind.HighGround, 1.0,
                    Math.Round(Math.Cos(angle) * radius, 1),
                    Math.Round(Math.Sin(angle) * radius, 1),
                    host?.Id,
                    host?.Terrain ?? TerrainKind.Highland);
                map.Add(ridge);
                // You can SEE high ground from the landing site — it is on the horizon.
                // You still have to get there and survey it.
                ridge.Detect();
            }
        }

        /// <summary>
        /// Pre-deployed cargo, landed years before the crew on an earlier transfer window. Mission
        /// control gave the coordinates, so these arrive on the map already DETECTED — the
        /// prologue's reason to go outside while still cut off.
        /// </summary>
        private static void AddCargoLanders(ColonyMap map, IRandomSource rng)
        {
            MapRegion nearest = map.Regions.FirstOrDefault(r => r.Ring == 1);
            for (int i = 0; i < 3; i++)
            {
                int ring = 1 + (i / 2);
                MapRegion host = map.Regions.FirstOrDefault(r => r.Ring == ring) ?? nearest;
                double angle = rng.NextDouble() * FullCircle;
                double radius = ring * WorldUnitsPerRing;
                MapSite cache = new MapSite(
                    "cache" + (i + 1),
                    "화물 착륙선 " + (char)('A' + i),
                    ring, MapSiteKind.PreDeployedCache,
                    // Condition doubles as yield: landing is hard, and not everything
                    // that came down came down well.
                    Math.Round(0.35 + rng.NextDouble() * 0.85, 2),
                    Math.Round(Math.Cos(angle) * radius, 1),
                    Math.Round(Math.Sin(angle) * radius, 1),
                    host?.Id,
                    host?.Terrain ?? TerrainKind.Plain);
                map.Add(cache);
                cache.Detect();
            }
        }

        /// <summary>
        /// Hand-placed story beats, always in the far map so they gate on the
        /// final vehicle tier rather than being stumbled into on sol 3.
        /// </summary>
        private static void AddStoryBeats(ColonyMap map, int rings)
        {
            map.AddRegion(new MapRegion("r_signal", "케르베로스 포사이", TerrainKind.VolcanicField, 0, rings * 44.0, rings));
            map.Add(new MapSite("signal", "이상 신호", rings, MapSiteKind.SignalSource,
                0.0, 0, rings * 44.0, "r_signal", TerrainKind.VolcanicField));
            map.Add(new MapSite("anom1", "미분류 구조물", rings - 1, MapSiteKind.Anomaly,
                0.0, 18, (rings - 1) * 42.0, "r_signal", TerrainKind.Canyon));
        }

        /// <summary>
        /// Terrain drawn from the LANDING SITE'S OWN GEOLOGY. Melas Chasma is mostly
        /// canyon; the Tharsis flank is mostly volcanic; Hellas is crater floor and
        /// ice. That is what makes each start a different game rather than a reskin.
        ///
        /// The near rings are nudged toward the region's dominant terrain, because a
        /// colony sits IN a place — the exotic country is further out.
        /// </summary>
        private static TerrainKind PickTerrain(IRandomSource rng, int ring, LandingSite site)
        {
            // Near the colony, lean harder into the region's character.
            double emphasis = ring <= 2 ? 1.6 : 1.0;

            double total = 0.0;
            foreach (KeyValuePair<TerrainKind, double> entry in site.TerrainWeights)
                total += Weighted(entry, emphasis);

            double roll = rng.NextDouble() * total;
            foreach (KeyValuePair<TerrainKind, double> entry in site.TerrainWeights)
            {
                roll -= Weighted(entry, emphasis);
                if (roll <= 0.0) return entry.Key;
            }
            return TerrainKind.Plain;
        }

        private static double Weighted(KeyValuePair<TerrainKind, double> entry, double emphasis)
        {
            // Emphasis only amplifies what the region already favours.
            return entry.Value > 0.25 ? entry.Value * emphasis : entry.Value;
        }

        /// <summary>
        /// WHAT A LANDFORM HOLDS: each kind of site with the roll it is found below, in order.
        /// Each weighting is grounded:
        ///
        ///  - ice sits in crater floors and mid-latitude debris-covered glaciers
        ///    (MARSIS/SHARAD radar, Phoenix)
        ///  - lava tubes exist only where lava flowed, and are a real proposed
        ///    habitat strategy because they shield radiation
        ///  - canyons and crater central peaks expose deep, ancient rock — which is
        ///    where the scarcer metals are
        ///  - wrecks cluster on low flat plains, because that is the only terrain a
        ///    lander survives. The hardware is where the hardware could land.
        /// </summary>
        private static (double Below, MapSiteKind Kind)[] SitesIn(TerrainKind terrain)
        {
            switch (terrain)
            {
                case TerrainKind.PolarMargin: return new[]
                {
                    (0.75, MapSiteKind.IceDeposit),
                    (0.90, MapSiteKind.OreDeposit),
                    (1.0, MapSiteKind.Wreck),
                };
                case TerrainKind.CraterField: return new[]
                {
                    (0.40, MapSiteKind.IceDeposit),
                    (0.62, MapSiteKind.RareMetals),   // central peaks
                    (0.85, MapSiteKind.OreDeposit),
                    (1.0, MapSiteKind.Wreck),
                };
                case TerrainKind.VolcanicField: return new[]
                {
                    (0.45, MapSiteKind.LavaTube),
                    (0.78, MapSiteKind.OreDeposit),   // basalt
                    (0.92, MapSiteKind.RareMetals),
                    (1.0, MapSiteKind.Anomaly),
                };
                case TerrainKind.Canyon: return new[]
                {
                    (0.42, MapSiteKind.RareMetals),   // exposed strata
                    (0.64, MapSiteKind.LavaTube),
                    (0.84, MapSiteKind.IceDeposit),
                    (0.95, MapSiteKind.OreDeposit),
                    (1.0, MapSiteKind.Anomaly),
                };
                case TerrainKind.Highland: return new[]
                {
                    (0.48, MapSiteKind.OreDeposit),
                    (0.72, MapSiteKind.RareMetals),
                    (0.90, MapSiteKind.IceDeposit),
                    (1.0, MapSiteKind.Wreck),
                };
                // Plain — flat, low, and where things landed.
                default: return new[]
                {
                    (0.42, MapSiteKind.Wreck),
                    (0.78, MapSiteKind.OreDeposit),
                    (0.92, MapSiteKind.IceDeposit),
                    (1.0, MapSiteKind.RareMetals),
                };
            }
        }

        private static MapSiteKind PickKindFor(TerrainKind terrain, IRandomSource rng)
        {
            double roll = rng.NextDouble();
            return SitesIn(terrain).First(site => roll < site.Below).Kind;
        }

        // --- naming -----------------------------------------------------------
        // Real Martian convention: a Latin proper name plus a descriptor term.

        private static readonly string[] ProperNames =
        {
            "Acidalia", "Utopia", "Elysium", "Arcadia", "Hellas", "Argyre", "Chryse",
            "Isidis", "Amazonis", "Tharsis", "Tempe", "Sirenum", "Cimmeria", "Noachis",
            "Aonia", "Tyrrhena", "Promethei", "Vastitas", "Meridiani", "Solis"
        };

        private static readonly string[] Descriptors =
        {
            "Planitia", "Terra", "Chasma", "Patera", "Fossae", "Labyrinthus",
            "Mensae", "Planum", "Dorsa", "Cavi"
        };

        private static string RegionName(TerrainKind terrain, IRandomSource rng)
        {
            string proper = ProperNames[rng.NextInt(0, ProperNames.Length)];
            switch (terrain)
            {
                case TerrainKind.Plain: return proper + " Planitia";
                case TerrainKind.Highland: return proper + " Terra";
                case TerrainKind.Canyon: return proper + " Chasma";
                case TerrainKind.VolcanicField: return proper + " Fossae";
                case TerrainKind.CraterField: return proper + " Cavi";
                case TerrainKind.PolarMargin: return proper + " Mensae";
                default: return proper + " " + Descriptors[rng.NextInt(0, Descriptors.Length)];
            }
        }

        private static string SiteLabel(MapSiteKind kind)
        {
            switch (kind)
            {
                case MapSiteKind.IceDeposit: return "Ice Field";
                case MapSiteKind.OreDeposit: return "Ferric Outcrop";
                case MapSiteKind.RareMetals: return "Metallic Vein";
                case MapSiteKind.Wreck: return "Debris Field";
                case MapSiteKind.LavaTube: return "Lava Tube";
                case MapSiteKind.Anomaly: return "Unclassified Structure";
                default: return "Anomalous Transmission";
            }
        }
    }
}
