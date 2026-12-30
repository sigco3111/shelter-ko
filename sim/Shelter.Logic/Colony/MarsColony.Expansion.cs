using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Outposts;
using Shelter.Logic.Presentation;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>Something you can build at a colony you took over.</summary>
    public sealed class WonWork
    {
        public string Name;
        public int Materials, Sols;

        /// <summary>What it makes. Null for the ones that help in another way.</summary>
        public ResourceKind? Kind;
        public double PerSol;
        public int Beds;

        public static readonly IReadOnlyList<WonWork> All = new[]
        {
            new WonWork { Name = RivalBase.Wall, Materials = 70, Sols = 6 },
            new WonWork { Name = RivalBase.Turret, Materials = 60, Sols = 5 },
            new WonWork { Name = RivalBase.Barracks, Materials = 50, Sols = 5 },
            new WonWork { Name = RivalBase.SolarField, Materials = 45, Sols = 4, Kind = ResourceKind.Power, PerSol = 16.0 },
            new WonWork { Name = RivalBase.Workshop, Materials = 60, Sols = 6, Kind = ResourceKind.Materials, PerSol = 5.0 },
            new WonWork { Name = RivalBase.Homes, Materials = 60, Sols = 6, Beds = 4 },
            new WonWork { Name = RivalBase.HopperPad, Materials = 80, Sols = 7 },
            new WonWork { Name = RivalBase.Rail, Materials = 120, Sols = 8 }, // and more for every step of the way
        };

        public static WonWork Find(string name) { return All.First(work => work.Name == name); }
    }

    /// <summary>
    /// THEIR BUILDINGS ARE YOUR BUILDINGS (asked for, 2026-12-23: "their buildings are becoming my buildings", "I'm gonna
    /// have to pay for their negatives", "build a rail from mine to theirs"). You build there, you pay for what the place
    /// uses up, and you go on exploring from it. A rail line is the fast way between the two.
    /// </summary>
    public sealed partial class MarsColony
    {
        private const double RailPerDistance = 170.0, RailSolsPerDistance = 9.0;
        private const int NearRings = 2, HelpersByRail = 2;

        // ------------------------------------------------------- building there ---

        public int CostOf(OutpostInstance home, WonWork work)
        {
            if (work.Name != RivalBase.Rail) return work.Materials;
            return (int)Math.Round((work.Materials + DistanceTo(home) * RailPerDistance) / 10.0) * 10;
        }

        public int SolsFor(OutpostInstance home, WonWork work)
        {
            return work.Sols + (work.Name == RivalBase.Rail ? (int)Math.Round(DistanceTo(home) * RailSolsPerDistance) : 0);
        }

        private double DistanceTo(OutpostInstance home) { return RivalById(home.SiteId)?.Distance ?? Rival.Near; }

        /// <summary>What does not stand there yet.</summary>
        public IEnumerable<WonWork> OffersAt(OutpostInstance home)
        {
            if (!IsWonBase(home)) return Enumerable.Empty<WonWork>();
            HashSet<string> standing = new HashSet<string>(BuildingsAt(home).Select(b => b.Place.Name).Concat(home.Added));
            return WonWork.All.Where(work => !standing.Contains(work.Name));
        }

        /// <summary>Null when it can be started.</summary>
        public string WhyCannotBuildAt(OutpostInstance home, WonWork work)
        {
            if (home == null || !IsWonBase(home)) return "그곳에 당신의 시설이 없습니다";
            if (home.Silent) return "먼저 그곳에 무슨 일이 있었는지 확인하세요";
            if (home.Work != null) return "아직 짓고 있는 것이 있습니다";
            int cost = CostOf(home, work);
            return Resources.Has(ResourceKind.Materials, cost) ? null : "자재가 " + cost + " 필요합니다";
        }

        /// <summary>The people there build it. Null, or why not.</summary>
        public string BuildAt(string outpostId, string name)
        {
            OutpostInstance home = OutpostById(outpostId);
            WonWork work = home == null ? null : OffersAt(home).FirstOrDefault(w => w.Name == name);
            if (work == null) return "이미 그곳에 서 있습니다";
            string refusal = WhyCannotBuildAt(home, work);
            if (refusal != null) return refusal;
            Resources.Consume(ResourceKind.Materials, CostOf(home, work));
            home.Work = name;
            home.WorkDueSol = Sol + (Testing ? 1 : SolsFor(home, work));
            return null;
        }

        private void AdvanceWork(OutpostInstance home, TickReport report)
        {
            if (home.Silent) home.WorkDueSol++; // nobody is building while raiders sit in it
            if (home.Silent || Sol < home.WorkDueSol) return;
            home.Added.Add(home.Work);
            string place = LowerFirst(Called(home));
            report.AddNews("good", home.Work == RivalBase.Rail
                ? place + "으로 가는 철도가 열렸습니다. 사람들이 금방 도착합니다"
                : "The " + home.Work.ToLowerInvariant() + " at " + place + (home.Work == RivalBase.Homes ? " are ready" : " is ready"));
            home.Work = null;
        }

        private static int BedsAddedAt(OutpostInstance home)
        {
            return home.Silent ? 0 : home.Added.Sum(name => WonWork.Find(name).Beds);
        }

        // ------------------------------------------------------ what it uses up ---

        /// <summary>What a place of ours takes out of the stores each sol.</summary>
        public double UsedAt(OutpostInstance home, ResourceKind kind)
        {
            if (!IsWonBase(home) || home.Silent) return 0.0;
            if (kind == ResourceKind.Food) return home.Locals * CrewNeeds.FoodPerSol;
            if (kind != ResourceKind.Power) return 0.0;
            IEnumerable<string> running = BuildingsAt(home).Where(b => b.Works).Select(b => b.Place.Name);
            if (HasRail(home)) running = running.Append(RivalBase.Rail);
            return running.Sum(name => RivalBase.PowerUse.TryGetValue(name, out double power) ? power : 0.0);
        }

        private double WonBasePower { get { return _outposts.Sum(o => UsedAt(o, ResourceKind.Power)); } }

        private int LocalsToFeed { get { return _outposts.Where(o => IsWonBase(o) && !o.Silent).Sum(o => o.Locals); } }

        /// <summary>What its solar field gives under a clear sky.</summary>
        public double WonSolar(OutpostInstance home)
        {
            return HasWorking(home, RivalBase.SolarField) ? WonWork.Find(RivalBase.SolarField).PerSol : 0.0;
        }

        // ------------------------------------------------------ going on from it ---

        public bool HasRail(OutpostInstance home) { return !home.Silent && home.Added.Contains(RivalBase.Rail); }

        /// <summary>Close enough to a colony of yours to set out from there.</summary>
        public bool IsNearWonBase(MapSite site) { return RingsFromWonBase(site, home => true) <= NearRings; }

        private bool GoesByRail(MapSite site)
        {
            return !site.RequiresFlight && RingsFromWonBase(site, HasRail) <= NearRings;
        }

        /// <summary>As the map shows it: how many rings away the nearest of those colonies is.</summary>
        private int RingsFromWonBase(MapSite site, Func<OutpostInstance, bool> counts)
        {
            int nearest = int.MaxValue;
            List<OutpostInstance> homes = _outposts.Where(o => IsWonBase(o) && !o.Silent && counts(o)).ToList();
            if (homes.Count == 0) return nearest;
            int outermost = MapPresenter.OutermostRing(Map);
            double width = (1.0 - MapPresenter.InnerRingRadius) / Math.Max(1, outermost - 1);
            double x = MapPresenter.RingX(site, outermost), y = MapPresenter.RingY(site, outermost);
            foreach (Rival rival in homes.Select(o => RivalById(o.SiteId)).Where(r => r != null))
            {
                double away = Distance(Math.Cos(rival.Angle) * rival.Distance, Math.Sin(rival.Angle) * rival.Distance, x, y);
                nearest = Math.Min(nearest, Math.Max(1, (int)Math.Ceiling(away / width)));
            }
            return nearest;
        }

        /// <summary>A guard at the other end of the line is here before the raiders are.</summary>
        private bool ComesByRail(CrewMember member)
        {
            OutpostInstance post = IsOutThere(member) ? OutpostById(member.Watching) : null;
            return post != null && HasRail(post) && member.IsAvailable;
        }

        /// <summary>And the other way round: the best of those at home go to help.</summary>
        private IEnumerable<CrewMember> HelpByRail(OutpostInstance outpost)
        {
            if (!HasRail(outpost)) return Enumerable.Empty<CrewMember>();
            return Defenders().Where(c => !IsOutThere(c)).OrderByDescending(c => c.LevelIn(Field.Combat)).Take(HelpersByRail);
        }
    }
}
