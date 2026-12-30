using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Outposts;
using Shelter.Logic.Map;
using Shelter.Logic.Presentation;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// THE CITY (asked for, 2026-12-23): several colonies pay for it, and it gives the late game something to do that
    /// is not another raid. It runs itself. Not paying for it makes it shabby, never a ruin.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const int FirstCitySol = 90, PartnersNeeded = 2;
        public const double CityMaterials = 400.0, CityStone = 100.0;
        private const int SolsToFound = 20;
        private const double NextDoor = .5, Halfway = .64, RoomAround = .16, WarmEnough = 15.0;
        private const double UpkeepMaterials = 6.0, UpkeepPower = 4.0;
        private const double LandingFees = 5.0, HalfwayDraws = 1.25;
        private const double FirstPeople = 24.0, PeoplePerPlace = 60.0, MovesInPerSol = .05;
        private const double NeglectPerSol = .07, RepairPerSol = .04, ShabbyBelow = .5;
        private const double TrackPerDistance = 140.0, FirstCredits = 100.0;

        /// <summary>How much further out to look when there is no room where it was wanted.</summary>
        private static readonly double[] CitySearch = { 0.0, .04, .08, .12 };

        private static readonly double[] CityShares = { .25, .5, .75 };

        private static readonly string[] CityNames =
        {
            "포트 로웰", "레드워터", "뉴 타르시스", "랜턴", "파 하버", "브래드버리", "러스트 헤이븐", "롱섀도",
        };

        /// <summary>The city you founded, or null. It is on the map from the first sol of building.</summary>
        public City City { get; internal set; }

        /// <summary>What cities use for money. Yours as the founder. It cannot be bought or cashed out.</summary>
        public double Credits { get; internal set; }

        public bool IsCityOpen { get { return City != null && Sol >= City.OpenSol; } }

        public bool CityHas(string place) { return IsCityOpen && City.Places.Contains(place); }

        // ------------------------------------------------------------ founding it ---

        /// <summary>Colonies that would pay for a city with you.</summary>
        public IEnumerable<Rival> CityFriends
        {
            get { return _rivals.Where(r => r.Trading && !r.Beaten && !r.AtWar && !r.Grudge); }
        }

        /// <summary>Null, or why no city can be founded yet.</summary>
        public string WhyNoCity()
        {
            if (City != null) return "이미 하나 있습니다";
            int friends = CityFriends.Count();
            if (friends < PartnersNeeded)
                return friends == 0 ? "교역하는 콜로니 두 곳이 필요합니다" : "교역하는 콜로니가 한 곳 더 필요합니다";
            return Sol < FirstCitySol && !Testing ? "솔 " + FirstCitySol + " 전에는 아무도 시간이 없습니다" : null;
        }

        /// <summary>Where it could stand: next door, or halfway to the others. Clear of everything else on the map.</summary>
        public (double Angle, double Distance) CitySpot(bool isHalfway)
        {
            double wanted = isHalfway ? Halfway : NextDoor, x = 0.0, y = 0.0;
            foreach (Rival friend in CityFriends)
            {
                x += Math.Cos(friend.Angle);
                y += Math.Sin(friend.Angle);
            }
            double towards = Math.Atan2(y, x), mostRoom = -1.0;
            (double Angle, double Distance) best = (towards, wanted);
            foreach (double further in CitySearch)
                for (int i = 0; i < 48; i++)
                {
                    double angle = towards + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * .13, distance = wanted + further;
                    double room = RoomAt(Math.Cos(angle) * distance, Math.Sin(angle) * distance);
                    if (room >= RoomAround) return (angle, distance);
                    if (room <= mostRoom) continue;
                    mostRoom = room;
                    best = (angle, distance);
                }
            return best;
        }

        private double RoomAt(double x, double y)
        {
            int outermost = MapPresenter.OutermostRing(Map);
            IEnumerable<double> sites = Map.Sites.Where(s => s.IsKnown)
                .Select(s => s.Kind == MapSiteKind.BaseSpot
                    ? Distance(x, y, s.X / 100.0, s.Y / 100.0)
                    : Distance(x, y, MapPresenter.RingX(s, outermost), MapPresenter.RingY(s, outermost)));
            IEnumerable<double> others = _rivals.Select(r => (r.Angle, r.Distance)).Concat(Gangs.Select(g => (g.Angle, g.Distance)))
                .Select(p => Distance(x, y, Math.Cos(p.Angle) * p.Distance, Math.Sin(p.Angle) * p.Distance));
            return sites.Concat(others).DefaultIfEmpty(1.0).Min();
        }

        /// <summary>Who would pay how much when you take that share. Whoever likes you takes twice the part of the rest.</summary>
        public List<CityPartner> PartnersFor(double share)
        {
            List<Rival> friends = CityFriends.ToList();
            double parts = friends.Sum(PartOf);
            return friends.Select(r => new CityPartner { RivalId = r.Id, Share = (1.0 - share) * PartOf(r) / parts }).ToList();
        }

        private static double PartOf(Rival rival) { return rival.Relation >= WarmEnough ? 2.0 : 1.0; }

        public string FoundCity(bool isHalfway, double share)
        {
            string refusal = WhyNoCity();
            if (refusal != null) return refusal;
            if (!CityShares.Contains(share)) return "4분의 1, 절반, 4분의 3 중에서 고르세요";
            double materials = CityMaterials * share, stone = CityStone * share;
            if (!Affords(materials)) return "자재가 " + materials.ToString("F0") + " 필요합니다";
            if (!HasStone(stone)) return "석재가 " + stone.ToString("F0") + " 필요합니다. 채석장에서 얻습니다";

            Resources.Consume(ResourceKind.Materials, materials);
            Resources.Consume(ResourceKind.Stone, stone);
            (double angle, double distance) = CitySpot(isHalfway);
            City = new City
            {
                Name = CityNames[_rng.NextInt(0, CityNames.Length)],
                Angle = angle, Distance = distance, IsHalfway = isHalfway,
                Share = share, Partners = PartnersFor(share),
                FoundedSol = Sol, OpenSol = Sol + (Testing ? 1 : SolsToFound),
                People = FirstPeople,
            };
            return null;
        }

        // ------------------------------------------------------------ putting things up ---

        public IEnumerable<CityPlace> CityOffers
        {
            get
            {
                return City == null
                    ? Enumerable.Empty<CityPlace>()
                    : CityPlace.All.Where(p => !City.Places.Contains(p.Name) && p.Name != City.Work);
            }
        }

        /// <summary>For all owners together.</summary>
        public double CityCostOf(CityPlace place)
        {
            double track = place.Name == CityPlace.Rail ? TrackPerDistance * City.Distance : 0.0;
            return Math.Round((place.Materials + track) / 10.0) * 10.0;
        }

        /// <summary>Your part of it.</summary>
        public double YourCityCost(CityPlace place) { return Math.Ceiling(CityCostOf(place) * City.Share); }

        public string WhyNotBuildInCity(CityPlace place)
        {
            if (!IsCityOpen) return "첫 돔이 아직 준비되지 않았습니다";
            if (City.Work != null) return "아직 짓고 있는 것이 있습니다";
            double cost = YourCityCost(place);
            return Affords(cost) ? null : "자재가 " + cost.ToString("F0") + " 필요합니다";
        }

        public string BuildInCity(string name)
        {
            CityPlace place = CityOffers.FirstOrDefault(p => p.Name == name);
            if (place == null) return "이미 그곳에 서 있습니다";
            string refusal = WhyNotBuildInCity(place);
            if (refusal != null) return refusal;
            Resources.Consume(ResourceKind.Materials, YourCityCost(place));
            City.Work = name;
            City.WorkStartSol = Sol;
            City.WorkDueSol = Sol + (Testing ? 1 : place.Sols);
            return null;
        }

        // ------------------------------------------------------------ every sol ---

        private void AdvanceCity(TickReport report)
        {
            AdvanceClunkers(report);
            if (City == null) return;
            PassOnShares();
            if (Sol == City.OpenSol) OpenCity(report);
            if (!IsCityOpen) return;
            FinishCityWork(report);
            PayUpkeep(report);
            LetPeopleMoveIn();
            City.Earned = CityIncome;
            Credits += City.Earned;
            AdvanceMarket();
            AdvanceYard();
            AdvanceBar(report);
        }

        private void OpenCity(TickReport report)
        {
            Credits += FirstCredits;
            report.AddNews("city", City.Name + "이(가) 문을 열었고 첫 사람들이 들어왔습니다");
        }

        /// <summary>A colony that is gone leaves its part to whoever took it over, or to the others.</summary>
        private void PassOnShares()
        {
            foreach (CityPartner gone in City.Partners.Where(p => RivalById(p.RivalId)?.Beaten != false).ToList())
            {
                City.Partners.Remove(gone);
                bool isYours = OutpostById(gone.RivalId) != null || _outposts.Any(o => o.SiteId == gone.RivalId);
                if (isYours || City.Partners.Count == 0) City.Share = Math.Min(1.0, City.Share + gone.Share);
                else foreach (CityPartner left in City.Partners) left.Share += gone.Share / City.Partners.Count;
            }
        }

        private void FinishCityWork(TickReport report)
        {
            if (City.Work == null || Sol < City.WorkDueSol) return;
            City.Places.Add(City.Work);
            string what = City.Work == CityPlace.Rail ? City.Name + "행 기차가 다닙니다" : City.Name + "의 " + City.Work + "이(가) 문을 열었습니다";
            report.AddNews("city", what);
            City.Work = null;
        }

        private void PayUpkeep(TickReport report)
        {
            double materials = UpkeepMaterials * City.Share, power = UpkeepPower * City.Share;
            bool isPaid = Affords(materials) && Resources.Has(ResourceKind.Power, power);
            if (isPaid)
            {
                Draw(ResourceKind.Materials, materials, report);
                Draw(ResourceKind.Power, power, report);
            }
            City.Shape = Math.Max(.1, Math.Min(1.0, City.Shape + (isPaid ? RepairPerSol : -NeglectPerSol * (.5 + City.Share))));
            if (City.Shape < ShabbyBelow && !City.IsRunDown)
                report.AddNews("city", City.Name + "의 불이 꺼져 갑니다. 자재와 전력이 모자랍니다");
            City.IsRunDown = City.Shape < ShabbyBelow;
        }

        /// <summary>What it could hold with what stands there now.</summary>
        private double CityRoom { get { return 40.0 + PeoplePerPlace * City.Places.Count; } }

        private void LetPeopleMoveIn()
        {
            City.People += (CityRoom * City.Shape - City.People) * MovesInPerSol;
        }

        /// <summary>Credits a sol for you.</summary>
        public double CityIncome
        {
            get
            {
                if (!IsCityOpen) return 0.0;
                double crowd = Math.Min(1.0, City.People / CityRoom) * (City.IsHalfway ? HalfwayDraws : 1.0);
                double places = CityPlace.All.Where(p => City.Places.Contains(p.Name)).Sum(p => p.Earns);
                return Math.Round((LandingFees + places) * crowd * City.Shape * City.Share, 1);
            }
        }

        public double CityUpkeepMaterials { get { return UpkeepMaterials * City.Share; } }
        public double CityUpkeepPower { get { return UpkeepPower * City.Share; } }

        private bool PayCredits(double amount)
        {
            if (Credits < amount && !Testing) return false;
            Credits = Math.Max(0.0, Credits - amount);
            return true;
        }

        private string CheatCity()
        {
            foreach (Rival rival in _rivals.Where(r => !r.Beaten).OrderByDescending(r => r.Relation).Take(PartnersNeeded))
            {
                rival.Trading = true;
                rival.AtWar = rival.Grudge = false;
                rival.MeetSol = 0;
                rival.Relation = Math.Max(20.0, rival.Relation);
            }
            if (City == null && FoundCity(true, .5) is { } refusal) return refusal;
            City.OpenSol = Math.Min(City.OpenSol, Sol);
            City.Work = null;
            City.Places = CityPlace.All.Select(p => p.Name).ToList();
            City.People = 180.0;
            City.NextWaresSol = City.NextYardSol = City.NextRecruitSol = 0;
            Credits += 1000.0;
            AdvanceMarket();
            AdvanceYard();
            FindRecruit();
            return City.Name + "이(가) 문을 열었고, 크레딧도 있습니다";
        }
    }
}
