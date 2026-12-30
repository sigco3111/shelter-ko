using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// HOW THE COLONY GROWS. One humanoid lands with the seven people, and you build the rest. They learn, train
    /// and carry gear like anybody else, but need only power and somewhere to charge: no food, no water, no bed
    /// (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        public const string HumanoidProject = "인간형 로봇";

        /// <summary>Power one humanoid charges with each sol.</summary>
        public const double HumanoidPower = 3.0;

        /// <summary>With a kit of parts from Earth it is an assembly job. Without one, every joint is made here.</summary>
        public const double HumanoidCostWithParts = 40.0;
        public const double HumanoidCostFromScratch = 110.0;

        private const int WorkshopTierForParts = 2;
        private const double HumanoidWork = 24.0;
        private const int HumanoidSkill = 3;
        private const int ChargersInSmallBay = 4;
        private const int ChargersInBigBay = 10;

        /// <summary>The landing dome has one charger. A robot bay adds the rest.</summary>
        private const int ChargersOnLanding = 1;

        private static readonly string[] HumanoidNames =
        {
            "리벳", "볼트", "코퍼", "플린트", "더스티", "에코", "피스톤", "코발트",
            "주노", "개스킷", "엠버", "틴", "스프로킷", "오닉스", "베가", "러스티",
        };

        /// <summary>Everybody who eats, drinks and needs a bed.</summary>
        public IEnumerable<CrewMember> People { get { return LivingCrew.Where(c => !c.IsHumanoid); } }

        public IEnumerable<CrewMember> Humanoids { get { return LivingCrew.Where(c => c.IsHumanoid); } }

        public int HumanoidsBeingBuilt { get { return _building.Count(p => p.Kind == ProjectKind.Humanoid); } }

        /// <summary>Kits of robot parts from supply pods, not used yet.</summary>
        public int RobotParts { get; internal set; }

        /// <summary>How many humanoids there is a place to charge for.</summary>
        public int ChargingSpots
        {
            get
            {
                return ChargersOnLanding
                    + _modules.Where(m => m.Definition.Type == ModuleType.RobotBay).Sum(m => ChargersIn(m.Definition.Tier));
            }
        }

        public static int ChargersIn(int bayTier) { return bayTier > 1 ? ChargersInBigBay : ChargersInSmallBay; }

        public double HumanoidCost { get { return RobotParts > 0 ? HumanoidCostWithParts : HumanoidCostFromScratch; } }

        /// <summary>Null, or why another one cannot be built now.</summary>
        public string WhyNoHumanoid()
        {
            if (BestTier(ModuleType.RobotBay) == 0) return "작동하는 로봇 격납고가 필요합니다";
            if (Humanoids.Count() + HumanoidsBeingBuilt >= ChargingSpots) return "충전 자리가 모두 찼습니다";
            bool canMakeParts = BestTier(ModuleType.Workshop) >= WorkshopTierForParts;
            if (RobotParts == 0 && !canMakeParts && !Testing) return "보급 포드의 로봇 부품이나 더 좋은 작업장이 필요합니다";
            if (!CanQueueBuilds) return "작업장이 작동하지 않습니다";
            return Affords(HumanoidCost) ? null : "needs " + HumanoidCost.ToString("F0") + " materials";
        }

        /// <summary>Starts building one. Null, or why not.</summary>
        public string BuildHumanoid()
        {
            string refusal = WhyNoHumanoid();
            if (refusal != null) return refusal;

            Resources.Consume(ResourceKind.Materials, HumanoidCost);
            if (RobotParts > 0) RobotParts--;
            int number = 1 + _crew.Count(c => c.IsHumanoid) + HumanoidsBeingBuilt;
            _building.Add(new ConstructionProject("h" + number, HumanoidProject, HumanoidWork, ProjectKind.Humanoid));
            return null;
        }

        /// <summary>A new one stands up: unarmed, and taught the basics.</summary>
        internal CrewMember AddHumanoid(string id)
        {
            int index = _crew.Count(c => c.IsHumanoid);
            string name = HumanoidNames[index % HumanoidNames.Length];
            if (index >= HumanoidNames.Length) name += " " + (1 + index / HumanoidNames.Length);
            CrewMember humanoid = new CrewMember(id, name, HumanoidSkill, isHumanoid: true);
            humanoid.Learn(Field.Building, Experience.NeededFor(1));
            AddCrew(humanoid);
            return humanoid;
        }

        /// <summary>
        /// Left on auto it works all sol and still turns out for a raid. Given one job it is better at that job,
        /// and leaves the fighting to others.
        /// </summary>
        public static int LevelOnDuty(CrewMember member, Field field)
        {
            int level = member.LevelIn(field);
            bool isSpecialist = member.IsHumanoid && FieldOf(RoleOf(member)) == field;
            return isSpecialist ? Math.Min(Experience.MaxLevel, level + 1) : level;
        }

        private static Field? FieldOf(StandingOrder role)
        {
            switch (role)
            {
                case StandingOrder.Guard: return Field.Combat;
                case StandingOrder.Fabrication: return Field.Building;
                case StandingOrder.OutpostDuty: return Field.Scouting;
                default: return null;
            }
        }

        private double HumanoidDemand { get { return Humanoids.Count() * HumanoidPower; } }

        private bool HasPower { get { return Testing || Resources.AmountOf(ResourceKind.Power) > 0.0; } }

        /// <summary>Saves from when a robot bay was a pair of guard robots: each of them becomes a humanoid.</summary>
        internal void ReplaceGuardRobots()
        {
            int robots = _modules.Where(m => m.Definition.Type == ModuleType.RobotBay).Sum(m => m.Definition.Tier);
            for (int i = 1; i <= robots; i++)
            {
                CrewMember humanoid = AddHumanoid("h" + i);
                humanoid.Learn(Field.Combat, Experience.NeededFor(1));
                humanoid.Weapon = 1;
            }
        }

        /// <summary>
        /// A colony that landed before there were robots gets the one everybody else lands with (asked for,
        /// 2026-12-23).
        /// </summary>
        internal void MakeSureOfFirstRobot()
        {
            if (!_crew.Any(c => c.IsHumanoid)) AddHumanoid("h1");
        }
    }
}
