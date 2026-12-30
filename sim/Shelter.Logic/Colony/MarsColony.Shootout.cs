using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// The one fight the player can take on in person: a team has found a camp, and somebody has to go in first.
    /// Left alone, the team does it by itself, on the odds that were shown (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        private const int SolsHurtInShootout = 6;

        private void ReachCamps(TickReport report)
        {
            foreach (Operation hunt in _missions.Where(m => m.Kind == MissionKind.Hunt && !m.IsAtCamp && m.ReturnSol == Sol + 1))
            {
                Gang gang = GangById(hunt.RivalId);
                if (gang == null || !gang.IsAround() || AliveAmong(hunt.CrewIds).Count == 0) continue;
                hunt.IsAtCamp = true;
                report.AddNews("camp", NamesOf(AliveAmong(hunt.CrewIds)) + "이(가) " + gang.Called() + "의 소굴을 찾았습니다");
            }
        }

        /// <summary>How many the shooter meets: everybody in a camp, or whoever is out with the leader.</summary>
        public static int Facing(Operation hunt, Gang gang)
        {
            return hunt.Pursuit == null ? gang.Men : Math.Min(gang.Men, 1 + MostBodyguards);
        }

        /// <summary>How it went. Whoever is left of the gang stays; whoever fired the shots may come home hurt.</summary>
        public string FinishShootout(string gangId, string shooterId, int down, bool isShooterHurt, TickReport report)
        {
            Gang gang = GangById(gangId);
            Operation hunt = _missions.FirstOrDefault(m => m.RivalId == gangId && m.IsAtCamp && m.Won == null);
            if (gang == null || hunt == null || !hunt.CrewIds.Contains(shooterId)) return "이제 아무도 없습니다";
            hunt.Won = down >= Facing(hunt, gang) && !isShooterHurt;
            if (hunt.Pursuit != null) hunt.ReturnSol = Sol + 1;
            CrewMember shooter = CrewById(shooterId);
            if (isShooterHurt && shooter != null) shooter.Injure(SolsHurtInShootout);
            if (hunt.Won == true) SearchThem(gang, hunt, shooter, report);
            else gang.Men = Math.Max(1, gang.Men - Math.Max(0, down));
            return null;
        }

        /// <summary>
        /// Everything they had, there and then: whoever won it with their own hands wants to see it
        /// (asked for, 2026-12-23). Nothing stays hidden from somebody standing in the camp.
        /// </summary>
        private void SearchThem(Gang gang, Operation hunt, CrewMember shooter, TickReport report)
        {
            List<CrewMember> team = AliveAmong(hunt.CrewIds);
            bool isManhunt = hunt.Pursuit != null, hasPrisoner = !isManhunt && BringBackAlive(gang, team);
            string how = isManhunt ? shooter.Name + "이(가) " + gang.Leader + "을(를) 처치했습니다" : NamesOf(team) + "이(가) " + gang.Called() + "을(를) 와해시켰습니다";
            BreakUp(gang, team, how, true, report);
            if (hasPrisoner) report.AddNews("prisoner", "감방에 " + gang.Title() + " 조직원 한 명이 잡혀 있습니다");
        }
    }
}
