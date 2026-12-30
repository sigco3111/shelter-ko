using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// NOBODY KNOWS YOU ARE HERE YET. The neighbours find you one at a time, the friendly one first. Until then
    /// they cannot trade, talk, rob or attack (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        public const double HelloGift = 30.0;

        private readonly List<Rival> _strangers = new List<Rival>();

        /// <summary>Colonies out there that have not found you.</summary>
        public IReadOnlyList<Rival> Strangers { get { return _strangers; } }

        internal void RestoreStranger(Rival rival) { _strangers.Add(rival); }

        private void ExpectNeighbours(double angle, SeededRandom rng)
        {
            Rival tianlong = new Rival(RivalIds.Tianlong, "Tianlong", angle + 2.2 + rng.NextDouble() * 1.8)
            {
                Strength = 6,
                Relation = 5.0,
                MeetSol = 20 + rng.NextInt(0, 6),
            };
            Rival vostok = new Rival(RivalIds.Vostok, "Vostok", angle) { Relation = -32.0, MeetSol = 32 + rng.NextInt(0, 6) };
            Rival aurora = Aurora(angle);
            aurora.MeetSol = 8 + rng.NextInt(0, 4);
            _strangers.AddRange(new[] { aurora, tianlong, vostok });
        }

        private void AdvanceFirstContact(TickReport report)
        {
            foreach (Rival rival in _strangers.Where(r => r.MeetSol <= Sol).ToList())
            {
                _strangers.Remove(rival);
                _rivals.Add(rival);
                if (rival.Grudge) TurnAgainstYou(rival);
                report.AddNews("hello", Greeting(rival));
            }
        }

        private string Greeting(Rival rival)
        {
            if (rival.Grudge) return rival.Name + (rival.Lands ? "이(가) 착륙했습니다" : "이(가) 당신을 찾아냈습니다") + ". 이미 당신을 증오하며 거래할 생각이 없습니다";
            if (rival.Lands) return LandingNews(rival);
            if (rival.Relation < 0.0) return rival.Name + "이(가) 당신을 찾아냈습니다. 이 땅은 자기들 것이라고 합니다";
            if (rival.Nature != Nature.Kind) return rival.Name + "이(가) 당신을 찾아냈습니다. 당신이 무엇을 하는지 지켜보려 합니다";
            double fitted = HelloGift - Resources.Add(ResourceKind.Materials, HelloGift);
            return fitted >= 1.0
                ? rival.Name + "이(가) 인사를 하며 자재 " + fitted.ToString("F0") + "을(를) 선물로 보냈습니다"
                : rival.Name + "이(가) 인사를 합니다";
        }

        /// <summary>For test mode: everybody who is here finds you now.</summary>
        internal void MeetEverybody()
        {
            foreach (Rival rival in _strangers.Where(r => !r.Lands)) rival.MeetSol = Sol;
            AdvanceFirstContact(new TickReport());
        }
    }
}
