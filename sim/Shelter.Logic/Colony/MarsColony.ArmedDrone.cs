using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// WEAPONS on the drones. Whoever has weapons has them on the drones too, a gun and missiles, ready at take-off
    /// (asked for, 2026-12-23). The screen knows what stood where a shot came down; what that means is decided here.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const int MissilesPerFlight = 4;

        /// <summary>How long they wait for a second attack from the air.</summary>
        public const int SolsReady = 20;

        private const int FewestBesiegers = 3, MostBesiegers = 6, OneInTheOpenOf = 4, StrengthForShield = 6;
        private const double MissileBattery = 5.0, GunBattery = .5, StrikeRange = .3, NerveLost = .5;
        private const double TrustPerBuilding = -20.0, TrustPerDefender = -8.0, FireFromEachBesieger = .02,
            FireFromSoldiers = .1, FireFromTurret = .22;

        /// <summary>From before weapons went on by themselves: these drones were paid for.</summary>
        internal bool PaidForDroneArms { get; set; }

        /// <summary>Every drone of ours carries a gun and missiles: as soon as there is a weapon anywhere in the colony.</summary>
        public bool DronesArmed
        {
            get
            {
                return PaidForDroneArms || WeaponTier > 0 || WorkingModules(ModuleType.Turret).Any()
                    || Crew.Any(c => c.Weapon > 0 && c.Status != CrewStatus.Dead);
            }
        }

        /// <summary>How many are attacking a friend right now.</summary>
        public int BesiegersOf(Rival friend)
        {
            Rival foe = AttackerOf(friend);
            if (foe == null) return 0;
            int all = Math.Max(FewestBesiegers, Math.Min(MostBesiegers, foe.Strength));
            return Math.Max(1, all - friend.BesiegersDown);
        }

        /// <summary>
        /// A shot came down near a colony, or near nobody: on so many attackers and people of theirs, and perhaps on a building.
        /// A missile is gone whatever it hits.
        /// </summary>
        public List<News> Strike(string colonyId, int attackers, int defenders, string building, bool isMissile = true)
        {
            List<News> news = new List<News>();
            if (!DronesArmed || Flying == null || Flying.Down || (isMissile && Flying.Missiles <= 0)) return news;
            if (isMissile) Flying.Missiles--;
            Flying.Battery -= isMissile ? MissileBattery : GunBattery;

            Rival colony = RivalById(colonyId);
            if (colony == null || colony.Beaten || DistanceTo(colony, Flying) > StrikeRange) return news;
            Flying.HasFired = true;
            if (colony.DistressUntilSol == 0) AttackFromAbove(colony, defenders, building, news);
            else
            {
                HurtTheFriend(colony, defenders, building, news);
                if (attackers > 0) HurtTheBesiegers(colony, attackers, news);
            }
            return news;
        }

        /// <summary>
        /// An attack like any other: deals are off, and the others hear who started it. It only works by surprise. After it
        /// they are ready for the next one for a while, so one drone can never empty a colony (asked for, 2026-12-23).
        /// </summary>
        private void AttackFromAbove(Rival colony, int people, string building, List<News> news)
        {
            bool hasHit = people > 0 || !string.IsNullOrEmpty(building);
            if (!hasHit) return;
            bool isFirst = Flying.Attacked.Add(colony.Id);
            if (isFirst) StartAttack(colony, news);
            else Warm(colony, TrustPerDefender);
            if (!Flying.Surprised.Contains(colony.Id))
            {
                if (!isFirst && !string.IsNullOrEmpty(building)) news.Add(new News("fail", HasShield(colony) ? "방어막이 막았습니다" : "미사일이 격추되었습니다"));
                return;
            }

            int lost = Math.Min(people, colony.InTheOpen);
            if (lost > 0)
            {
                colony.InTheOpen -= lost;
                colony.Strength = Math.Max(1, colony.Strength - lost);
                news.Add(new News("raid", colony.Name + "에 병사가 " + colony.Strength + "명 남았습니다"
                    + (colony.InTheOpen == 0 ? ". They are all in cover now" : "")));
            }
            if (string.IsNullOrEmpty(building) || IsDown(colony, building)) return;
            if (building == RivalBase.Dome)
            {
                colony.Down[building] = WreckRepairSols;
                news.Add(new News("raid", colony.Name + "의 돔을 맞혔습니다"));
            }
            else news.Add(new News("raid", Wreck(colony, building) + "을(를) 부쉈습니다"));
        }

        /// <summary>The strongest have a shield, as long as their reactor runs. Nothing from a drone gets through.</summary>
        public bool HasShield(Rival colony)
        {
            return !colony.Beaten && colony.Strength >= StrengthForShield && !IsDown(colony, RivalBase.Reactor);
        }

        private void StartAttack(Rival colony, List<News> news)
        {
            TickReport report = new TickReport();
            Betray(colony, TrustPerBuilding, report);
            news.AddRange(report.News);
            if (HasShield(colony))
            {
                news.Add(new News("fail", colony.Name + "의 방패가 막았습니다. 그들의 원자로로 작동합니다"));
                return;
            }
            if (IsReadyForDrones(colony))
            {
                news.Add(new News("fail", colony.Name + "이(가) 대비하고 있었습니다. 아무것도 통하지 않습니다"));
                return;
            }
            Flying.Surprised.Add(colony.Id);
            colony.ReadyUntilSol = Sol + SolsReady;
            colony.InTheOpen = Math.Max(1, colony.Strength / OneInTheOpenOf);
        }

        /// <summary>They were attacked from the air not long ago, and wait for the next one.</summary>
        public bool IsReadyForDrones(Rival colony) { return Sol < colony.ReadyUntilSol; }

        private void HurtTheFriend(Rival friend, int defenders, string building, List<News> news)
        {
            if (defenders > 0)
            {
                Warm(friend, TrustPerDefender * defenders);
                news.Add(new News("fail", friend.Name + "의 자기 사람을 맞혔습니다"));
            }
            if (string.IsNullOrEmpty(building)) return;
            Warm(friend, TrustPerBuilding);
            friend.Down[building] = WreckRepairSols;
            news.Add(new News("fail", friend.Name + "의 " + building + "을(를) 맞혔습니다"));
        }

        /// <summary>Whoever is left may lose their nerve, and the last one always does.</summary>
        private void HurtTheBesiegers(Rival friend, int hit, List<News> news)
        {
            int before = BesiegersOf(friend), left = before - hit;
            friend.BesiegersDown += hit;
            bool areScared = left <= 1 || (left * 2 <= before + friend.BesiegersDown - hit && _rng.NextDouble() < NerveLost);
            if (!areScared)
            {
                news.Add(new News("raid", hit + " 격추, " + left + " 남음"));
                return;
            }
            TickReport report = new TickReport();
            Relieve(friend, "Your drone", report);
            news.AddRange(report.News);
        }

        /// <summary>They only shoot this far at a drone that shot at them. A turret is the worst of it.</summary>
        private void DodgeShots(Rival rival, Flight flight, double dt)
        {
            if (!flight.HasFired || rival.Beaten || DistanceTo(rival, flight) > StrikeRange) return;
            if (rival.DistressUntilSol > 0) flight.Hull -= dt * FireFromEachBesieger * BesiegersOf(rival);
            else if (flight.Attacked.Contains(rival.Id)) flight.Hull -= dt * (HasTurret(rival) ? FireFromTurret : FireFromSoldiers);
        }

        private bool HasTurret(Rival rival)
        {
            return RivalBase.BuildingsWith(rival.Strength).Contains(RivalBase.Turret) && !IsDown(rival, RivalBase.Turret);
        }

        private static double DistanceTo(Rival rival, Flight flight)
        {
            return Distance(Math.Cos(rival.Angle) * rival.Distance, Math.Sin(rival.Angle) * rival.Distance, flight.X, flight.Y);
        }
    }
}
