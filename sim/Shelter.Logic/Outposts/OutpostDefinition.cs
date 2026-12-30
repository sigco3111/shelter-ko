using System;
using System.Collections.Generic;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Outposts
{
    /// <summary>
    /// A remote harvest site built on a deposit found by exploring.
    ///
    /// Outposts are how the colony stops depending on hauled resupply — but they
    /// are NOT in-base manufacturing. The material still comes from outside; you
    /// have simply industrialised the trip. See GAME-PLAN.md §3.
    ///
    /// The cost is permanent: an outpost needs crew stationed on the surface,
    /// accruing outpost-rate dose every sol. Material independence is paid for in
    /// people's careers.
    /// </summary>
    public sealed class OutpostDefinition
    {
        public OutpostDefinition(
            string displayName,
            IDictionary<ResourceKind, double> productionPerSol,
            int crewSlots,
            int range,
            double buildCostMaterials,
            IDictionary<ResourceKind, double> capacityAdded = null,
            OutpostRole role = OutpostRole.Extraction,
            int reachExtension = 0,
            bool requiresLink = false,
            int bunks = 0)
        {
            // Zero is legal now: relays and waystations are UNMANNED by design. A mine
            // needs people; a mast does not. The original guard predated installations
            // that are infrastructure rather than workplaces.
            if (crewSlots < 0) throw new ArgumentOutOfRangeException(nameof(crewSlots));
            if (range < 0) throw new ArgumentOutOfRangeException(nameof(range));

            DisplayName = displayName;
            ProductionPerSol = new Dictionary<ResourceKind, double>(productionPerSol);
            CapacityAdded = new Dictionary<ResourceKind, double>(
                capacityAdded ?? new Dictionary<ResourceKind, double>());
            CrewSlots = crewSlots;
            Range = range;
            BuildCostMaterials = buildCostMaterials;
            Role = role;
            ReachExtension = reachExtension;
            RequiresLink = requiresLink;
            Bunks = bunks;
        }

        public string DisplayName { get; }
        public Dictionary<ResourceKind, double> ProductionPerSol { get; }

        /// <summary>Storage this site adds — usually a cap raise, the primary progression beat.</summary>
        public Dictionary<ResourceKind, double> CapacityAdded { get; }

        /// <summary>Beds. People who live here count towards how many the colony can hold.</summary>
        public int Bunks { get; }

        public int CrewSlots { get; }

        /// <summary>Map ring. Determines the vehicle tier needed to reach and supply it.</summary>
        public int Range { get; }

        public double BuildCostMaterials { get; }

        /// <summary>What this installation is FOR.</summary>
        public OutpostRole Role { get; }

        /// <summary>
        /// True when a team can sit out the night here.
        ///
        /// ANYWHERE WITH PEOPLE IN IT IS SOMEWHERE TO SLEEP — a mine has crew
        /// quarters, so of course a passing team can use them. A relay mast is an
        /// antenna on a hill and shelters nobody.
        ///
        /// This is what stops the far map being a series of round trips back to base.
        /// A network of manned installations means a team can work outward for sols,
        /// stopping where there is warmth, instead of driving home every night.
        /// </summary>
        public bool ProvidesShelter
        {
            get { return CrewSlots > 0 || Role == OutpostRole.Waystation; }
        }

        /// <summary>
        /// Rings of extra reach this installation grants, from its own position.
        ///
        /// THIS IS HOW YOU COLONISE. A fuel depot at ring 3 means a rover no longer
        /// has to carry a round trip's worth of methane — it tops up out there. Your
        /// range stops being a property of the vehicle and becomes a property of the
        /// NETWORK you have built.
        /// </summary>
        public int ReachExtension { get; }

        /// <summary>
        /// True when this only works if it can be supplied from the colony — directly
        /// or through another linked installation.
        ///
        /// SOME THINGS CHAIN AND SOME DO NOT. A mine is self-contained: it digs, crew
        /// live there, a rover collects. A depot or a relay is part of a NETWORK, and
        /// a link in a chain is worthless if the chain is broken — which makes WHERE
        /// you place it a real decision rather than a formality.
        /// </summary>
        public bool RequiresLink { get; }
    }

    /// <summary>What a remote installation does.</summary>
    public enum OutpostRole
    {
        /// <summary>Digs something up. Self-contained.</summary>
        Extraction = 0,

        /// <summary>Stores and dispenses fuel, extending vehicle reach. Must be linked.</summary>
        FuelDepot = 1,

        /// <summary>Relays comms, extending detection range. Must be linked.</summary>
        Relay = 2,

        /// <summary>Shelter for crew caught out during a solar event. Self-contained.</summary>
        Waystation = 3
    }

    /// <summary>Outpost content. Data, not code — same rule as ModuleCatalog.</summary>
    public static class OutpostCatalog
    {
        /// <summary>Iron oxide is abundant — it is why the planet is red — and smeltable.</summary>
        public static readonly OutpostDefinition OreMine = new OutpostDefinition(
            "광석 광산",
            new Dictionary<ResourceKind, double> { { ResourceKind.Materials, 12 } },
            crewSlots: 2, range: 2, buildCostMaterials: 70,
            capacityAdded: new Dictionary<ResourceKind, double> { { ResourceKind.Materials, 80 } });

        /// <summary>Subsurface ice: confirmed by MARSIS/SHARAD radar and Phoenix.</summary>
        public static readonly OutpostDefinition IceMine = new OutpostDefinition(
            "얼음 광산",
            new Dictionary<ResourceKind, double> { { ResourceKind.LifeSupport, 12 } },
            crewSlots: 2, range: 2, buildCostMaterials: 60,
            capacityAdded: new Dictionary<ResourceKind, double> { { ResourceKind.LifeSupport, 120 } });

        /// <summary>
        /// Fuel cached out on the map. THE COLONISATION MECHANIC: a rover that can
        /// refuel at ring 3 no longer has to carry a round trip, so your reach becomes
        /// a property of the network rather than of the vehicle.
        /// </summary>
        public static readonly OutpostDefinition FuelDepot = new OutpostDefinition(
            "연료 보급소",
            new Dictionary<ResourceKind, double>(),
            crewSlots: 1, range: 3, buildCostMaterials: 75,
            capacityAdded: new Dictionary<ResourceKind, double> { { ResourceKind.Fuel, 120 } },
            role: OutpostRole.FuelDepot, reachExtension: 2, requiresLink: true);

        /// <summary>A mast on high ground. Extends how far a sweep can see.</summary>
        public static readonly OutpostDefinition RelayStation = new OutpostDefinition(
            "중계 기지",
            new Dictionary<ResourceKind, double>(),
            crewSlots: 0, range: 3, buildCostMaterials: 45,
            capacityAdded: new Dictionary<ResourceKind, double>(),
            role: OutpostRole.Relay, reachExtension: 2, requiresLink: true);

        /// <summary>
        /// A pressurised hut and a buried tank. Somewhere to run to when the flare
        /// alert comes in — which is the difference between a heavy dose and a story.
        /// Self-contained: it does not need supplying to be worth something.
        /// </summary>
        public static readonly OutpostDefinition Waystation = new OutpostDefinition(
            "휴게소",
            new Dictionary<ResourceKind, double>(),
            crewSlots: 0, range: 4, buildCostMaterials: 50,
            capacityAdded: new Dictionary<ResourceKind, double> { { ResourceKind.LifeSupport, 40 } },
            role: OutpostRole.Waystation, reachExtension: 0, requiresLink: false);

        /// <summary>
        /// A town inside a lava tube. The lava drained out billions of years ago and left a tunnel
        /// with metres of rock overhead: no flares, no raiders at the door, steady warmth. The rock
        /// is basalt, and basalt melts into fibre for suits and slabs for walls.
        /// </summary>
        public static readonly OutpostDefinition CaveColony = new OutpostDefinition(
            "동굴 콜로니", new Dictionary<ResourceKind, double> { { ResourceKind.Materials, 3.0 } },
            crewSlots: 1, range: 2, buildCostMaterials: 85,
            capacityAdded: new Dictionary<ResourceKind, double> { { ResourceKind.Materials, 100 }, { ResourceKind.Food, 60 } },
            bunks: 6);

        /// <summary>A second home on ground the player picked out from the air.</summary>
        public static readonly OutpostDefinition SecondColony = new OutpostDefinition(
            "제2 콜로니",
            new Dictionary<ResourceKind, double> { { ResourceKind.Food, 4.0 }, { ResourceKind.LifeSupport, 3.0 } },
            crewSlots: 1, range: 2, buildCostMaterials: 95,
            capacityAdded: new Dictionary<ResourceKind, double> { { ResourceKind.Food, 100 }, { ResourceKind.LifeSupport, 100 } },
            reachExtension: 1, bunks: 6);

        /// <summary>
        /// A colony that is part of yours now, whether it was beaten or agreed to join. What it makes comes from its
        /// buildings, one worker in each. See RivalBase.Works.
        /// </summary>
        public static readonly OutpostDefinition CapturedBase = new OutpostDefinition(
            "점령한 기지", new Dictionary<ResourceKind, double> { { ResourceKind.Food, 6.0 }, { ResourceKind.Fuel, 4.0 }, { ResourceKind.Materials, 6.0 } },
            crewSlots: 4, range: 4, buildCostMaterials: 1,
            capacityAdded: new Dictionary<ResourceKind, double> { { ResourceKind.Materials, 100 }, { ResourceKind.Fuel, 60 } },
            bunks: 6);

        public static IReadOnlyList<OutpostDefinition> All
        {
            get
            {
                return new[]
                {
                    OreMine, IceMine, SecondColony, CaveColony, FuelDepot, RelayStation, Waystation, CapturedBase
                };
            }
        }

        /// <summary>Finds a definition by display name. Used to rehydrate saves.</summary>
        public static OutpostDefinition Find(string displayName)
        {
            foreach (OutpostDefinition def in All)
                if (def.DisplayName == displayName) return def;
            return null;
        }
    }
}
