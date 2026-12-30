using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Map;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// THANKS (asked for, 2026-12-23: "I keep sending these colonies things and I'm really not getting anything in
    /// return"). Whoever was helped sends something back some sols later. Not every leader does at once, but
    /// nobody takes more than twice without giving.
    /// </summary>
    public sealed partial class MarsColony
    {
        /// <summary>By the time they were helped this often, anybody gives something back.</summary>
        public const int EnoughFavours = 2;

        private const int SoonestThanks = 3, ThanksWithin = 5;
        private const double Thanks = 50.0, ThanksForLives = 60.0, OddsOfATip = .88;
        private const double OddsOfAParty = .15, OddsOfAnAward = .3, OddsOfALuxury = .7, OddsOfSmallKnowledge = .76;
        private const double OddsOfAPerson = .3, OddsOfKnowledge = .6;
        private const int Rarest = 3;

        /// <summary>How likely each character is to send something back. In the order of Character.</summary>
        private static readonly double[] Gratitude = { .6, .9, .95, .85, .35, .95 };

        /// <summary>You helped them. Whether they mean to give something back is up to who they are.</summary>
        private void Remember(Rival rival, bool savedLives)
        {
            rival.Unreturned++;
            bool isGrateful = savedLives || _rng.NextDouble() < Gratitude[(int)rival.Character];
            if (!isGrateful && rival.Unreturned < EnoughFavours) return;
            rival.ThanksForLives |= savedLives;
            if (rival.ThanksSol == 0) rival.ThanksSol = Sol + SoonestThanks + _rng.NextInt(0, ThanksWithin);
        }

        private void AdvanceThanks(Rival rival, TickReport report)
        {
            if (rival.ThanksSol == 0 || Sol < rival.ThanksSol) return;
            bool savedLives = rival.ThanksForLives;
            rival.ThanksSol = 0;
            rival.ThanksForLives = false;
            if (rival.AtWar) return;
            rival.Unreturned = 0;
            report.AddNews("thanks", rival.Name + " " + (savedLives ? RewardForLives(rival) : SmallReward(rival)));
        }

        /// <summary>Somebody to live with you, what they know, or the best bottle they have. And always a medal.</summary>
        private string RewardForLives(Rival rival)
        {
            Awards++;
            Resources.Add(ResourceKind.Materials, ThanksForLives);
            string best = null;
            double roll = _rng.NextDouble();
            if (roll < OddsOfAPerson) best = SendsSomebody(rival);
            else if (roll < OddsOfKnowledge) best = TeachesYou();
            return (best ?? SendALuxury(rival, best: true)) + ", 훈장과 자재 " + ThanksForLives.ToString("F0") + "도 함께";
        }

        private string SmallReward(Rival rival)
        {
            double roll = _rng.NextDouble();
            if (roll < OddsOfAParty) return ThrowAParty(rival);
            if (roll < OddsOfAnAward) return GiveAnAward(rival);
            if (roll < OddsOfALuxury) return SendALuxury(rival, best: false);
            if (roll < OddsOfSmallKnowledge) return TeachesYou() ?? ThrowAParty(rival);
            MapSite secret = Map.Sites.Where(s => s.State == MapSiteState.Hidden).OrderBy(s => s.Ring).FirstOrDefault();
            if (secret != null && roll < OddsOfATip)
            {
                Chart(secret);
                return Plainly(secret.Kind) + "이(가) 어디 있는지 알려줬습니다";
            }
            Resources.Add(ResourceKind.Materials, Thanks);
            return "고맙다며 자재 " + Thanks.ToString("F0") + "을(를) 보냈습니다";
        }

        private static string ThrowAParty(Rival rival)
        {
            Warm(rival, 4.0);
            return "당신 이름으로 파티를 열었습니다";
        }

        private string GiveAnAward(Rival rival)
        {
            Awards++;
            Warm(rival, 4.0);
            return "훈장을 주었습니다: " + Medals[(Awards - 1) % Medals.Length];
        }

        private string SendALuxury(Rival rival, bool best)
        {
            IEnumerable<Luxury> theirs = TheyWouldPartWith(rival);
            Luxury gift = best
                ? theirs.Where(l => l.Rarity == Rarest).OrderBy(_ => _rng.NextDouble()).First()
                : theirs.OrderByDescending(l => _rng.NextDouble() / l.Rarity).First();
            Keep(gift.Id);
            return "선물을 보냈습니다: " + gift.Name;
        }

        private static readonly string[] Medals =
        {
            "콜로니의 친구", "화성의 좋은 이웃", "붉은 별 훈장", "계곡의 마음", "명예 시민",
        };
    }
}
