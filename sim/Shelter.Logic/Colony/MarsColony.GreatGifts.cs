using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;

namespace Shelter.Logic.Colony
{
    /// <summary>The two biggest things one colony can give another: what it knows, and one of its people (asked for,
    /// 2026-12-23). Both ways.</summary>
    public sealed partial class MarsColony
    {
        private const double KnowledgeWarms = 16.0, PersonWarms = 26.0;

        /// <summary>Fewer than this and nobody can be spared.</summary>
        private const int FewestPeople = 6;

        /// <summary>What you know that they do not.</summary>
        public IEnumerable<Science> CanTeach(Rival rival)
        {
            return _known.Where(science => (rival.Taught & (1 << (int)science)) == 0);
        }

        /// <summary>Null, or why no gift of any size will do now.</summary>
        private string WhyNoGreatGift(Rival rival)
        {
            if (rival == null || rival.Beaten) return "그들은 사라졌습니다";
            if (rival.Grudge) return Shuns;
            if (rival.AtWar) return "전쟁 중입니다";
            return Sol < rival.NextGiftSol ? "방금 받았습니다. " + (rival.NextGiftSol - Sol) + "솔 뒤에 다시" : null;
        }

        public string ShareDiscovery(string rivalId, Science science)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNoGreatGift(rival);
            if (refusal != null) return refusal;
            if (!CanTeach(rival).Contains(science)) return "그들은 이미 알고 있습니다";
            rival.Taught |= 1 << (int)science;
            Warm(rival, KnowledgeWarms);
            RestFromGifts(rival);
            return null;
        }

        /// <summary>Who would go: somebody at home, with the least to lose here. Never security.</summary>
        public CrewMember CanSpare
        {
            get
            {
                if (People.Count() < FewestPeople) return null;
                return People
                    .Where(CanMoveAway)
                    .OrderBy(c => Enumerable.Range(0, Experience.Fields).Sum(field => c.ExperienceIn((Field)field)))
                    .FirstOrDefault();
            }
        }

        public bool CanMoveAway(CrewMember member)
        {
            return !member.IsHumanoid && CanDefend(member) && RoleOf(member) != StandingOrder.Guard;
        }

        public string SendPerson(string rivalId, string crewId = null)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNoGreatGift(rival);
            if (refusal != null) return refusal;
            CrewMember leaving = CanSpare;
            CrewMember picked = string.IsNullOrEmpty(crewId) ? null : CrewById(crewId);
            if (leaving != null && picked != null && CanMoveAway(picked)) leaving = picked;
            if (leaving == null) return "보낼 사람이 없습니다";
            MoveAway(leaving);
            Warm(rival, PersonWarms);
            RestFromGifts(rival);
            return null;
        }

        // ---------------------------------------------------------- what they give ---

        /// <summary>The end of a sentence, or null when they know nothing you do not.</summary>
        private string TeachesYou()
        {
            List<Science> theirs = EveryScience().Where(s => s != Science.Unknown && !_known.Contains(s)).ToList();
            if (theirs.Count == 0) return null;
            Science science = theirs[_rng.NextInt(0, theirs.Count)];
            Learn(science);
            return "이(가) 발견을 공유했습니다: " + ScienceName(science).ToLowerInvariant();
        }

        private string SendsSomebody(Rival rival)
        {
            if (FreeBunks <= Waiting) return null;
            Welcome(1, rival.Name);
            return "이(가) 자기 사람 하나를 보내 함께 살고 일하게 했습니다";
        }
    }
}
