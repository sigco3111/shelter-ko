using System.Collections.Generic;
using System.Linq;

namespace Shelter.Logic.Conflict
{
    /// <summary>Proud ones want your ground, wary ones judge you by what you do, kind ones want to get on.</summary>
    public enum Nature { Proud, Wary, Kind }

    /// <summary>One of the colonies there can be, and how it starts out.</summary>
    public sealed class ColonyProfile
    {
        public string Id, Name;
        public Nature Nature;
        public int Strength;
        public double Relation;

        /// <summary>They hate you before you have done anything.</summary>
        public bool Hates;
    }

    /// <summary>Every colony there can be besides yours. The three in <see cref="RivalIds"/> are in every game.</summary>
    public static class ColonyRoster
    {
        /// <summary>The others: some games have a few of them from the start, and some land later.</summary>
        public static readonly IReadOnlyList<ColonyProfile> Others = new[]
        {
            Profile("메리디언", Nature.Wary, 3, 10.0),
            Profile("바이칼", Nature.Proud, 4, -70.0, hates: true),
            Profile("솔레이스", Nature.Kind, 2, 20.0),
            Profile("케스트럴", Nature.Wary, 4, 0.0),
            Profile("핼시언", Nature.Kind, 2, 26.0),
            Profile("아이언우드", Nature.Proud, 4, -18.0),
            Profile("카시니", Nature.Wary, 3, 5.0),
        };

        /// <summary>Only when you ask for more neighbours than a region usually has.</summary>
        public static readonly IReadOnlyList<ColonyProfile> Latecomers = new[]
        {
            Profile("하마탄", Nature.Proud, 4, -70.0, hates: true),
            Profile("올림피아", Nature.Proud, 4, -15.0),
            Profile("락슈미", Nature.Kind, 2, 18.0),
            Profile("파시피카", Nature.Kind, 3, 12.0),
        };

        private static ColonyProfile Profile(string name, Nature nature, int strength, double relation, bool hates = false)
        {
            return new ColonyProfile
            {
                Id = name.ToLowerInvariant(), Name = name, Nature = nature, Strength = strength, Relation = relation, Hates = hates,
            };
        }

        public static Nature NatureOf(string id)
        {
            if (id == RivalIds.Vostok) return Nature.Proud;
            if (id == RivalIds.Aurora) return Nature.Kind;
            return Others.Concat(Latecomers).FirstOrDefault(p => p.Id == id)?.Nature ?? Nature.Wary;
        }
    }
}
