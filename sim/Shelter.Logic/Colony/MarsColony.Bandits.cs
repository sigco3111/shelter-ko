using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Modules;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// The gangs out there and the life they lead: whom they rob, how they grow, and what happens when two of them
    /// meet. They need nobody's permission and no war, so there is a danger left when every colony likes you.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const int MostGangs = 4, LargestGang = 8;
        private const int FirstGangSol = 14, TopSkill = 4, SolsToGetBetter = 40, SolsBetweenRunIns = 24;
        private const double RobsYou = .6, SpottedByDrone = .06, StrongColony = 4;

        private static readonly string[] GangNames =
        {
            "먼지 자칼", "붉은 손", "구리 쥐", "야간조", "깨진 바이저", "녹 왕들", "잿더미 패거리", "추방자들",
        };

        private static readonly string[] Outlaws =
        {
            "늙은 마로", "세이블", "땜장이", "까치", "탱크 둘", "코요테", "속삭이", "루크",
        };

        private readonly List<Gang> _gangs = new List<Gang>();
        private int _gangsEver;

        /// <summary>Everybody there ever was. Those that are gone have nobody left.</summary>
        internal IReadOnlyList<Gang> AllGangs { get { return _gangs; } }

        public IEnumerable<Gang> Gangs { get { return _gangs.Where(g => g.IsAround()); } }

        /// <summary>When the next outlaws turn up. Zero in colonies without neighbours.</summary>
        public int NextGangSol { get; internal set; }

        public Gang GangById(string id) { return _gangs.FirstOrDefault(g => g.Id == id); }

        internal void RestoreGang(Gang gang)
        {
            _gangs.Add(gang);
            _gangsEver++;
        }

        /// <summary>A colony or a gang, seen as somebody who attacks you.</summary>
        public Rival WhoIs(string id)
        {
            Rival rival = RivalById(id);
            Gang gang = rival == null ? GangById(id) : null;
            return gang == null ? rival : new Rival(gang.Id, gang.Name, gang.Angle) { Strength = gang.Men, Relation = -100.0 };
        }

        private void ExpectBandits(SeededRandom rng)
        {
            if (NextGangSol == 0) NextGangSol = Sol + FirstGangSol + rng.NextInt(0, 8);
        }

        private void AdvanceBandits(TickReport report)
        {
            BringGunsHome();
            if (NextGangSol == 0 && _gangs.Count == 0) return;
            LookForCamps(report);
            ReachCamps(report);
            AdvanceManhunts(report);
            if (NextGangSol > 0 && Sol >= NextGangSol)
            {
                NextGangSol = Sol + 30 + _rng.NextInt(0, 25);
                if (Gangs.Count() < MostGangs) TurnUp(1 + _rng.NextInt(0, 2));
            }
            foreach (Gang gang in Gangs.ToList()) AdvanceGang(gang, report);
            if (Sol % SolsBetweenRunIns == 0) TwoGangsMeet(report);
        }

        private Gang TurnUp(int men)
        {
            int number = _gangsEver++;
            List<Rival> colonies = _rivals.Where(r => !r.Beaten).ToList();
            Gang gang = new Gang
            {
                Id = "gang" + number,
                Name = GangNames[number % GangNames.Length],
                Leader = Outlaws[number % Outlaws.Length],
                From = colonies.Count > 0 ? colonies[_rng.NextInt(0, colonies.Count)].Name : "잃어버린 콜로니",
                Men = men,
                Skill = Math.Min(TopSkill, _rng.NextInt(0, 3) + Sol / 120),
                NextMoveSol = Sol + 5 + _rng.NextInt(0, 6),
            };
            PitchCamp(gang);
            MakeAName(gang);
            _gangs.Add(gang);
            return gang;
        }

        /// <summary>Somewhere out of the way, and nobody knows where.</summary>
        private void PitchCamp(Gang gang)
        {
            gang.Angle = _rng.NextDouble() * FullCircle;
            gang.Distance = .38 + _rng.NextDouble() * .22;
            gang.IsKnown = false;
        }

        private void AdvanceGang(Gang gang, TickReport report)
        {
            MakeAName(gang);
            if (Sol % SolsToGetBetter == 0) gang.Skill = Math.Min(TopSkill, gang.Skill + 1);
            if (!gang.IsKnown && BestTier(ModuleType.DronePad) > 0 && _rng.NextDouble() < SpottedByDrone)
            {
                gang.IsKnown = true;
                report.AddNews("bandits", "드론이 " + gang.Called() + "의 야영지를 찾았습니다");
            }
            WearDownCaptive(gang, report);
            SendOtherHunters(gang, report);
            if (!gang.IsAround()) return;
            if (PendingRaid != null) return;
            if (gang.AttackSol > 0 && Sol >= gang.AttackSol) AttackInTheOpen(gang);
            if (gang.AttackSol > 0 || Sol < gang.NextMoveSol || PendingRaid != null) return;
            gang.NextMoveSol = Sol + 8 + _rng.NextInt(0, 8);
            bool cameForYou = Sol >= QuietSols && _rng.NextDouble() < RobsYou && ComeForYou(gang, report);
            if (!cameForYou) RobAColony(gang, report);
        }

        private void RobAColony(Gang gang, TickReport report)
        {
            List<Rival> colonies = _rivals.Where(r => !r.Beaten).ToList();
            if (colonies.Count == 0) return;
            Rival victim = colonies[_rng.NextInt(0, colonies.Count)];
            if (victim.Strength >= StrongColony && _rng.NextDouble() < .3)
            {
                string name = gang.Called();
                gang.Men--;
                if (!gang.IsAround()) Disband(gang, victim.Name + " caught " + name, report);
                return;
            }
            Stock(victim, -8.0);
            gang.Loot += 15.0;
            gang.Jobs++;
            WantRevenge(victim, gang, report);
            bool somebodyJoins = gang.Men < LargestGang && _rng.NextDouble() < .3;
            if (somebodyJoins) gang.Men++;
            if (_rng.NextDouble() < .35) report.AddNews("bandits", gang.Title() + "이(가) " + victim.Name + "을(를) 털었습니다");
        }

        /// <summary>Equals join up. Otherwise the bigger one takes what the smaller one had.</summary>
        private void TwoGangsMeet(TickReport report)
        {
            List<Gang> bySize = Gangs.OrderByDescending(g => g.Men).ToList();
            if (bySize.Count < 2 || _rng.NextDouble() < .4) return;
            Gang small = bySize[bySize.Count - 1], big = bySize[_rng.NextInt(0, bySize.Count - 1)];
            string bigName = big.Title(), smallName = small.Called();
            bool joinUp = big.Men + small.Men <= LargestGang && _rng.NextDouble() < .55;
            if (joinUp) big.Men += small.Men;
            else if (big.Men > 1) big.Men--;
            big.Loot += small.Loot;
            big.Goods.AddRange(small.Goods);
            big.HasRobot |= small.HasRobot;
            big.CostYou += small.CostYou;
            big.Jobs += small.Jobs;
            big.Reward = Math.Min(HighestReward, big.Reward + small.Reward);
            big.Skill = Math.Max(big.Skill, small.Skill);
            HandOver(small, big);
            small.Men = 0;
            report.AddNews("bandits", bigName + (joinUp ? "과 " + smallName + "이(가) 힘을 합쳤습니다" : "이(가) " + smallName + "을(를) 없앴습니다"));
        }

        /// <summary>Nobody is left. The colonies are glad, and glad of you if you did it.</summary>
        private void Disband(Gang gang, string how, TickReport report)
        {
            gang.Men = 0;
            SetFree(gang);
            report.AddNews("bandits", how);
        }

        /// <summary>For test mode: a gang you know of, that comes at once.</summary>
        private string CheatBandits()
        {
            Gang gang = Gangs.FirstOrDefault() ?? TurnUp(3);
            gang.Men = Math.Max(3, gang.Men);
            gang.IsKnown = true;
            gang.Loot = Math.Max(40.0, gang.Loot);
            gang.NextMoveSol = Sol + 1;
            return gang.Title() + " have a camp near you";
        }
    }
}
