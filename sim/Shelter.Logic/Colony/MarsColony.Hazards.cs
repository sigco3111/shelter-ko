using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>What the sky and the ground throw at the colony: flares, meteors and quakes.</summary>
    public sealed partial class MarsColony
    {
        public const int FlareWarningSols = 3;
        public const int FlareSols = 2;
        public const double FlareDoseOutside = 70.0, FlareDoseOutpost = 30.0, FlareDoseIndoors = 10.0;

        private int _craters;

        /// <summary>Sols of radiation storm left, counting this one.</summary>
        public int FlareLeft { get; internal set; }
        public int NextFlareSol { get; internal set; }
        public int NextStrikeSol { get; internal set; }
        public int NextQuakeSol { get; internal set; }

        /// <summary>Sols until a flare arrives, or zero when none is on the way.</summary>
        public int FlareWarning
        {
            get
            {
                int solsLeft = NextFlareSol - Sol;
                return FlareLeft == 0 && solsLeft > 0 && solsLeft <= FlareWarningSols ? solsLeft : 0;
            }
        }

        /// <summary>Behind rock, a flare is something you read about.</summary>
        public bool SafeFromFlares { get { return HasBunker || HasTunnels || Knows(Science.Glass); } }

        internal void StartHazards(SeededRandom rng)
        {
            if (NextFlareSol == 0)
            {
                NextFlareSol = Sol + 44 + rng.NextInt(0, 16);
                NextStrikeSol = Sol + 62 + rng.NextInt(0, 30);
                NextQuakeSol = Sol + 90 + rng.NextInt(0, 40);
                NextAmbushSol = Sol + 75 + rng.NextInt(0, 20);
            }
            if (Map.ById("find1") == null) HideFinds(rng);
        }

        /// <summary>Things only somebody looking down can find: the drone is how you meet them.</summary>
        private void HideFinds(SeededRandom rng)
        {
            (string Name, MapSiteKind Kind, int Ring)[] finds =
            {
                ("Sealed Container", MapSiteKind.Box, 1),
                ("Sealed Container", MapSiteKind.Box, 3),
                ("Sealed Container", MapSiteKind.Box, 4),
                ("Lost Colony", MapSiteKind.Settlement, 2),
                ("Lost Colony", MapSiteKind.Settlement, 4),
            };
            for (int i = 0; i < finds.Length; i++)
                Map.Add(SiteInRing("find" + (i + 1), finds[i].Name, finds[i].Ring, finds[i].Kind, 1.0, rng.NextDouble()));
        }

        /// <summary>A place somewhere on the ring. turn runs from 0 to 1, all the way round.</summary>
        private static MapSite SiteInRing(string id, string name, int ring, MapSiteKind kind, double yield, double turn)
        {
            double angle = turn * FullCircle;
            double distance = ring * MapGenerator.WorldUnitsPerRing;
            return new MapSite(id, name, ring, kind, yield,
                Math.Round(Math.Cos(angle) * distance, 1),
                Math.Round(Math.Sin(angle) * distance, 1));
        }

        private void AdvanceHazards(TickReport report)
        {
            if (NextFlareSol == 0) return;                          // quiet colonies: balance runs and old tests
            AdvanceFlare(report);
            if (Sol >= NextStrikeSol)
            {
                NextStrikeSol = Sol + 85 + _rng.NextInt(0, 60);
                MeteorStrikes(report);
            }
            if (Sol >= NextQuakeSol)
            {
                int quietSols = Map.Site != null && Map.Site.Id == "tharsis" ? 80 : 130;
                NextQuakeSol = Sol + quietSols + _rng.NextInt(0, 60);
                GroundShakes(report);
            }
        }

        /// <summary>
        /// The sun throws particles that no thin air stops. Real, and the reason crews need
        /// somewhere with rock overhead. The same burst drowns every radio.
        /// </summary>
        private void AdvanceFlare(TickReport report)
        {
            if (FlareLeft == 0 && Sol < NextFlareSol)
            {
                if (NextFlareSol - Sol == FlareWarningSols)
                    report.AddNews("flare", "태양 폭발이 " + FlareWarningSols + "솔 뒤 닥칩니다");
                return;
            }
            if (FlareLeft == 0) BeginFlare(report);
            foreach (CrewMember member in LivingCrew.ToList())
            {
                CrewStatus before = member.Status;
                member.AccrueDose(FlareDoseFor(member));
                if (member.Status != before) report.CrewStatusChanges.Add(member.Name + " took too much radiation");
            }
            FlareLeft--;
            if (FlareLeft == 0) report.AddNews("good", "태양 폭발이 지나갔습니다");
        }

        private void BeginFlare(TickReport report)
        {
            FlareLeft = FlareSols;
            NextFlareSol = Sol + 80 + _rng.NextInt(0, 50);
            report.AddNews("flare", "태양 폭발이 닥쳤습니다. 무전이 죽었습니다");
            foreach (OutpostInstance outpost in _outposts)
            {
                if (!outpost.Silent) GoQuiet(outpost);
            }
        }

        private double FlareDoseFor(CrewMember member)
        {
            switch (member.Assignment)
            {
                case AssignmentKind.Deployment:
                case AssignmentKind.Mission:
                    return FlareDoseOutside;
                case AssignmentKind.Outpost:
                    bool livesInCave = _outposts.Any(o =>
                        o.AssignedCrewIds.Contains(member.Id) && o.Definition == OutpostCatalog.CaveColony);
                    return livesInCave ? 0.0 : FlareDoseOutpost;
                default:
                    return SafeFromFlares ? 0.0 : FlareDoseIndoors;
            }
        }

        /// <summary>
        /// Mars has almost no air to burn a meteor up. In 2021 one dug a fresh crater and threw out
        /// buried ice, so a strike breaks something or shows you something.
        /// </summary>
        private void MeteorStrikes(TickReport report)
        {
            if (Shielded)
            {
                report.AddNews("good", "운석이 방어막에 부딪혀 타 버렸습니다");
                return;
            }
            List<ModuleInstance> standing = _modules
                .Where(m => m.IsOperational && !IsChosenPost(m.Definition.Type))
                .ToList();
            if (standing.Count > 0 && _rng.NextDouble() < .4)
            {
                ModuleInstance hit = standing[_rng.NextInt(0, standing.Count)];
                BreakDown(hit, report);
                report.AddNews("meteor", "운석이 " + hit.Definition.DisplayName + "에 떨어졌습니다");
                return;
            }
            bool isIce = _rng.NextDouble() < .6;
            UncoverGround(isIce ? MapSiteKind.IceDeposit : MapSiteKind.OreDeposit, "Fresh Crater");
            report.AddNews("meteor", "운석이 가까이에 구덩이를 파 " + (isIce ? "얼음" : "광석") + "이 드러났습니다");
        }

        /// <summary>Marsquakes are real and mild. This one may open a way underground.</summary>
        private void GroundShakes(TickReport report)
        {
            if (!Map.Sites.Any(s => s.Kind == MapSiteKind.LavaTube && s.IsAvailable && s.IsKnown))
            {
                UncoverGround(MapSiteKind.LavaTube, "Collapsed Roof");
                report.AddNews("quake", "화성 지진으로 근처 동굴 천장이 열렸습니다");
                return;
            }
            OutpostInstance shaken = _outposts.FirstOrDefault(o => !o.Silent && o.Definition.Role != OutpostRole.Relay);
            if (shaken != null) GoQuiet(shaken);
            report.AddNews("quake", "화성 지진이 땅을 흔들었습니다"
                + (shaken != null ? ". " + Called(shaken) + " has stopped answering" : ". Nothing broke"));
        }

        /// <summary>A new place on the first or second ring, there for everybody to see.</summary>
        private void UncoverGround(MapSiteKind kind, string name)
        {
            int ring = 1 + _rng.NextInt(0, 2);
            string id;
            do
            {
                _craters++;
                id = "new" + _craters;
            }
            while (Map.ById(id) != null);
            MapSite site = SiteInRing(id, name, ring, kind, 1.2, _rng.NextDouble());
            Map.Add(site);
            Chart(site);
        }

        /// <summary>On the map, and known for what it is.</summary>
        private static void Chart(MapSite site)
        {
            site.Detect();
            site.Charted = true;
        }
    }
}
