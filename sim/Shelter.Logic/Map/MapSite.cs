using System;

namespace Shelter.Logic.Map
{
    /// <summary>One location on the map.</summary>
    public sealed class MapSite
    {
        public MapSite(string id, string name, int ring, MapSiteKind kind, double yield,
            double x = 0.0, double y = 0.0, string regionId = null,
            TerrainKind terrain = TerrainKind.Plain, bool requiresFlight = false)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Id required.", nameof(id));
            if (ring < 1) throw new ArgumentOutOfRangeException(nameof(ring), "Ring 0 is the colony itself.");

            Id = id;
            Name = name;
            Ring = ring;
            Kind = kind;
            Yield = yield;
            X = x;
            Y = y;
            RegionId = regionId;
            Terrain = terrain;
            RequiresFlight = requiresFlight;
            State = MapSiteState.Hidden;
        }

        /// <summary>Position relative to the colony at the origin. Drives the map view.</summary>
        public double X { get; }
        public double Y { get; }

        /// <summary>The region this sits in — the map has PLACES, not just coordinates.</summary>
        public string RegionId { get; }

        /// <summary>
        /// Landform. Not decoration: terrain is WHY this site holds what it holds,
        /// and learning "the canyons have the rare metals" is knowledge the player
        /// accumulates. See <see cref="TerrainKind"/>.
        /// </summary>
        public TerrainKind Terrain { get; }

        /// <summary>Straight-line distance from the colony.</summary>
        public double DistanceFromColony
        {
            get { return System.Math.Sqrt(X * X + Y * Y); }
        }

        public string Id { get; }
        public string Name { get; }

        /// <summary>
        /// Distance band. Gates which vehicle can reach it, which makes vehicle tier
        /// the pacing spine — every upgrade visibly enlarges the world.
        /// </summary>
        public int Ring { get; }

        public MapSiteKind Kind { get; }

        /// <summary>
        /// Scale of the prize. HIDDEN until surveyed: remote sensing tells you a thing
        /// is there, not whether it is worth the trip. That uncertainty is the whole
        /// point of committing a crewed mission.
        /// </summary>
        public double Yield { get; }

        public MapSiteState State { get; private set; }

        /// <summary>A drone has looked: the player knows what it is, though nobody has been.</summary>
        public bool Charted { get; internal set; }

        /// <summary>True when the player knows this exists at all.</summary>
        public bool IsKnown { get { return State != MapSiteState.Hidden; } }

        /// <summary>True when a crewed mission could still claim value here.</summary>
        public bool IsAvailable
        {
            get { return State == MapSiteState.Detected || State == MapSiteState.Surveyed; }
        }

        /// <summary>
        /// True when no ground vehicle can get here, whatever the distance.
        ///
        /// YOU CANNOT DRIVE DOWN A CANYON WALL. A chasm floor, a steep-walled crater
        /// interior, a mesa top — these need a suborbital hopper even if they are
        /// close enough to see. That makes flight valuable EARLY and visibly: a rich
        /// site sits 30 km away and simply cannot be reached until you can fly.
        ///
        /// Range gates how FAR you go; this gates WHERE.
        /// </summary>
        public bool RequiresFlight { get; }

        /// <summary>True for an Earth pod waiting to be collected.</summary>
        public bool IsSupplyDrop { get { return Kind == MapSiteKind.SupplyDrop; } }

        /// <summary>Deposits support an outpost; finds are one-off salvage.</summary>
        public bool IsDeposit
        {
            get
            {
                return Kind == MapSiteKind.IceDeposit
                    || Kind == MapSiteKind.OreDeposit
                    || Kind == MapSiteKind.RareMetals;
            }
        }

        /// <summary>Remote sensing puts it on the map. No effect if already known.</summary>
        public bool Detect()
        {
            if (State != MapSiteState.Hidden) return false;
            State = MapSiteState.Detected;
            return true;
        }

        /// <summary>Crew have visited. Only a detected site can be surveyed.</summary>
        public bool Survey()
        {
            if (State != MapSiteState.Detected) return false;
            State = MapSiteState.Surveyed;
            return true;
        }

        /// <summary>Outpost built or salvage taken. Only a surveyed site can be exploited.</summary>
        public bool Exploit()
        {
            if (State != MapSiteState.Surveyed) return false;
            State = MapSiteState.Exploited;
            return true;
        }

        /// <summary>
        /// The rival takes it. Permanent, and it can happen at ANY state short of
        /// already-exploited — including a site you had surveyed and were saving for
        /// later. Hesitation has to cost something.
        /// </summary>
        public bool RivalClaim()
        {
            if (State == MapSiteState.Exploited || State == MapSiteState.RivalClaimed) return false;
            State = MapSiteState.RivalClaimed;
            return true;
        }

        public override string ToString()
        {
            return Name + " (" + Kind + ", ring " + Ring + (RequiresFlight ? ", 비행 전용" : "") +
                   ", " + State + ")";
        }
    }
}
