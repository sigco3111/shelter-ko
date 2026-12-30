using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Crew;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// Where new people come from. Not from Earth: survivors, prisoners who change sides and the workers of a
    /// beaten rival all come through here (asked for, 2026-12-22). Humanoids are built instead.
    /// </summary>
    public sealed partial class MarsColony
    {
        /// <summary>People who want to live here and have no bed yet. Beds are the only thing they wait for.</summary>
        public int Waiting { get; internal set; }
        public const int MaxWaiting = 8;

        /// <summary>Where each of those waiting comes from, in the order they move in. Empty when nobody knows.</summary>
        internal readonly List<string> WaitingFrom = new List<string>();

        internal void Welcome(int people, string from = "")
        {
            int added = Math.Min(people, MaxWaiting - Waiting);
            for (int i = 0; i < added; i++) WaitingFrom.Add(from);
            Waiting += Math.Max(0, added);
        }

        /// <summary>
        /// Seven people and a humanoid. Two of the people are security: one trained to fight, one to work unseen.
        /// The rest each arrive good at something (asked for, 2026-12-23).
        /// </summary>
        public void AddLandingParty()
        {
            string[] names = { "Okonkwo", "Vasquez", "Haddad", "Sorensen", "Ito", "Nakamura", "Adeyemi" };
            for (int i = 0; i < names.Length; i++) AddCrew(new CrewMember("c" + i, names[i], 3));

            (int Person, Field Field, int Level)[] skills =
            {
                (0, Field.Combat, 3),
                (1, Field.Combat, 2), (1, Field.Spying, 2),
                (2, Field.Building, 2),
                (3, Field.Farming, 2),
                (4, Field.Farming, 1),
                (5, Field.Scouting, 2),
                (6, Field.Building, 1), (6, Field.Scouting, 1),
            };
            foreach ((int person, Field field, int level) in skills)
                CrewById("c" + person).Learn(field, Experience.NeededFor(level));
            CrewById("c0").SetStandingOrder(StandingOrder.Guard);
            CrewById("c1").SetStandingOrder(StandingOrder.Guard);
            AddHumanoid("h1");
        }

        private void AdvanceWaiting(TickReport report)
        {
            List<CrewMember> movedIn = new List<CrewMember>();
            while (Waiting > 0 && FreeBunks > 0)
            {
                Waiting--;
                movedIn.Add(Newcomer(NextOrigin()));
            }
            if (movedIn.Count == 0) return;
            string from = movedIn.Count == 1 && movedIn[0].From != "" ? " (" + movedIn[0].From + " 출신)" : "";
            report.AddNews("join", (movedIn.Count > 2 ? movedIn.Count + "명" : NamesOf(movedIn)) + "이(가) 들어왔습니다" + from);
        }

        private string NextOrigin()
        {
            if (WaitingFrom.Count == 0) return "";
            string from = WaitingFrom[0];
            WaitingFrom.RemoveAt(0);
            return from;
        }

        /// <summary>
        /// Everybody has done something before they come here (asked for, 2026-12-23): good at one thing, and
        /// sometimes at a second. Outlaws have mostly fought and hidden.
        /// </summary>
        private void GivePast(CrewMember newcomer)
        {
            bool wasOutlaw = _gangs.Any(g => g.Name == newcomer.From);
            Field first = wasOutlaw
                ? (_rng.NextDouble() < .6 ? Field.Combat : Field.Spying)
                : (Field)_rng.NextInt(0, Experience.Fields);
            double luck = _rng.NextDouble();
            newcomer.Learn(first, Experience.NeededFor(luck < .4 ? 1 : luck < .8 ? 2 : 3));
            Field second = (Field)_rng.NextInt(0, Experience.Fields);
            if (second != first && _rng.NextDouble() < .45) newcomer.Learn(second, Experience.NeededFor(1));
        }

        /// <summary>Names for newcomers, so they are people and not "Crew 9".</summary>
        private static readonly string[] ArrivalNames =
        {
            "Moreau", "Castellanos", "Fitzgerald", "Oyelaran", "Novak", "Rahimi",
            "Lindqvist", "Baptiste", "Zhao", "Kowalski", "Mbeki", "Ferreira",
            "Tanaka", "Okafor", "Reyes", "Hansen", "Mehta", "Popescu",
            "Silva", "Kaya", "Dubois", "Nguyen", "Farah", "Olsen",
            "Park", "Moretti", "Achebe", "Santos", "Weiss", "Iyer",
            "Quispe", "Larsen", "Diallo", "Horvat", "Tran", "Byrne",
            "Cohen", "Sato", "Mensah", "Petrov", "Alvarez", "Nilsen",
            "Chopra", "Marin", "Adair", "Lopes", "Yilmaz", "Bakker"
        };
        private int _arrivals;

        private CrewMember Newcomer(string from = "")
        {
            string name = UnusedName();
            _arrivals++;
            CrewMember newcomer = new CrewMember("a" + _arrivals, name, 3) { From = from };
            GivePast(newcomer);
            AddCrew(newcomer);
            return newcomer;
        }

        /// <summary>The next name on the list nobody here has. When all are taken, one gets a number.</summary>
        private string UnusedName()
        {
            string name = null;
            for (int i = 0; i < ArrivalNames.Length; i++)
            {
                name = ArrivalNames[(_arrivals + i) % ArrivalNames.Length];
                if (!LivingCrew.Any(c => c.Name == name)) return name;
            }
            return name + " " + (2 + _arrivals / ArrivalNames.Length);
        }
    }
}
