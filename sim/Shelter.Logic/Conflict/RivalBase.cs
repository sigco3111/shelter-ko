using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Conflict
{
    /// <summary>One building of another colony, and where it stands. The dome is at 0, 0.</summary>
    public sealed class RivalBuilding
    {
        public string Name;
        public double X, Y;

        /// <summary>How many turrets and barracks keep an eye on it.</summary>
        public int Watchers;
    }

    /// <summary>What stands at another colony. It follows from how strong they are, so it changes as they do.</summary>
    public static class RivalBase
    {
        public const string Dome = "돔", Greenhouse = "온실", Reactor = "원자로", Institute = "연구원",
            Barracks = "병영", Turret = "기관포탑", HopperPad = "호퍼 패드";

        /// <summary>What a base of theirs does for you once it is yours. The first in the list gets the first worker.</summary>
        public static readonly IReadOnlyList<KeyValuePair<string, ResourceKind?>> Works = new[]
        {
            new KeyValuePair<string, ResourceKind?>(Greenhouse, ResourceKind.Food),
            new KeyValuePair<string, ResourceKind?>(Reactor, ResourceKind.Fuel),
            new KeyValuePair<string, ResourceKind?>(Dome, ResourceKind.Materials),
            new KeyValuePair<string, ResourceKind?>(Institute, null), // helps in the lab
        };

        /// <summary>What you can add yourself, once a colony is yours.</summary>
        public const string SolarField = "태양광 발전소", Workshop = "작업장", Homes = "주거", Wall = "성벽", Rail = "철도";

        /// <summary>Power each of them takes from the grid every sol while it works.</summary>
        public static readonly IReadOnlyDictionary<string, double> PowerUse = new Dictionary<string, double>
        {
            { Dome, 2 }, { Greenhouse, 3 }, { Reactor, 3 }, { Institute, 3 }, { Barracks, 1 }, { Turret, 1 },
            { HopperPad, 1 }, { Workshop, 3 }, { Homes, 2 }, { Rail, 2 },
        };

        /// <summary>A guard sees this far.</summary>
        private const double Sight = 2.1;

        private static readonly double[][] Plots =
        {
            new[] { -1.7, -.9 }, new[] { 1.7, -1.0 }, new[] { -1.6, 1.1 },
            new[] { 1.8, 1.0 }, new[] { .1, -2.0 }, new[] { 0.0, 2.0 },
        };

        /// <summary>Further out, for what is added later. The wall goes round everything.</summary>
        private static readonly double[][] OuterPlots =
        {
            new[] { 3.3, .1 }, new[] { -3.3, .2 }, new[] { -2.0, -2.9 }, new[] { 2.0, 2.9 },
            new[] { 2.1, -2.9 }, new[] { -2.0, 3.0 },
        };

        /// <summary>Where the things stand that were added, in the order they were built.</summary>
        public static List<RivalBuilding> LayOutAdded(IEnumerable<string> added)
        {
            var buildings = new List<RivalBuilding>();
            foreach (string name in added.Where(name => name != Rail))
            {
                double[] plot = name == Wall ? new[] { 0.0, 0.0 } : OuterPlots[buildings.Count(b => b.Name != Wall) % OuterPlots.Length];
                buildings.Add(new RivalBuilding { Name = name, X = plot[0], Y = plot[1] });
            }
            return buildings;
        }

        public static IEnumerable<string> BuildingsWith(int strength)
        {
            yield return Dome;
            yield return Greenhouse;
            yield return Reactor;
            yield return Institute;
            if (strength >= 3) yield return Barracks;
            if (strength >= 5) yield return Turret;
            if (strength >= 6) yield return HopperPad;
        }

        /// <summary>The same colony is always laid out the same way, and no two are alike.</summary>
        public static List<RivalBuilding> LayOut(string rivalId, int strength, Func<string, bool> isDown)
        {
            int shift = rivalId.Sum(letter => letter);
            int step = shift % 2 == 0 ? 1 : 5; // both visit every one of the six plots
            var buildings = new List<RivalBuilding>();
            foreach (string name in BuildingsWith(strength))
            {
                double[] plot = name == Dome ? new[] { 0.0, 0.0 } : Plots[(shift + step * buildings.Count) % Plots.Length];
                buildings.Add(new RivalBuilding { Name = name, X = plot[0], Y = plot[1] });
            }
            List<RivalBuilding> guards = buildings.Where(b => Guards(b.Name) && !isDown(b.Name)).ToList();
            foreach (RivalBuilding building in buildings)
                building.Watchers = guards.Count(g => Math.Sqrt(Square(g.X - building.X) + Square(g.Y - building.Y)) <= Sight);
            return buildings;
        }

        private static bool Guards(string name) { return name == Barracks || name == Turret; }

        private static double Square(double x) { return x * x; }
    }
}
