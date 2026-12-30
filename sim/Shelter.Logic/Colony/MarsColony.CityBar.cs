using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>The bar: rumours, people who want work, and the card table.</summary>
    public sealed partial class MarsColony
    {
        public const double RumourPrice = 15.0, TableLimit = 600.0;
        public static readonly IReadOnlyList<double> Bets = new[] { 10.0, 20.0, 50.0, 100.0 };
        private const int SolsBetweenRumours = 4, SolsBetweenRecruits = 14, RumourLastsSols = 12, RoundsToOverhear = 3;
        private const double RecruitPrice = 60.0, PerLevel = 45.0, SeatIsTaken = .55;

        private static readonly (string Kind, string Name)[] Regulars =
        {
            ("miner", "더치"), ("hunter", "칼라"), ("miner", "빅 안셀름"), ("hunter", "밴스"), ("miner", "필라"), ("hunter", "Juno"),
        };

        /// <summary>The table you sit at, or null. It is not saved: a hand never lasts longer than a visit.</summary>
        public Blackjack Table { get; private set; }

        private void AdvanceBar(TickReport report)
        {
            Table = null;
            if (!CityHas(CityPlace.Bar) || Sol < City.NextRecruitSol) return;
            FindRecruit();
        }

        private void FindRecruit()
        {
            City.NextRecruitSol = Sol + SolsBetweenRecruits;
            int level = 2 + (_rng.NextDouble() < .4 ? 1 : 0);
            City.Recruit = new CityRecruit
            {
                Name = UnusedName(), Field = _rng.NextInt(0, Experience.Fields), Level = level, Price = RecruitPrice + PerLevel * level,
            };
        }

        public string WhyNotHire()
        {
            if (!CityHas(CityPlace.Bar)) return "아직 술집이 없습니다";
            if (City.Recruit == null) return "일자리를 찾는 사람이 없습니다";
            if (FreeBunks <= Waiting) return "기지에 빈 침상이 필요합니다";
            return Credits >= City.Recruit.Price || Testing ? null : "크레딧이 " + City.Recruit.Price.ToString("F0") + " 필요합니다";
        }

        public string Hire()
        {
            string refusal = WhyNotHire();
            if (refusal != null) return refusal;
            CityRecruit recruit = City.Recruit;
            PayCredits(recruit.Price);
            City.Recruit = null;
            string name = LivingCrew.Any(c => c.Name == recruit.Name) ? UnusedName() : recruit.Name;
            _arrivals++;
            CrewMember newcomer = new CrewMember("a" + _arrivals, name, 3) { From = City.Name };
            newcomer.Learn((Field)recruit.Field, Experience.NeededFor(recruit.Level));
            AddCrew(newcomer);
            PutIdleHandsToWork();
            return null;
        }

        // --------------------------------------------------------------- rumours ---

        public string WhyNoRumour()
        {
            if (!CityHas(CityPlace.Bar)) return "아직 술집이 없습니다";
            if (Sol < City.NextRumourSol) return "새 소식이 없습니다. " + (City.NextRumourSol - Sol) + "솔 뒤에 다시 오세요";
            return Credits >= RumourPrice || Testing ? null : "크레딧이 " + RumourPrice.ToString("F0") + " 필요합니다";
        }

        /// <summary>A round of drinks, and somebody talks. What you heard is in City.Heard. It is always true.</summary>
        public string BuyRumour()
        {
            string refusal = WhyNoRumour();
            if (refusal != null) return refusal;
            PayCredits(RumourPrice);
            City.NextRumourSol = Sol + SolsBetweenRumours;
            City.Heard = Overhear();
            return null;
        }

        private string Overhear()
        {
            Gang hidden = Gangs.Where(g => !g.IsKnown).OrderByDescending(g => g.Reward + g.CostYou).FirstOrDefault();
            if (hidden != null) return TellWhere(hidden);
            Rival enemy = _rivals.Where(r => r.AtWar && !r.Beaten && !IsWatching(r)).OrderBy(r => r.NextRaidSol).FirstOrDefault();
            if (enemy != null)
            {
                enemy.KnownUntilSol = Sol + RumourLastsSols;
                return "운전수가 " + enemy.Name + "의 동향을 알려줬습니다. 다음 습격을 미리 보게 됩니다";
            }
            Rival unhappy = _rivals.Where(r => !r.Beaten && Sol >= r.MeetSol).OrderBy(r => r.Stores).FirstOrDefault();
            if (unhappy == null) return "모두 먼지에 대해 불평했습니다. 새로 알게 된 것은 없습니다";
            return unhappy.Stores < 40.0
                ? unhappy.Name + "이(가) 모든 것이 부족합니다. 지금 선물이 큰 의미가 있을 것입니다"
                : "모두 조용합니다. 가장 가난한 " + unhappy.Name + "도 넉넉히 가지고 있습니다";
        }

        private static string TellWhere(Gang gang)
        {
            gang.IsKnown = true;
            return "누군가 " + gang.Called() + "에게 보급품을 팔았습니다. 이제 그들의 야영지가 지도에 있습니다";
        }

        // ------------------------------------------------------------ the card table ---

        /// <summary>You never know who is there.</summary>
        public string SitDown()
        {
            if (!CityHas(CityPlace.Bar)) return "아직 술집이 없습니다";
            Table = new Blackjack(new SeededRandom(_rng.NextInt(1, int.MaxValue)), Stake, won => Credits += won, WhoIsThere());
            return null;
        }

        private List<TableGuest> WhoIsThere()
        {
            List<TableGuest> about = Regulars.Select(r => new TableGuest { Kind = r.Kind, Name = r.Name }).ToList();
            about.AddRange(CityFriends.Select(r => new TableGuest { Kind = "leader", Name = r.Name, Id = r.Id }));
            about.AddRange(Gangs.Select(g => new TableGuest { Kind = "outlaw", Name = g.Leader, Id = g.Id }));
            return about.OrderBy(_ => _rng.NextDouble()).Take(3).Where(_ => _rng.NextDouble() < SeatIsTaken).ToList();
        }

        /// <summary>What you can still put on the table this sol. Nobody loses a colony here.</summary>
        public double LeftToStake { get { return TableLimit - (City.StakedSol == Sol ? City.Staked : 0.0); } }

        private bool Stake(double amount)
        {
            if (amount > LeftToStake || Credits < amount) return false;
            City.Staked = TableLimit - LeftToStake + amount;
            City.StakedSol = Sol;
            Credits -= amount;
            return true;
        }

        public string DealCards(double bet)
        {
            if (Table == null) return "먼저 앉으세요";
            if (!Bets.Contains(bet)) return "그런 금액은 받지 않습니다";
            if (bet > LeftToStake) return "오늘 밤은 여기까지입니다";
            string refusal = Table.Deal(bet);
            if (refusal == null) ListenAtTheTable();
            return refusal;
        }

        public string PlayCards(string move)
        {
            if (Table == null) return "먼저 앉으세요";
            return move switch
            {
                "hit" => Table.Hit(),
                "stand" => Table.Stand(),
                "double" => Table.Double(),
                "split" => Table.Split(),
                "insure" => Table.Insure(true),
                "decline" => Table.Insure(false),
                _ => "그 수를 아는 사람이 없습니다",
            };
        }

        /// <summary>An outlaw who stays for a few rounds lets something slip.</summary>
        private void ListenAtTheTable()
        {
            if (Table.Rounds != RoundsToOverhear) return;
            Gang careless = Table.Guests.Where(g => g.Kind == "outlaw").Select(g => GangById(g.Id)).FirstOrDefault(g => g != null && !g.IsKnown);
            if (careless == null) return;
            careless.IsKnown = true;
            City.Heard = careless.Leader + "은(는) 카드를 쥐면 말이 많습니다. 이제 그들의 야영지가 지도에 있습니다";
        }
    }
}
