using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Map;

namespace Shelter.Logic.Presentation
{
    /// <summary>
    /// Turns colony state into something drawable. PURE — no I/O, no state.
    ///
    /// Every decision about what the player can see lives here rather than in the view,
    /// for three reasons: fog of war is a RULE and rules do not belong in rendering code;
    /// the same reasoning feeds the text renderer and the web page; and a presenter
    /// with no renderer can be unit-tested.
    /// </summary>
    public static class MapPresenter
    {
        /// <summary>
        /// Builds the marker list. HIDDEN SITES ARE NOT RETURNED AT ALL — not returned
        /// and flagged invisible, which would put the whole map one bug away from leaking
        /// through to the screen.
        /// </summary>
        public static List<MapMarker> Markers(MarsColony colony)
        {
            List<MapMarker> markers = Layout(colony);
            // Now drop what the player has not found. Hidden sites are removed ENTIRELY
            // rather than flagged invisible — a flag would leave the whole map one view
            // bug away from leaking.
            HashSet<string> visible = new HashSet<string>(
                colony.Map.Sites.Where(s => s.IsKnown).Select(s => s.Id));
            markers.RemoveAll(m => !visible.Contains(m.SiteId));
            return markers;
        }

        /// <summary>Where everything stands, found or not. For the rules only: a drone has to be able to find things.</summary>
        public static List<MapMarker> Layout(MarsColony colony)
        {
            if (colony == null) throw new ArgumentNullException(nameof(colony));

            int outermostRing = OutermostRing(colony.Map);

            // LAID OUT AGAINST EVERY SITE, THEN FILTERED.
            //
            // De-overlap depends on which markers share a ring, so computing it from the
            // VISIBLE subset would move a marker every time a sweep revealed a neighbour —
            // the player would watch the map rearrange itself as they explored and could
            // never learn where anything is. Laying out the full set makes a site's screen
            // position a fixed property of the map for the whole game. Hidden sites reserve
            // their space and are then dropped, which is why the map has gaps in it: those
            // gaps are the things you have not found yet.
            List<MapMarker> markers = new List<MapMarker>();
            foreach (MapSite s in colony.Map.Sites)
            {
                // SOME THINGS DO NOT NEED SURVEYING TO BE IDENTIFIED. Earth radioed the
                // coordinates of its own cargo landers, and you can see a ridge line from
                // where you are standing. Redacting these would have broken the prologue
                // outright: the player could not tell a supply cache from a random ping,
                // and could not choose high ground for the comms mast — which is objective
                // one. Only a site found by SWEEPING is genuinely anonymous.
                bool surveyed = s.State != MapSiteState.Detected || s.Charted || IdentityIsObvious(s.Kind);
                markers.Add(new MapMarker
                {
                    SiteId = s.Id,
                    // AN UNSURVEYED SITE DOES NOT GET TO ADVERTISE ITSELF. You swept a
                    // return off it; you do not yet know it is ice.
                    // A CONTACT NEEDS A NAME YOU CAN SAY OUT LOUD. Ten rows all reading
                    // "Unsurveyed contact" are indistinguishable in a list, so the player
                    // cannot choose between them or describe which one they mean. The
                    // designation is derived from the site id, so it is stable across
                    // sweeps and across a save/load.
                    Label = surveyed ? s.Name : "접촉 " + Designation(s.Id),
                    X = s.Kind == MapSiteKind.BaseSpot ? s.X / 100.0 : RingX(s, outermostRing),
                    Y = s.Kind == MapSiteKind.BaseSpot ? s.Y / 100.0 : RingY(s, outermostRing),
                    Ring = s.Ring,
                    Kind = surveyed ? KindOf(s.Kind) : MapMarkerKind.Unknown,
                    State = StateOf(s.State),
                    Reachable = Reachable(colony, s, out string why),
                    Unreachable = why,
                    Terrain = TerrainWord(s.Terrain),
                    KnownYield = surveyed ? s.Yield : 0.0
                });
            }
            // Ground the player marked stays exactly where they marked it.
            DeOverlap(markers.Where(m => m.Kind != MapMarkerKind.Spot).ToList());
            return markers;
        }

        /// <summary>
        /// Minimum gap between two markers, in normalised units (the plot is 2 wide).
        ///
        /// Sized a little ABOVE the drawn marker (56 units in a roughly 1000-unit plot,
        /// so ~0.11 wide) rather than exactly at it. The margin matters: at exactly marker
        /// width the inner rings satisfy the constraint by having every marker just touch
        /// its neighbour, which is technically not overlapping and still unreadable. The
        /// extra tips a crowded inner ring over into the even-distribution path below,
        /// where it is spread around the whole circle instead of clumped on one arc.
        ///
        /// Must stay BELOW the ring gap (1/outermost) or adjacent rings start colliding.
        /// </summary>
        public const double MinMarkerSeparation = 0.14;

        private const double FullCircle = 2.0 * Math.PI;

        /// <summary>
        /// Nudges colliding markers apart ALONG THEIR RING.
        ///
        /// WHY THIS IS NEEDED AT ALL: MapGenerator scatters several sites around a shared
        /// region centre, so genuinely distinct sites land within a few world units of each
        /// other. Rendered, they stack into a knot that cannot be read or tapped — and the
        /// worst of it lands near the colony, on the sites the player touches most. Radial
        /// spreading opened up the outer field and did nothing for this, because these
        /// markers are at the SAME radius, not merely close to the middle.
        ///
        /// Ring is preserved exactly and bearing ORDER is preserved exactly; only the exact
        /// bearing moves, and only as far as it must. That trade is deliberate: a map whose
        /// markers you cannot tell apart has already lost more information than a few
        /// degrees of bearing carries.
        /// </summary>
        private static void DeOverlap(List<MapMarker> markers)
        {
            foreach (IGrouping<int, MapMarker> ring in markers.GroupBy(m => m.Ring)) SpreadRing(ring.ToList());
        }

        private static void SpreadRing(List<MapMarker> ring)
        {
            if (ring.Count < 2) return;

            // Radius is constant within a ring by construction, but sites carry jitter,
            // so take the mean and place the whole ring on it. That also tidies the
            // ragged banding the jitter produces.
            double radius = ring.Average(m => Math.Sqrt(m.X * m.X + m.Y * m.Y));
            if (radius < 1e-6) return;

            List<MapMarker> inOrder = ring.OrderBy(BearingOf).ToList();
            double[] bearings = SpacedOut(inOrder.Select(BearingOf).ToArray(), SmallestAngleBetween(radius));
            for (int i = 0; i < inOrder.Count; i++) Place(inOrder[i], bearings[i], radius);
        }

        private static double BearingOf(MapMarker marker) { return Math.Atan2(marker.Y, marker.X); }

        /// <summary>
        /// Angular gap that keeps two markers MinMarkerSeparation apart on this radius.
        /// Chord to angle: theta = 2*asin(chord / 2r). Capped when the ring is too tight to satisfy.
        /// </summary>
        private static double SmallestAngleBetween(double radius)
        {
            return 2.0 * Math.Asin(Math.Min(1.0, MinMarkerSeparation / (2.0 * radius)));
        }

        /// <summary>The same bearings, in the same order, at least the smallest gap apart where they fit.</summary>
        private static double[] SpacedOut(double[] bearings, double minGap)
        {
            // TOO MANY TO FIT: spread the whole ring evenly rather than jamming them
            // against each other. Bearing order still holds, which is what a player
            // actually reads off the map.
            if (minGap * bearings.Length > FullCircle) return SpreadEvenly(bearings[0], bearings.Length);

            // One forward pass pushing each marker just clear of its predecessor, then
            // a wrap-around check so the last and first do not collide across 0 degrees.
            double[] placed = PushApart(bearings, minGap);
            double wrap = placed[0] + FullCircle - placed[placed.Length - 1];
            if (wrap >= minGap) return placed;

            // Rotate the whole ring by half the deficit and re-space evenly: any
            // local fix here just moves the collision somewhere else on the circle.
            return SpreadEvenly(placed[0] - (minGap - wrap) * 0.5, placed.Length);
        }

        private static double[] PushApart(double[] bearings, double minGap)
        {
            double[] placed = new double[bearings.Length];
            placed[0] = bearings[0];
            for (int i = 1; i < bearings.Length; i++) placed[i] = Math.Max(bearings[i], placed[i - 1] + minGap);
            return placed;
        }

        private static double[] SpreadEvenly(double start, int count)
        {
            double step = FullCircle / count;
            return Enumerable.Range(0, count).Select(i => start + i * step).ToArray();
        }

        private static void Place(MapMarker marker, double angle, double radius)
        {
            marker.X = Math.Cos(angle) * radius;
            marker.Y = Math.Sin(angle) * radius;
        }

        /// <summary>
        /// The named ground the markers sit on, for the regions the player has found
        /// something in.
        ///
        /// Each patch is centred on ITS OWN MARKERS rather than the region's true
        /// coordinates, because sites are laid out by ring and then de-overlapped — a patch
        /// drawn where the region really is would not contain its own sites.
        /// </summary>
        public static List<MapTerrainPatch> Terrain(MarsColony colony)
        {
            if (colony == null) throw new ArgumentNullException(nameof(colony));

            List<MapMarker> markers = Markers(colony);
            Dictionary<string, MapMarker> byId = new Dictionary<string, MapMarker>();
            foreach (MapMarker m in markers) byId[m.SiteId] = m;

            List<MapTerrainPatch> patches = new List<MapTerrainPatch>();
            foreach (MapRegion region in colony.Map.Regions)
            {
                List<MapMarker> mine = new List<MapMarker>();
                foreach (MapSite s in colony.Map.SitesIn(region.Id))
                {
                    MapMarker m;
                    if (byId.TryGetValue(s.Id, out m)) mine.Add(m);
                }
                if (mine.Count == 0) continue;      // nothing found here yet: no patch

                double cx = mine.Average(m => m.X);
                double cy = mine.Average(m => m.Y);
                double spread = mine.Count == 1 ? 0.0
                    : mine.Max(m => Math.Sqrt((m.X - cx) * (m.X - cx) + (m.Y - cy) * (m.Y - cy)));

                patches.Add(new MapTerrainPatch
                {
                    RegionId = region.Id,
                    Name = region.Name,
                    Terrain = TerrainOf(region.Terrain),
                    X = cx,
                    Y = cy,
                    // A floor, so a region with one known site is still a place and not a dot.
                    Radius = Math.Max(spread, MinPatchRadius),
                    KnownSiteCount = mine.Count,
                    FlightOnly = colony.Map.SitesIn(region.Id).All(s => s.RequiresFlight)
                });
            }
            PlaceLabels(patches, markers);
            return patches;
        }

        /// <summary>
        /// Chooses where each patch name goes, and drops the ones that will not fit.
        ///
        /// Names are placed BEST-KNOWN FIRST, because the ground you have worked is the
        /// ground you most need to identify — and because it gives a stable ordering, so a
        /// name does not jump between patches as the map fills in.
        /// </summary>
        private static void PlaceLabels(List<MapTerrainPatch> patches, List<MapMarker> markers)
        {
            List<Vector> taken = new List<Vector>();

            foreach (MapTerrainPatch patch in patches
                         .OrderByDescending(p => p.KnownSiteCount)
                         .ThenBy(p => p.RegionId))
            {
                // A CHART NAMES FEWER THINGS THAN IT SHOWS. One known site is a contact, not
                // a place worth captioning, and captioning all of them produced a wall of
                // names denser than the map underneath. The name is still on the detail
                // panel when the site is tapped.
                if (patch.KnownSiteCount < 2) { patch.LabelX = null; patch.LabelY = null; continue; }

                // Under the patch by default; a name across the middle of its own ground
                // sits on top of the markers, which are what the player is reading.
                double x = patch.X;
                double y = patch.Y - patch.Radius - LabelOffset;

                bool placed = false;
                // Try below, then above, then further out — a couple of honest attempts,
                // not a solver. If none work the name is simply not drawn.
                double[] candidates = {
                    y,
                    patch.Y + patch.Radius + LabelOffset,
                    y - LabelLineHeight,
                    patch.Y + patch.Radius + LabelOffset + LabelLineHeight
                };

                // A NAME'S FOOTPRINT DEPENDS ON THE NAME. Using one fixed width for every
                // caption meant "TYRRHENA PLANITIA" was checked as though it were as narrow
                // as "HELLAS CAVI", so the long ones kept landing on markers anyway.
                double halfWidth = HalfWidthOf(patch.Name);

                foreach (double candidateY in candidates)
                {
                    if (Collides(taken, x, candidateY, halfWidth)) continue;
                    // Markers are obstacles too. A name under a contact is unreadable and it
                    // hides the thing the player is actually trying to tap.
                    if (CollidesWithMarker(markers, x, candidateY, halfWidth)) continue;
                    patch.LabelX = x;
                    patch.LabelY = candidateY;
                    taken.Add(new Vector { X = x, Y = candidateY, HalfWidth = halfWidth });
                    placed = true;
                    break;
                }

                if (!placed) { patch.LabelX = null; patch.LabelY = null; }
            }
        }

        private static bool Collides(List<Vector> taken, double x, double y, double halfWidth)
        {
            foreach (Vector t in taken)
                if (Math.Abs(t.X - x) < t.HalfWidth + halfWidth
                    && Math.Abs(t.Y - y) < LabelLineHeight)
                    return true;
            return false;
        }

        /// <summary>
        /// Roughly half a caption's width in normalised units, from its character count.
        /// An estimate on purpose: the presenter has no font metrics and should not — it
        /// only has to be generous enough that captions do not touch.
        /// </summary>
        private static double HalfWidthOf(string name)
        {
            int chars = string.IsNullOrEmpty(name) ? 6 : name.Length;
            return Math.Max(0.10, chars * LabelWidthPerCharacter * 0.5);
        }

        /// <summary>Normalised width one character of a caption occupies.</summary>
        private const double LabelWidthPerCharacter = 0.026;

        private static bool CollidesWithMarker(List<MapMarker> markers, double x, double y,
            double halfWidth)
        {
            foreach (MapMarker m in markers)
                if (Math.Abs(m.X - x) < halfWidth + MarkerHalfWidth
                    && Math.Abs(m.Y - y) < LabelLineHeight * 0.75)
                    return true;
            return false;
        }

        /// <summary>Half a marker's drawn width, normalised. Captions keep clear of it.</summary>
        private const double MarkerHalfWidth = 0.05;

        private struct Vector { public double X; public double Y; public double HalfWidth; }

        /// <summary>Gap between a patch edge and its name, normalised.</summary>
        private const double LabelOffset = 0.045;

        /// <summary>Vertical room one name needs, normalised.</summary>
        private const double LabelLineHeight = 0.11;

        /// <summary>Smallest a named stretch of ground is ever drawn, normalised.</summary>
        public const double MinPatchRadius = 0.09;

        private static MapTerrainKind TerrainOf(TerrainKind terrain)
        {
            switch (terrain)
            {
                case TerrainKind.Highland:      return MapTerrainKind.Highland;
                case TerrainKind.CraterField:   return MapTerrainKind.CraterField;
                case TerrainKind.VolcanicField: return MapTerrainKind.VolcanicField;
                case TerrainKind.Canyon:        return MapTerrainKind.Canyon;
                case TerrainKind.PolarMargin:   return MapTerrainKind.PolarMargin;
                default:                        return MapTerrainKind.Plain;
            }
        }

        /// <summary>
        /// The concentric reach rings to draw, outermost first, as normalised radii.
        ///
        /// Two separate circles and they are NOT the same number: the vehicle's own range,
        /// and the network reach that fuel depots extend it to. A player who cannot see
        /// both has no way to understand why building a depot suddenly opened up the map.
        /// </summary>
        public static MapRings Rings(MarsColony colony)
        {
            if (colony == null) throw new ArgumentNullException(nameof(colony));

            int outermost = OutermostRing(colony.Map);
            return new MapRings
            {
                VehicleRangeRadius = RadiusForRing(colony.Vehicle.MaxRange, outermost),
                NetworkReachRadius = RadiusForRing(colony.EffectiveReach, outermost),
                OutermostRing = outermost,
                RingRadii = Enumerable.Range(1, outermost)
                            .Select(r => RadiusForRing(r, outermost)).ToList()
            };
        }

        /// <summary>
        /// Highest ring the map contains. Everything is normalised against this rather than
        /// the furthest KNOWN site, so the map does not rescale as sweeps reveal things
        /// further out — a map that zooms itself while you explore makes distance
        /// impossible to learn.
        /// </summary>
        internal static int OutermostRing(ColonyMap map)
        {
            if (map.Sites.Count == 0) return 1;
            int outermost = map.Sites.Max(s => s.Ring);
            return outermost < 1 ? 1 : outermost;
        }

        private static bool Reachable(MarsColony colony, MapSite site, out string why)
        {
            if (site.RequiresFlight && !colony.Vehicle.CanFly)
            {
                why = "비행 가능한 탈것이 필요합니다";
                return false;
            }
            if (site.Ring > System.Math.Max(colony.EffectiveReach, colony.JetReach) && !colony.IsNearWonBase(site))
            {
                why = "사거리 밖 (" + site.Ring + "고리 / 최대 " + colony.EffectiveReach + ")";
                return false;
            }
            if (site.State == MapSiteState.RivalClaimed)
            {
                why = "이미 차지되었습니다";
                return false;
            }
            why = null;
            return true;
        }

        /// <summary>
        /// RINGS ARE SPACED EVENLY, and a marker's radius comes from its RING rather than
        /// its literal distance.
        ///
        /// Three problems collapse into this one decision:
        ///
        /// 1. A true-to-scale plot puts ring 1 a sixth of the way out, so the first two
        ///    rings became an untappable knot around the colony — and those are the sites
        ///    the player touches most.
        /// 2. A power-law spread fixed that end and broke the other: it compressed the
        ///    outer rings until adjacent ones sat closer together than a marker is wide, so
        ///    rings 5 and 6 started colliding instead. Measured at 0.103 apart against a
        ///    0.115 marker.
        /// 3. MapGenerator gives each site radial jitter inside its ring, which renders as
        ///    ragged banding — precision the map does not actually have.
        ///
        /// Even spacing solves all three at once: every ring gap is 1/outermost, comfortably
        /// wider than a marker, and the jitter is discarded. What is given up is literal
        /// distance — but ring NUMBER already carries it, it is what fuel cost and reach are
        /// actually computed from, and it is on the detail panel. A radar plot and a transit
        /// map both do this, for this reason.
        /// </summary>
        public static double RadiusForRing(int ring, int outermostRing)
        {
            if (ring <= 0) return 0.0;
            if (outermostRing <= 1) return 1.0;

            // Ring 1 starts at InnerRingRadius, not at 1/outermost. At 1/6 of the plot it
            // sat about forty pixels from the colony on a phone — a circumference with no
            // room on it, so ring-1 markers crowded each other and the colony mark no
            // matter how they were spaced. Pushing the first ring out and distributing the
            // rest evenly across what remains gives every ring a workable circumference.
            double span = 1.0 - InnerRingRadius;
            double r = InnerRingRadius + (ring - 1) / (double)(outermostRing - 1) * span;
            return r > 1.0 ? 1.0 : r;
        }

        /// <summary>
        /// Where ring 1 sits, as a fraction of the plot's half-width. Chosen so the ring
        /// gap that follows — <c>(1 - InnerRingRadius) / (outermost - 1)</c> — stays wider
        /// than <see cref="MinMarkerSeparation"/> for a six-ring map.
        /// </summary>
        public const double InnerRingRadius = 0.25;

        /// <summary>Bearing is taken from the world position; only the radius is replaced.</summary>
        internal static double RingX(MapSite s, int outermostRing)
        {
            return Math.Cos(Math.Atan2(s.Y, s.X)) * RadiusForRing(s.Ring, outermostRing);
        }

        internal static double RingY(MapSite s, int outermostRing)
        {
            return Math.Sin(Math.Atan2(s.Y, s.X)) * RadiusForRing(s.Ring, outermostRing);
        }

        /// <summary>
        /// A short, stable call-sign for an unidentified contact, taken from the trailing
        /// digits of the site id so it never changes as the player learns more.
        /// </summary>
        private static string Designation(string siteId)
        {
            if (string.IsNullOrEmpty(siteId)) return "??";
            string digits = new string(siteId.Where(char.IsDigit).ToArray());
            return digits.Length > 0 ? digits.PadLeft(2, '0') : siteId.ToUpperInvariant();
        }

        /// <summary>
        /// Kinds whose identity is known without visiting: Earth told you where it dropped
        /// things, and high ground is visible from the ground.
        /// </summary>
        private static bool IdentityIsObvious(MapSiteKind kind)
        {
            return kind == MapSiteKind.PreDeployedCache
                || kind == MapSiteKind.SupplyDrop
                || kind == MapSiteKind.SignalSource      // you found it by listening to it
                || kind == MapSiteKind.HighGround
                || kind == MapSiteKind.BaseSpot;
        }

        private static MapMarkerKind KindOf(MapSiteKind kind)
        {
            switch (kind)
            {
                case MapSiteKind.Box: return MapMarkerKind.Box;
                case MapSiteKind.Settlement: return MapMarkerKind.Settlement;
                case MapSiteKind.BaseSpot: return MapMarkerKind.Spot;
                case MapSiteKind.IceDeposit:       return MapMarkerKind.Ice;
                case MapSiteKind.OreDeposit:       return MapMarkerKind.Ore;
                case MapSiteKind.RareMetals:       return MapMarkerKind.RareMetals;
                case MapSiteKind.Wreck:            return MapMarkerKind.Wreck;
                case MapSiteKind.LavaTube:         return MapMarkerKind.LavaTube;
                case MapSiteKind.Anomaly:          return MapMarkerKind.Anomaly;
                case MapSiteKind.SignalSource:     return MapMarkerKind.Signal;
                case MapSiteKind.SupplyDrop:       return MapMarkerKind.SupplyDrop;
                case MapSiteKind.PreDeployedCache: return MapMarkerKind.Cache;
                case MapSiteKind.HighGround:       return MapMarkerKind.HighGround;
                default:                           return MapMarkerKind.Unknown;
            }
        }

        private static MapMarkerState StateOf(MapSiteState state)
        {
            switch (state)
            {
                case MapSiteState.Surveyed:     return MapMarkerState.Surveyed;
                case MapSiteState.Exploited:    return MapMarkerState.Exploited;
                case MapSiteState.RivalClaimed: return MapMarkerState.RivalClaimed;
                default:                        return MapMarkerState.Detected;
            }
        }

        private static string TerrainWord(TerrainKind terrain)
        {
            switch (terrain)
            {
                case TerrainKind.Plain:         return "평원";
                case TerrainKind.Highland:      return "highland";
                case TerrainKind.VolcanicField: return "화산 지대";
                case TerrainKind.Canyon:        return "협곡 바닥";
                case TerrainKind.CraterField:   return "크레이터 지대";
                case TerrainKind.PolarMargin:   return "극지 경계";
                default:                        return "미지의 지형";
            }
        }
    }

    /// <summary>The reach circles, as normalised radii matching <see cref="MapMarker"/>.</summary>
    public sealed class MapRings
    {
        /// <summary>How far the vehicle alone can go.</summary>
        public double VehicleRangeRadius { get; set; }

        /// <summary>How far the vehicle plus the depot network can go. Never smaller.</summary>
        public double NetworkReachRadius { get; set; }

        /// <summary>Highest ring the map contains.</summary>
        public int OutermostRing { get; set; }

        /// <summary>Faint guide circles, one per ring.</summary>
        public List<double> RingRadii { get; set; } = new List<double>();
    }
}
