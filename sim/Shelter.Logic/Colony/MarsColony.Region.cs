using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Map;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// THE REGION. Three to eight colonies share this part of Mars, a different number every game, and two more land
    /// partway through. All of them want the same ground (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        private const int MostExtraColonies = 5, ShipsLater = 2;
        private const int FirstExtraMeets = 44, SolsBetweenMeetings = 12;
        private const int FirstLanding = 90, SolsBetweenLandings = 40, SoonestLanding = 15;
        private const int FewestSolsBetweenClaims = 24, UsualColonies = 3;

        /// <summary>
        /// Settles the rest of the region. A save from before there were more than three colonies only gets the
        /// two that land later.
        /// </summary>
        public void SettleRegion(SeededRandom rng)
        {
            Populate(rng);
            ElectLeaders(rng);
            StockCellars(rng);
        }

        private void Populate(SeededRandom rng)
        {
            if (_rivals.Concat(_strangers).Any(r => ColonyRoster.Others.Any(p => p.Id == r.Id))) return;
            List<ColonyProfile> waiting = ColonyRoster.Others.OrderBy(_ => rng.NextDouble()).ToList();
            int here = Sol == 0 ? rng.NextInt(0, MostExtraColonies + 1) : 0;
            int meetSol = FirstExtraMeets;
            foreach (ColonyProfile profile in waiting.Take(here))
            {
                Settle(profile, meetSol + rng.NextInt(0, 6), lands: false);
                meetSol += SolsBetweenMeetings;
            }
            int landingSol = Math.Max(Math.Max(FirstLanding, meetSol + SoonestLanding), Sol + SoonestLanding);
            foreach (ColonyProfile profile in waiting.Skip(here).Take(ShipsLater))
            {
                Settle(profile, landingSol + rng.NextInt(0, 12), lands: true);
                landingSol += SolsBetweenLandings;
            }
        }

        public const int MostNeighbours = 10;
        private const int SolsUntilInvitedLand = 2;

        /// <summary>Colonies on this map that still stand, and ships on their way.</summary>
        public int Neighbours { get { return _rivals.Count(r => !r.Beaten) + _strangers.Count; } }

        /// <summary>One more colony for a game that is under way (asked for, 2026-12-23). Null, or why not.</summary>
        public string InviteColony()
        {
            if (Neighbours >= MostNeighbours) return "이 근처에는 더 세울 콜로니 자리가 없습니다";
            List<ColonyProfile> unused = ColonyRoster.Others.Concat(ColonyRoster.Latecomers)
                .Where(p => _rivals.Concat(_strangers).All(r => r.Id != p.Id))
                .ToList();
            if (unused.Count == 0) return "세울 만한 곳에는 이미 모두 착륙했습니다";
            Settle(unused[_rng.NextInt(0, unused.Count)], Sol + SolsUntilInvitedLand, lands: true);
            ElectLeaders(_rng);
            StockCellars(_rng);
            return null;
        }

        private void Settle(ColonyProfile profile, int meetSol, bool lands)
        {
            double angle = WidestGap();
            _strangers.Add(new Rival(profile.Id, profile.Name, angle)
            {
                Strength = lands ? Math.Min(2, profile.Strength) : profile.Strength,
                Relation = profile.Relation,
                MeetSol = meetSol,
                Lands = lands,
                Grudge = profile.Hates,
                // further out to the north and south only: a phone held upright has no room at the sides
                Distance = Math.Abs(Math.Sin(angle)) > .7 ? Rival.Far : Rival.Near,
            });
        }

        /// <summary>The direction furthest from every colony there is.</summary>
        private double WidestGap()
        {
            List<double> taken = _rivals.Concat(_strangers).Select(r => Wrap(r.Angle)).OrderBy(a => a).ToList();
            double widest = -1.0, middle = 0.0;
            for (int i = 0; i < taken.Count; i++)
            {
                double next = i + 1 < taken.Count ? taken[i + 1] : taken[0] + FullCircle;
                if (next - taken[i] <= widest) continue;
                widest = next - taken[i];
                middle = Wrap(taken[i] + widest / 2.0);
            }
            return middle;
        }

        private static double Wrap(double angle) { return (angle % FullCircle + FullCircle) % FullCircle; }

        // ------------------------------------------------ wanting the same ground ---

        /// <summary>The more of them there are, the faster the good ground goes.</summary>
        private int SolsBetweenClaims
        {
            get
            {
                int colonies = Math.Max(UsualColonies, _rivals.Count(r => !r.Beaten));
                return Math.Max(Math.Min(FewestSolsBetweenClaims, RivalClaimIntervalSols),
                    RivalClaimIntervalSols * UsualColonies / colonies);
            }
        }

        /// <summary>Whoever lives nearest to a place gets there first.</summary>
        private Rival NearestTo(MapSite site, Func<Rival, bool> isWilling = null)
        {
            double x = site?.X ?? 0.0, y = site?.Y ?? 0.0;
            return _rivals
                .Where(r => !r.Beaten && (isWilling == null || isWilling(r)))
                .OrderBy(r => Distance(Math.Cos(r.Angle) * r.Distance, Math.Sin(r.Angle) * r.Distance, x, y))
                .FirstOrDefault();
        }

        /// <summary>Friends and trading partners leave your mines and your teams alone.</summary>
        private static bool WouldRob(Rival rival) { return !rival.HasAgreement && rival.Relation < FriendlyFrom; }

        private const double FriendlyFrom = 15.0;

        // ------------------------------------------------------------- landings ---

        private static string LandingNews(Rival rival)
        {
            switch (rival.Nature)
            {
                case Nature.Proud: return rival.Name + " has landed. They want room, and may take yours";
                case Nature.Kind: return rival.Name + " has landed. They are few, and glad of a neighbour";
                default: return rival.Name + " has landed. They came to do business";
            }
        }

        /// <summary>For test mode: the next ship comes down now.</summary>
        private string CheatLanding()
        {
            Rival next = _strangers.Where(r => r.Lands).OrderBy(r => r.MeetSol).FirstOrDefault();
            if (next == null) return null;
            next.MeetSol = Sol + 1;
            return next.Name + " lands next sol";
        }
    }
}
