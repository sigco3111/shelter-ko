using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// Somebody who hates you, and will not be talked round. Some are like that before you ever meet, and if things
    /// stay quiet for long, one of the others turns. Whoever only made friends was never attacked in a whole game
    /// (played, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        private const string Shuns = "당신과 상관하고 싶어 하지 않습니다";
        private const int FirstEnemySol = 48, FirstEnemyInOldGame = 12, SolsOfQuiet = 60, LooksAgain = 25;
        private const double Hatred = -70.0, GrudgeCap = -55.0, WillListen = -45.0;

        /// <summary>How much of their strength it takes before they will listen.</summary>
        public const double EnoughLost = .3;

        /// <summary>The sol somebody turns on you, unless you have a war on your hands by then. Zero for never.</summary>
        public int NextEnemySol { get; internal set; }

        private void ExpectEnemies()
        {
            if (NextEnemySol == 0) NextEnemySol = Sol + (Sol == 0 ? FirstEnemySol : FirstEnemyInOldGame);
        }

        private void AdvanceEnemies(TickReport report)
        {
            // once everybody is beaten or on your side, it is over
            if (NextEnemySol == 0 || Sol < NextEnemySol || MarsIsSettled) return;
            if (_rivals.Any(r => !r.Beaten && r.AtWar))
            {
                NextEnemySol = Sol + LooksAgain;
                return;
            }
            NextEnemySol = Sol + SolsOfQuiet + _rng.NextInt(0, 20);
            Rival enemy = WhoWouldTurn();
            if (enemy == null)
            {
                BringAnEnemy();
                return;
            }
            TurnAgainstYou(enemy);
            report.AddNews("turned", enemy.Name + "이(가) 등을 돌렸습니다. 이 땅을 원하며 거래할 생각이 없습니다");
        }

        /// <summary>Never a friend, and never somebody you have an agreement with.</summary>
        private Rival WhoWouldTurn()
        {
            List<Rival> cool = _rivals
                .Where(r => !r.Beaten && !r.HasAgreement && r.Nature != Nature.Kind && r.Relation < FriendlyFrom && !r.Stood)
                .ToList();
            return cool.Count == 0 ? null : cool[_rng.NextInt(0, cool.Count)];
        }

        /// <summary>Everybody here likes you, so it has to be somebody new.</summary>
        private void BringAnEnemy()
        {
            if (Neighbours >= MostNeighbours || InviteColony() != null) return;
            _strangers.Last().Grudge = true;
        }

        private void TurnAgainstYou(Rival rival)
        {
            rival.Grudge = true;
            rival.Relation = System.Math.Min(rival.Relation, Hatred);
            GoToWar(rival);
        }

        /// <summary>Fighting you has cost them more than they thought. From here on they can be talked to.</summary>
        private void AdvanceGrudge(Rival rival, TickReport report)
        {
            if (!rival.Grudge || rival.Losses < EnoughLost) return;
            rival.Grudge = false;
            rival.Relation = System.Math.Max(WillListen, rival.Relation);
            report.AddNews("talk", rival.Name + "은(는) 충분히 잃었습니다. 아직 증오하지만 이제는 들어줄 것입니다");
        }
    }
}
