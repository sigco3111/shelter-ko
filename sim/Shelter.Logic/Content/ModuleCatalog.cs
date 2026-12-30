using System.Collections.Generic;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Content
{
    /// <summary>
    /// Every module definition. THIS FILE IS CONTENT, NOT CODE.
    ///
    /// Adding a module or a tier means adding an entry here — no new class, no new
    /// switch. See GAME-PLAN.md §5.
    ///
    /// Tiers follow the rule in §3: higher tiers produce MORE and fail LESS.
    /// Reliability is not a bonus, it is the mechanism that buys back your crew's
    /// attention — a tier-3 generator means fewer technicians on standby.
    /// </summary>
    public static class ModuleCatalog
    {
        // WHICH MODULES NEED A HUMAN STANDING IN THEM
        //
        // Chemical and physical processes run themselves: a Sabatier reactor, a
        // water reclaimer and a solar array are automated plant, not workshops with
        // someone turning a crank. Biological and craft work needs hands — planting,
        // harvesting, fabricating, researching.
        //
        // This is accuracy, and it is also better play. An earlier build required a
        // crew member in all seven starting modules — nine slots against eight
        // people — so the fuel plant was permanently last in line and never ran. The
        // colony would strand itself around sol 120 and die of a fuel shortage that
        // was really a STAFFING shortage. Automating the plant that should be
        // automated fixed the economy and sharpened the choices that remain.

        private static Dictionary<ResourceKind, double> Res(
            ResourceKind a = ResourceKind.Power, double av = 0,
            ResourceKind b = ResourceKind.Power, double bv = 0)
        {
            Dictionary<ResourceKind, double> d = new Dictionary<ResourceKind, double>();
            if (av > 0) d[a] = av;
            if (bv > 0) d[b] = d.ContainsKey(b) ? d[b] + bv : bv;
            return d;
        }

        // --- Power ------------------------------------------------------------
        // Solar. Output is vulnerable to dust storms; that is the point.
        public static readonly ModuleDefinition GeneratorT1 = new ModuleDefinition(
            ModuleType.Generator, 1, "태양광 패널",
            productionPerSol: Res(ResourceKind.Power, 22),
            upkeepPerSol: Res(),
            crewSlots: 0, meanSolsBetweenFailures: 45,
            buildCostMaterials: 30, repairCostMaterials: 8,
            capacityAdded: Res(ResourceKind.Power, 60));

        public static readonly ModuleDefinition GeneratorT2 = new ModuleDefinition(
            ModuleType.Generator, 2, "태양광 패널 II",
            productionPerSol: Res(ResourceKind.Power, 38),
            upkeepPerSol: Res(),
            crewSlots: 0, meanSolsBetweenFailures: 90,
            buildCostMaterials: 70, repairCostMaterials: 16,
            capacityAdded: Res(ResourceKind.Power, 110));

        // --- Life support -----------------------------------------------------
        // LIFE SUPPORT RECYCLES WATER — IT DOES NOT CREATE IT.
        // You cannot manufacture water on Mars. These modules raise the closed-loop
        // RECOVERY RATE (see WaterRecovery) and add storage; they produce nothing.
        // New water enters the colony only from ice. That makes the early game a slow
        // countdown with a discoverable solution, which is the tension the whole
        // exploration loop hangs on.
        public static readonly ModuleDefinition LifeSupportT1 = new ModuleDefinition(
            ModuleType.LifeSupport, 1, "물 재순환기",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 7),
            crewSlots: 0, meanSolsBetweenFailures: 55,
            buildCostMaterials: 35, repairCostMaterials: 10,
            capacityAdded: Res(ResourceKind.LifeSupport, 120),
            waterFootprint: 6);

        public static readonly ModuleDefinition LifeSupportT2 = new ModuleDefinition(
            ModuleType.LifeSupport, 2, "물 재순환기 II",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 10),
            crewSlots: 0, meanSolsBetweenFailures: 120,
            buildCostMaterials: 80, repairCostMaterials: 18,
            capacityAdded: Res(ResourceKind.LifeSupport, 220),
            waterFootprint: 9);

        // --- Food -------------------------------------------------------------
        // Plants consume CO2 and emit O2, so a greenhouse is ALSO life support.
        // That link is what earns agriculture its slot as a system (GAME-PLAN.md §3).
        // WATER IS THE GATE ON AGRICULTURE. A greenhouse draws life support (water)
        // as well as power, so every new bay competes with the crew's own supply
        // until an ice mine comes online. That is what makes finding ice
        // transformative rather than incremental — see GAME-PLAN.md §3, the ice chain.
        //
        // It gives some life support back: plants consume CO2 and emit O2, so a
        // greenhouse is partly self-funding. Net water draw is still positive.
        public static readonly ModuleDefinition GreenhouseT1 = new ModuleDefinition(
            ModuleType.Greenhouse, 1, "수경 재배 온실",
            productionPerSol: Res(ResourceKind.Food, 7, ResourceKind.LifeSupport, 2.7),
            upkeepPerSol: Res(ResourceKind.Power, 9),
            crewSlots: 2, meanSolsBetweenFailures: 70,
            buildCostMaterials: 40, repairCostMaterials: 9,
            capacityAdded: Res(ResourceKind.Food, 50),
            waterFootprint: 16);

        // Tier 2 adds fibre crops — cotton and flax — for textiles, filter media and
        // bio-composites. A REAL but DELIBERATELY SMALL materials trickle: enough to
        // reward the investment, never enough to make exploration optional.
        // Costs considerably more water, so it is gated behind securing an ice supply.
        public static readonly ModuleDefinition GreenhouseT2 = new ModuleDefinition(
            ModuleType.Greenhouse, 2, "농업 돔",
            productionPerSol: Res(ResourceKind.Food, 14, ResourceKind.LifeSupport, 5.4),
            upkeepPerSol: Res(ResourceKind.Power, 14),
            crewSlots: 3, meanSolsBetweenFailures: 130,
            buildCostMaterials: 95, repairCostMaterials: 20,
            capacityAdded: Res(ResourceKind.Food, 110),
            waterFootprint: 34);

        // --- Habitat ----------------------------------------------------------

        /// <summary>
        /// WHAT YOU LAND WITH. Canvas over a frame, pressurised, and thin enough that
        /// the radiation comes straight through — real mission plans and The Martian's
        /// Hab both start here because you cannot land a building.
        ///
        /// It houses fewer people, tears more often, and shields almost nothing. It is
        /// shelter, not a home, and the first thing worth replacing.
        /// </summary>
        public static readonly ModuleDefinition HabitatInflatable = new ModuleDefinition(
            ModuleType.Habitat, 1, "팽창식 주거구",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 2),
            crewSlots: 0, meanSolsBetweenFailures: 90,
            buildCostMaterials: 20, repairCostMaterials: 6,
            capacityAdded: Res(ResourceKind.LifeSupport, 25, ResourceKind.Food, 15),
            waterFootprint: 0, crewCapacity: 4);

        /// <summary>Rigid, regolith-shielded, and permanent. What you build once you can.</summary>
        public static readonly ModuleDefinition HabitatT1 = new ModuleDefinition(
            ModuleType.Habitat, 2, "주거 링",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 3),
            crewSlots: 0, meanSolsBetweenFailures: 260,
            buildCostMaterials: 45, repairCostMaterials: 12,
            capacityAdded: Res(ResourceKind.LifeSupport, 40, ResourceKind.Food, 25),
            waterFootprint: 0, crewCapacity: 6);   // employs nobody, houses six

        // --- Fuel -------------------------------------------------------------
        // Sabatier: CO2 (free, 95% of the atmosphere) + H2 (from electrolysed ice)
        // -> CH4. The link between the ice chain and vehicle range.
        public static readonly ModuleDefinition FuelPlantT1 = new ModuleDefinition(
            ModuleType.FuelPlant, 1, "사바티에 반응로",
            productionPerSol: Res(ResourceKind.Fuel, 5),
            upkeepPerSol: Res(ResourceKind.Power, 12),
            crewSlots: 0, meanSolsBetweenFailures: 60,
            buildCostMaterials: 55, repairCostMaterials: 14,
            capacityAdded: Res(ResourceKind.Fuel, 80),
            waterFootprint: 12);   // electrolysis needs water for the H2 half of Sabatier

        // --- Support ----------------------------------------------------------
        public static readonly ModuleDefinition WorkshopT1 = new ModuleDefinition(
            ModuleType.Workshop, 1, "작업장",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 4),
            crewSlots: 2, meanSolsBetweenFailures: 200,
            buildCostMaterials: 35, repairCostMaterials: 8,
            capacityAdded: Res(ResourceKind.Materials, 180),
            waterFootprint: 0, crewCapacity: 0,
            // THE BUILD ENGINE. Autonomous rigs and a regolith sinterer, supervised by
            // two technicians. Without a workshop the colony can repair but not GROW.
            fabricationOutput: 9.0);                  // was 6: a cave colony took 70 sols (played, 2026-12-23)

        public static readonly ModuleDefinition LaboratoryT1 = new ModuleDefinition(
            ModuleType.Laboratory, 1, "연구소",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 6),
            crewSlots: 2, meanSolsBetweenFailures: 150,
            buildCostMaterials: 40, repairCostMaterials: 15,
            capacityAdded: Res());

        // --- Reach and survivability ------------------------------------------
        // A colony is not just production. These are the modules that let it push
        // outward and absorb a bad sol.

        /// <summary>Sets how far a sweep can see. Without it you are exploring blind.</summary>
        public static readonly ModuleDefinition CommsArrayT1 = new ModuleDefinition(
            ModuleType.CommsArray, 1, "통신 안테나",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 5),
            crewSlots: 1, meanSolsBetweenFailures: 140,
            buildCostMaterials: 40, repairCostMaterials: 10,
            capacityAdded: Res(), waterFootprint: 0, crewCapacity: 0);

        public static readonly ModuleDefinition CommsArrayT2 = new ModuleDefinition(
            ModuleType.CommsArray, 2, "심우주 안테나",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 9),
            crewSlots: 1, meanSolsBetweenFailures: 260,
            buildCostMaterials: 95, repairCostMaterials: 20,
            capacityAdded: Res(), waterFootprint: 0, crewCapacity: 0);

        /// <summary>Halves recovery time and makes a medical emergency survivable.</summary>
        public static readonly ModuleDefinition InfirmaryT1 = new ModuleDefinition(
            ModuleType.Infirmary, 1, "의무실",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 6),
            crewSlots: 1, meanSolsBetweenFailures: 220,
            buildCostMaterials: 50, repairCostMaterials: 12,
            capacityAdded: Res(), waterFootprint: 4, crewCapacity: 0);

        /// <summary>
        /// Buried quarters, or a habitat sited inside a lava tube. Cuts the dose crew
        /// take while inside — which buys back CAREERS, the scarcest thing on Mars.
        /// </summary>
        public static readonly ModuleDefinition RadiationShelterT1 = new ModuleDefinition(
            ModuleType.RadiationShelter, 1, "차폐 거주구",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 4),
            crewSlots: 0, meanSolsBetweenFailures: 400,
            buildCostStone: 25, buildCostMaterials: 65, repairCostMaterials: 14,
            capacityAdded: Res(), waterFootprint: 0, crewCapacity: 4);

        /// <summary>Unglamorous, and the thing that stops a good haul being thrown away.</summary>
        public static readonly ModuleDefinition StorageDepotT1 = new ModuleDefinition(
            ModuleType.StorageDepot, 1, "저장고",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 1),
            crewSlots: 0, meanSolsBetweenFailures: 500,
            buildCostMaterials: 30, repairCostMaterials: 6,
            capacityAdded: Res(ResourceKind.Materials, 200, ResourceKind.Food, 80),
            waterFootprint: 0, crewCapacity: 0);

        /// <summary>
        /// A pressurised garage. Required to ASSEMBLE anything above the rover you landed
        /// with — you cannot build a suborbital hopper in the open. Not required to drive
        /// the rover itself, which came down the descent stage ramp.
        /// </summary>
        public static readonly ModuleDefinition VehicleBayT1 = new ModuleDefinition(
            ModuleType.VehicleBay, 1, "차량고",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 5),
            crewSlots: 1, meanSolsBetweenFailures: 180,
            buildCostMaterials: 55, repairCostMaterials: 13,
            capacityAdded: Res(ResourceKind.Fuel, 60), waterFootprint: 0, crewCapacity: 0);

        // --- Permanent buildings ----------------------------------------------
        // What the colony becomes. The inflatables and crates it landed with give way to sintered
        // stone, glass and steel, so growth can be seen and not only read (asked for, 2026-12-22).
        public static readonly ModuleDefinition HabitatT3 = new ModuleDefinition(
            ModuleType.Habitat, 3, "공동주택", Res(), Res(ResourceKind.Power, 5),
            crewSlots: 0, meanSolsBetweenFailures: 420, buildCostStone: 50, buildCostMaterials: 110, repairCostMaterials: 18,
            capacityAdded: Res(ResourceKind.LifeSupport, 80, ResourceKind.Food, 60),
            waterFootprint: 0, crewCapacity: 12, fabricationOutput: 0);

        public static readonly ModuleDefinition GreenhouseT3 = new ModuleDefinition(
            ModuleType.Greenhouse, 3, "바이오스피어",
            Res(ResourceKind.Food, 24, ResourceKind.LifeSupport, 9), Res(ResourceKind.Power, 20),
            crewSlots: 3, meanSolsBetweenFailures: 220, buildCostMaterials: 190, repairCostMaterials: 28,
            capacityAdded: Res(ResourceKind.Food, 200), waterFootprint: 50, crewCapacity: 4, fabricationOutput: 0);

        public static readonly ModuleDefinition WorkshopT2 = new ModuleDefinition(
            ModuleType.Workshop, 2, "공장", Res(ResourceKind.Materials, 1), Res(ResourceKind.Power, 8),
            crewSlots: 2, meanSolsBetweenFailures: 320, buildCostMaterials: 85, repairCostMaterials: 14,
            capacityAdded: Res(ResourceKind.Materials, 320), waterFootprint: 0, crewCapacity: 0, fabricationOutput: 16);

        public static readonly ModuleDefinition LaboratoryT2 = new ModuleDefinition(
            ModuleType.Laboratory, 2, "연구원", Res(), Res(ResourceKind.Power, 9),
            crewSlots: 2, meanSolsBetweenFailures: 260, buildCostMaterials: 110, repairCostMaterials: 20,
            capacityAdded: Res(), waterFootprint: 0, crewCapacity: 0, fabricationOutput: 0);

        public static readonly ModuleDefinition FuelPlantT2 = new ModuleDefinition(
            ModuleType.FuelPlant, 2, "연료 정제소", Res(ResourceKind.Fuel, 10), Res(ResourceKind.Power, 19),
            crewSlots: 0, meanSolsBetweenFailures: 130, buildCostMaterials: 115, repairCostMaterials: 20,
            capacityAdded: Res(ResourceKind.Fuel, 180), waterFootprint: 18, crewCapacity: 0, fabricationOutput: 0);

        public static readonly ModuleDefinition InfirmaryT2 = new ModuleDefinition(
            ModuleType.Infirmary, 2, "병원", Res(), Res(ResourceKind.Power, 9),
            crewSlots: 1, meanSolsBetweenFailures: 360, buildCostMaterials: 100, repairCostMaterials: 18,
            capacityAdded: Res(), waterFootprint: 6, crewCapacity: 0, fabricationOutput: 0);

        public static readonly ModuleDefinition RadiationShelterT2 = new ModuleDefinition(
            ModuleType.RadiationShelter, 2, "심층 벙커", Res(), Res(ResourceKind.Power, 6),
            crewSlots: 0, meanSolsBetweenFailures: 600, buildCostStone: 60, buildCostMaterials: 125, repairCostMaterials: 20,
            capacityAdded: Res(), waterFootprint: 0, crewCapacity: 8, fabricationOutput: 0);

        public static readonly ModuleDefinition StorageDepotT2 = new ModuleDefinition(
            ModuleType.StorageDepot, 2, "창고", Res(), Res(ResourceKind.Power, 2),
            crewSlots: 0, meanSolsBetweenFailures: 700, buildCostMaterials: 70, repairCostMaterials: 10,
            capacityAdded: Res(ResourceKind.Materials, 480, ResourceKind.Food, 200),
            waterFootprint: 0, crewCapacity: 0, fabricationOutput: 0);

        public static readonly ModuleDefinition StorageDepotT3 = new ModuleDefinition(
            ModuleType.StorageDepot, 3, "대형 창고", Res(), Res(ResourceKind.Power, 3),
            crewSlots: 0, meanSolsBetweenFailures: 900, buildCostMaterials: 160, repairCostMaterials: 14,
            capacityAdded: Res(ResourceKind.Materials, 1000, ResourceKind.Food, 450),
            waterFootprint: 0, crewCapacity: 0, fabricationOutput: 0);

        public static readonly ModuleDefinition VehicleBayT2 = new ModuleDefinition(
            ModuleType.VehicleBay, 2, "격납고", Res(), Res(ResourceKind.Power, 8),
            crewSlots: 1, meanSolsBetweenFailures: 300, buildCostMaterials: 110, repairCostMaterials: 18,
            capacityAdded: Res(ResourceKind.Fuel, 140), waterFootprint: 0, crewCapacity: 0, fabricationOutput: 0);

        public static readonly ModuleDefinition BarracksT2 = new ModuleDefinition(
            ModuleType.Barracks, 2, "주둔지", Res(), Res(ResourceKind.Power, 5),
            crewSlots: 0, meanSolsBetweenFailures: 400, buildCostMaterials: 110, repairCostMaterials: 16,
            capacityAdded: Res(), waterFootprint: 0, crewCapacity: 0, fabricationOutput: 0);

        public static readonly ModuleDefinition BarricadeT2 = new ModuleDefinition(
            ModuleType.Barricade, 2, "강화 성벽", Res(), Res(),
            crewSlots: 0, meanSolsBetweenFailures: 8000, buildCostMaterials: 34, repairCostMaterials: 6,
            capacityAdded: Res(), waterFootprint: 0, crewCapacity: 0, fabricationOutput: 0);

        public static readonly ModuleDefinition WatchtowerT2 = new ModuleDefinition(
            ModuleType.Watchtower, 2, "레이더", Res(), Res(ResourceKind.Power, 4),
            crewSlots: 0, meanSolsBetweenFailures: 800, buildCostStone: 30, buildCostMaterials: 80, repairCostMaterials: 12,
            capacityAdded: Res(), waterFootprint: 0, crewCapacity: 0, fabricationOutput: 0);

        public static readonly ModuleDefinition DronePadT2 = new ModuleDefinition(
            ModuleType.DronePad, 2, "드론 격납고", Res(), Res(ResourceKind.Power, 6),
            crewSlots: 0, meanSolsBetweenFailures: 300, buildCostMaterials: 90, repairCostMaterials: 14,
            capacityAdded: Res(), waterFootprint: 0, crewCapacity: 0, fabricationOutput: 0);

        public static readonly ModuleDefinition TurretT1 = new ModuleDefinition(
            ModuleType.Turret, 1, "감시 포탑",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 2),
            crewSlots: 0, meanSolsBetweenFailures: 260,
            buildCostStone: 10, buildCostMaterials: 40, repairCostMaterials: 8,
            capacityAdded: Res());

        /// <summary>Bolted down hard: recoil does not shrink with the gravity.</summary>
        public static readonly ModuleDefinition TurretT2 = new ModuleDefinition(
            ModuleType.Turret, 2, "50mm 기관포",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 3),
            crewSlots: 0, meanSolsBetweenFailures: 260,
            buildCostStone: 30, buildCostMaterials: 95, repairCostMaterials: 12,
            capacityAdded: Res());

        public static readonly ModuleDefinition BarracksT1 = new ModuleDefinition(
            ModuleType.Barracks, 1, "병영",
            productionPerSol: Res(),
            upkeepPerSol: Res(ResourceKind.Power, 3),
            crewSlots: 0, meanSolsBetweenFailures: 260,
            buildCostMaterials: 50, repairCostMaterials: 10,
            capacityAdded: Res());

        /// <summary>Something to stand behind. People near it are hit far less often.</summary>
        public static readonly ModuleDefinition BarricadeT1 = new ModuleDefinition(
            ModuleType.Barricade, 1, "돌벽",
            productionPerSol: Res(), upkeepPerSol: Res(),
            crewSlots: 0, meanSolsBetweenFailures: 5000,
            buildCostMaterials: 12, repairCostMaterials: 3,
            capacityAdded: Res());

        /// <summary>
        /// Cameras and lidar on a mast. Nobody sits in it: it sees raiders days out and guides every gun inside its circle.
        /// </summary>
        public static readonly ModuleDefinition WatchtowerT1 = new ModuleDefinition(
            ModuleType.Watchtower, 1, "센서 기둥",
            productionPerSol: Res(), upkeepPerSol: Res(ResourceKind.Power, 1),
            crewSlots: 0, meanSolsBetweenFailures: 500,
            buildCostStone: 10, buildCostMaterials: 30, repairCostMaterials: 6,
            capacityAdded: Res());

        /// <summary>One drone. Looks at places nobody has been, and at rivals, without risking anyone.</summary>
        public static readonly ModuleDefinition DronePadT1 = new ModuleDefinition(
            ModuleType.DronePad, 1, "드론 패드",
            productionPerSol: Res(), upkeepPerSol: Res(ResourceKind.Power, 1),
            crewSlots: 0, meanSolsBetweenFailures: 260,
            buildCostMaterials: 35, repairCostMaterials: 8,
            capacityAdded: Res());

        /// <summary>
        /// Passages cut under the base. Two metres of regolith stops a flare, holds the heat and
        /// keeps pipes and people out of the line of fire: the serious proposal for living there.
        /// </summary>
        public static readonly ModuleDefinition TunnelsT1 = new ModuleDefinition(
            ModuleType.Tunnels, 1, "터널",
            productionPerSol: Res(), upkeepPerSol: Res(ResourceKind.Power, 2),
            crewSlots: 0, meanSolsBetweenFailures: 900,
            buildCostMaterials: 80, repairCostMaterials: 10,
            capacityAdded: Res());

        /// <summary>Rooms off the passages. People start to live down there.</summary>
        public static readonly ModuleDefinition TunnelsT2 = new ModuleDefinition(
            ModuleType.Tunnels, 2, "지하 도시",
            productionPerSol: Res(), upkeepPerSol: Res(ResourceKind.Power, 5),
            crewSlots: 0, meanSolsBetweenFailures: 1400,
            buildCostMaterials: 170, repairCostMaterials: 14,
            capacityAdded: Res(ResourceKind.Food, 60, ResourceKind.LifeSupport, 60), waterFootprint: 0, crewCapacity: 8);

        /// <summary>A saw, a crane and a hole in the ground: stone for walls, and iron and basalt for everything else.
        /// Mars rock is full of both, and living off finds alone does not last (played, 2026-12-22).</summary>
        public static readonly ModuleDefinition QuarryT1 = new ModuleDefinition(
            ModuleType.Quarry, 1, "채석장", Res(ResourceKind.Stone, 5, ResourceKind.Materials, 5), Res(ResourceKind.Power, 4),
            crewSlots: 0, meanSolsBetweenFailures: 260, buildCostMaterials: 45, repairCostMaterials: 8,
            capacityAdded: Res(ResourceKind.Stone, 200));

        /// <summary>A crusher and a furnace too: more of the rock becomes materials.</summary>
        public static readonly ModuleDefinition QuarryT2 = new ModuleDefinition(
            ModuleType.Quarry, 2, "석재 공장",
            Res(ResourceKind.Stone, 10, ResourceKind.Materials, 9), Res(ResourceKind.Power, 9),
            crewSlots: 0, meanSolsBetweenFailures: 300, buildCostMaterials: 110, repairCostMaterials: 14,
            capacityAdded: Res(ResourceKind.Stone, 500));

        /// <summary>
        /// All the way round. A rover goes through a fence, which is why there is no fence; it does
        /// not go through a metre of fused stone, so raiders have to stop and cut their way in.
        /// </summary>
        public static readonly ModuleDefinition WallT1 = new ModuleDefinition(
            ModuleType.Wall, 1, "돌벽", Res(), Res(),
            crewSlots: 0, meanSolsBetweenFailures: 9000, buildCostMaterials: 20, repairCostMaterials: 10,
            capacityAdded: Res(), buildWork: 60, buildCostStone: 120);

        public static readonly ModuleDefinition WallT2 = new ModuleDefinition(
            ModuleType.Wall, 2, "요새벽", Res(), Res(ResourceKind.Power, 2),
            crewSlots: 0, meanSolsBetweenFailures: 12000, buildCostMaterials: 70, repairCostMaterials: 16,
            capacityAdded: Res(), buildWork: 130, buildCostStone: 420);

        /// <summary>Where humanoids are built, stored and charged.</summary>
        public static readonly ModuleDefinition RobotBayT1 = new ModuleDefinition(
            ModuleType.RobotBay, 1, "로봇 격납고", Res(), Res(ResourceKind.Power, 4),
            crewSlots: 0, meanSolsBetweenFailures: 320, buildCostMaterials: 70, repairCostMaterials: 12,
            capacityAdded: Res());

        public static readonly ModuleDefinition RobotBayT2 = new ModuleDefinition(
            ModuleType.RobotBay, 2, "로봇 홀", Res(), Res(ResourceKind.Power, 8),
            crewSlots: 0, meanSolsBetweenFailures: 380, buildCostMaterials: 150, repairCostMaterials: 18,
            capacityAdded: Res());

        // --- What the lab makes possible --------------------------------------
        /// <summary>Worth four sets of panels, and a dust storm means nothing to it.</summary>
        public static readonly ModuleDefinition ReactorT1 = new ModuleDefinition(
            ModuleType.Reactor, 1, "핵융합로", Res(ResourceKind.Power, 85), Res(),
            crewSlots: 0, meanSolsBetweenFailures: 500, buildCostMaterials: 150, repairCostMaterials: 20,
            capacityAdded: Res(ResourceKind.Power, 200));

        public static readonly ModuleDefinition HeatWellT1 = new ModuleDefinition(
            ModuleType.HeatWell, 1, "지열정", Res(ResourceKind.Power, 25), Res(),
            crewSlots: 0, meanSolsBetweenFailures: 700, buildCostMaterials: 80, repairCostMaterials: 10,
            capacityAdded: Res(ResourceKind.Power, 40));

        public static readonly ModuleDefinition ShieldT1 = new ModuleDefinition(
            ModuleType.Shield, 1, "방어막", Res(), Res(ResourceKind.Power, 20),
            crewSlots: 0, meanSolsBetweenFailures: 900, buildCostMaterials: 160, repairCostMaterials: 20,
            capacityAdded: Res());

        /// <summary>No powder and no shell: two rails, a great deal of current, and a dart.</summary>
        public static readonly ModuleDefinition TurretT3 = new ModuleDefinition(
            ModuleType.Turret, 3, "레일건", Res(), Res(ResourceKind.Power, 8),
            crewSlots: 0, meanSolsBetweenFailures: 320, buildCostStone: 60, buildCostMaterials: 185, repairCostMaterials: 16,
            capacityAdded: Res());

        /// <summary>Finds a definition by type and tier. Used to rehydrate saves.</summary>
        public static ModuleDefinition Find(ModuleType type, int tier)
        {
            foreach (ModuleDefinition def in All)
                if (def.Type == type && def.Tier == tier) return def;
            return null;
        }

        public static IReadOnlyList<ModuleDefinition> All
        {
            get
            {
                return new[]
                {
                    GeneratorT1, GeneratorT2,
                    LifeSupportT1, LifeSupportT2,
                    GreenhouseT1, GreenhouseT2, HabitatInflatable, HabitatT1,
                    FuelPlantT1, WorkshopT1, LaboratoryT1,
                    CommsArrayT1, CommsArrayT2, InfirmaryT1,
                    RadiationShelterT1, StorageDepotT1, VehicleBayT1,
                    TurretT1, TurretT2, BarracksT1, BarricadeT1, WatchtowerT1, DronePadT1, TunnelsT1, TunnelsT2,
                    HabitatT3, GreenhouseT3, WorkshopT2, LaboratoryT2, FuelPlantT2, InfirmaryT2, RadiationShelterT2,
                    StorageDepotT2, StorageDepotT3, VehicleBayT2, BarracksT2, BarricadeT2, WatchtowerT2, DronePadT2,
                    QuarryT1, QuarryT2, WallT1, WallT2, RobotBayT1, RobotBayT2,
                    ReactorT1, HeatWellT1, ShieldT1, TurretT3
                };
            }
        }
    }
}
