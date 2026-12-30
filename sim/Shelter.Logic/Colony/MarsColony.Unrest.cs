using System;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// The third way to deal with a neighbour. A spy turns their own people against them, and enough
    /// anger brings the leaders down. The idea is the shinobi of Shogun: loyalty wears away, soldiers
    /// hold it together, and one day it breaks (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        public const double ReadyToRevolt = 60.0, UnrestFades = 0.4;
        public const int RevoltSols = 5;

        private static readonly string[] Tempers = { "만족", "불만", "분노", "곧 봉기" };

        /// <summary>In words: 0 content, 1 grumbling, 2 angry, 3 ready to rise up.</summary>
        public static int TemperOf(Rival rival)
        {
            if (rival.Unrest >= ReadyToRevolt) return 3;
            if (rival.Unrest >= 35.0) return 2;
            return rival.Unrest >= 12.0 ? 1 : 0;
        }

        /// <summary>What one visit does. A better spy finds the people others listen to.</summary>
        public static double UnrestFrom(int spying) { return 20.0 + 5.0 * spying; }

        /// <summary>Bad luck makes people angry as well, whoever is behind it.</summary>
        private static void Stir(Rival rival, double amount)
        {
            if (!rival.Beaten) rival.Unrest = Math.Max(0.0, Math.Min(100.0, rival.Unrest + amount));
        }

        /// <summary>The chance that it breaks out on any one sol.</summary>
        public static double RevoltOdds(Rival rival)
        {
            return rival.Unrest < ReadyToRevolt ? 0.0 : (rival.Unrest - 50.0) / 300.0;
        }

        /// <summary>The chance that the people win. Soldiers are what holds a hated leader up.</summary>
        public static double RevoltWins(Rival rival) { return Clamp(.15 + rival.Unrest / 100.0 - .05 * rival.Strength); }

        private void AdvanceUnrest(Rival rival, TickReport report)
        {
            if (rival.Unrest <= 0.0) return;
            bool breaksOut = _rng.NextDouble() < RevoltOdds(rival);
            if (breaksOut || (Testing && rival.Unrest >= 100.0)) Revolt(rival, report);
            else Stir(rival, -UnrestFades);
        }

        private void Revolt(Rival rival, TickReport report)
        {
            bool peopleWin = _rng.NextDouble() < RevoltWins(rival);
            rival.RevoltUntilSol = Sol + RevoltSols;
            if (peopleWin) ReplaceLeaders(rival, report);
            else CrushRevolt(rival, report);
        }

        private void CrushRevolt(Rival rival, TickReport report)
        {
            rival.Strength = Math.Max(1, rival.Strength - 2);
            rival.Unrest = 25.0;
            rival.NextRaidSol = Math.Max(rival.NextRaidSol, Sol) + 25;
            Welcome(2, rival.Name);
            report.AddNews("revolt",
                rival.Name + "에서의 반란은 실패했습니다. 병사 둘을 잃고 두 사람이 당신에게 넘어왔습니다");
        }

        private void ReplaceLeaders(Rival rival, TickReport report)
        {
            rival.Strength = Math.Max(1, rival.Strength - 3);
            rival.Unrest = 0.0;
            rival.Alert = 0.0;
            rival.AtWar = false;
            rival.RaidsSent = 0;
            NewLeader(rival, _rng);
            rival.Relation = Math.Max(30.0, rival.Relation);
            rival.Trading = true;
            rival.Blame = 0.0;
            if (rival.Treaty == Treaty.None) MakePeace(rival);

            foreach (CrewMember captive in LivingCrew.Where(c => HeldBy(c.Id) == rival.Id).ToList()) BringBack(captive);
            report.AddNews("revolt", rival.Name + "의 사람들이 지도자들을 쫓아냈습니다. 새 지도자들은 평화를 원합니다");
        }
    }
}
