using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// WHAT OUTLAWS OWN. The better known they are, the more there is to take from them: money, gold, a robot and guns
    /// of which there is only one (asked for, 2026-12-23). A gun can be carried, shown, sold or given away.
    /// </summary>
    public sealed partial class MarsColony
    {
        private const int Robber = 1, GangLeader = 2, Legend = 3;
        private const double StaysHidden = .35, PerRarity = .3;
        private const int JobsForAName = 3;

        /// <summary>By rank: what it takes, and what they have put aside by then, in materials.</summary>
        private static readonly int[] FameFor = { 0, 4, 7, 11 };
        private static readonly double[] PutAside = { 10.0, 25.0, 50.0, 100.0 };

        private readonly List<string> _hiddenGoods = new List<string>();

        /// <summary>What dead outlaws told nobody about. Somebody on a trip may come across it.</summary>
        internal IReadOnlyList<string> HiddenGoods { get { return _hiddenGoods; } }

        internal void RestoreHidden(IEnumerable<string> goods) { _hiddenGoods.AddRange(goods ?? Enumerable.Empty<string>()); }

        // ------------------------------------------------------- getting a name ---

        private static int RankOf(Gang gang)
        {
            int fame = gang.Men + gang.Skill + gang.Jobs / JobsForAName;
            return Enumerable.Range(0, FameFor.Length).Last(rank => fame >= FameFor[rank]);
        }

        /// <summary>Each step up buys them something. Nobody ever forgets who they were, so there are no steps down.</summary>
        private void MakeAName(Gang gang)
        {
            while (gang.Rank < RankOf(gang))
            {
                gang.Rank++;
                gang.Loot += PutAside[gang.Rank];
                gang.HasRobot |= gang.Rank == GangLeader;
                Acquire(gang, NextGun(gang.Rank));
                if (gang.Rank >= Robber) Acquire(gang, NextJewel(gang.Rank));
            }
        }

        private static void Acquire(Gang gang, Luxury thing)
        {
            if (thing != null) gang.Goods.Add(thing.Id);
        }

        /// <summary>One nobody has had yet: as good as their name, or else whatever is left.</summary>
        private Luxury NextGun(int rank)
        {
            string home = rank == Legend ? TreasureCatalog.Legends : TreasureCatalog.Outlaws;
            List<Luxury> left = TreasureCatalog.Guns
                .Where(gun => (gun.Home == home || gun.Home == TreasureCatalog.Outlaws) && !_everOwned.Contains(gun.Id) && !IsOutThere(gun))
                .ToList();
            return left.OrderBy(gun => gun.Home == home ? 0 : 1)
                .ThenBy(gun => Math.Abs(gun.Rarity - 1 - rank))
                .ThenBy(_ => _rng.NextDouble())
                .FirstOrDefault();
        }

        private Luxury NextJewel(int rank)
        {
            return TreasureCatalog.Jewellery
                .Where(jewel => jewel.Rarity <= rank && !IsOutThere(jewel))
                .OrderByDescending(jewel => jewel.Rarity * _rng.NextDouble())
                .FirstOrDefault();
        }

        private bool IsOutThere(Luxury thing)
        {
            return _hiddenGoods.Concat(Gangs.SelectMany(g => g.Goods)).Any(item => IdOf(item) == thing.Id);
        }

        // -------------------------------------------------------- taking it home ---

        /// <summary>Everything they had, unless they died without saying where it is. Returns what to tell the player.</summary>
        private string CollectHaul(Gang gang, double reward, bool isAlive)
        {
            bool paysCredits = IsCityOpen; // where people know what a credit is, a reward is paid in them
            if (paysCredits) Credits += reward;
            double materials = Math.Floor(gang.Loot) + (paysCredits ? 0.0 : reward);
            materials -= Math.Floor(Resources.Add(ResourceKind.Materials, materials));
            gang.Loot = 0.0;

            List<string> brought = new List<string>();
            foreach (string item in gang.Goods)
            {
                bool isHidden = !isAlive && brought.Count > 0 && _rng.NextDouble() < StaysHidden;
                string named = NamedAfter(gang, item);
                if (isHidden) _hiddenGoods.Add(named);
                else
                {
                    Keep(named);
                    brought.Add(LuxuryOf(named).Name);
                }
            }
            gang.Goods.Clear();
            if (gang.HasRobot) brought.Add(TakeInRobot(gang));
            gang.HasRobot = false;
            if (materials > 0.0) brought.Add("자재 " + materials.ToString("F0"));
            if (paysCredits && reward > 0.0) brought.Add("상금 크레딧 " + reward.ToString("F0"));
            return brought.Count == 0 ? "" : " 그들이 가진 것: " + string.Join(", ", brought);
        }

        /// <summary>People pay more for a gun that somebody famous carried.</summary>
        private static string NamedAfter(Gang gang, string item)
        {
            bool isFamous = gang.Rank >= GangLeader && LuxuryOf(item).Kind == LuxuryKind.Guns && LastOwnerOf(item) == null;
            return isFamous ? item + OnceOwnedBy + gang.Leader : item;
        }

        /// <summary>It works for you now, if there is a charger for it. Otherwise it is worth its parts.</summary>
        private string TakeInRobot(Gang gang)
        {
            if (Humanoids.Count() + HumanoidsBeingBuilt >= ChargingSpots)
            {
                RobotParts++;
                return "로봇 부품 한 세트";
            }
            int number = 1 + _crew.Count;
            while (CrewById("h" + number) != null) number++;
            CrewMember robot = AddHumanoid("h" + number);
            robot.From = gang.Name;
            robot.Weapon = 1;
            robot.Learn(Field.Combat, Experience.NeededFor(2));
            return robot.Name + "이라는 로봇";
        }

        // ------------------------------------------------------------ carrying it ---

        /// <summary>Barracks gear counts from 0 to 3. A gun from the collection is a little better than what they had.</summary>
        internal static double FirepowerOf(CrewMember member)
        {
            Luxury gun = member.Gun == null ? null : LuxuryOf(member.Gun);
            return gun == null ? member.Weapon : Math.Max(1, member.Weapon) + gun.Rarity * PerRarity;
        }

        /// <summary>Null, or why not. What they carried before goes back on the wall.</summary>
        public string GiveGun(string crewId, string item)
        {
            CrewMember member = CrewById(crewId);
            if (member == null || member.Status == CrewStatus.Dead) return "그들은 여기 없습니다";
            if (RoleOf(member) != StandingOrder.Guard) return "보안 인원만 지닐 수 있습니다";
            if (IsAway(member)) return "자리를 비웠습니다";
            if (LuxuryOf(item)?.Kind != LuxuryKind.Guns) return "총이 아닙니다";
            if (!_luxuries.Remove(item)) return "가지고 있지 않습니다";
            TakeGun(crewId);
            member.Gun = item;
            return null;
        }

        public string TakeGun(string crewId)
        {
            CrewMember member = CrewById(crewId);
            if (member?.Gun == null) return "그들은 당신 것을 지니고 있지 않습니다";
            Keep(member.Gun);
            member.Gun = null;
            return null;
        }

        /// <summary>From people who died, and people who changed jobs.</summary>
        private void BringGunsHome()
        {
            foreach (CrewMember member in _crew.Where(c => c.Gun != null))
            {
                bool isCaptive = HeldBy(member.Id) != null;
                if (member.Status == CrewStatus.Dead || (!isCaptive && RoleOf(member) != StandingOrder.Guard)) TakeGun(member.Id);
            }
        }

        /// <summary>For test mode.</summary>
        private string CheatGuns()
        {
            foreach (Luxury gun in TreasureCatalog.Guns.Concat(TreasureCatalog.Jewellery).Where(g => !_everOwned.Contains(g.Id)).Take(10).ToList())
                Keep(gun.Id);
            return "소장품이 열 가지 늘었습니다";
        }
    }
}
