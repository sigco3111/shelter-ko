using System;
using System.Linq;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>Weapons, armour and the lessons that go with them.</summary>
    public sealed partial class MarsColony
    {
        public const int MaxGear = 3;
        public const double TrainingMaterials = 20.0, TrainingXp = 15.0;
        public const int SolsBetweenLessons = 3;

        public int WeaponTier { get; internal set; }
        public int ArmourTier { get; internal set; }

        public static double KitCost(int tier) { return 30.0 + tier * 20.0; }

        /// <summary>
        /// The next set of gear for one person: rifle and suit together. The first is made in the workshop; the
        /// better ones need a barracks. Null, or why not.
        /// </summary>
        public string BuyKit(string crewId)
        {
            CrewMember member = CrewById(crewId);
            if (member == null || member.Status == CrewStatus.Dead) return "그들은 여기 없습니다";
            if (member.Assignment == AssignmentKind.Captive) return "붙잡혀 있습니다";
            int tier = Math.Min(member.Armour, member.Weapon);
            if (tier >= CrewMember.MaxKit) return "더 좋은 것은 없습니다";
            if (tier > 0 && !Testing && BestTier(ModuleType.Barracks) == 0) return "병영이 필요합니다";
            if (!Affords(KitCost(tier))) return "자재가 " + KitCost(tier).ToString("F0") + " 필요합니다";

            Resources.Consume(ResourceKind.Materials, KitCost(tier));
            member.Armour = Math.Max(member.Armour, tier + 1);
            member.Weapon = Math.Max(member.Weapon, tier + 1);
            return null;
        }

        /// <summary>
        /// Lessons work anywhere among our own people: at home, in a mine, in a base that joined us (asked for,
        /// 2026-12-23). Not for somebody on the road or in a cell. Null, or why not.
        /// </summary>
        public string WhyNoLesson(CrewMember member)
        {
            if (member == null || member.Status == CrewStatus.Dead) return "그들은 여기 없습니다";
            if (member.Assignment == AssignmentKind.Captive) return "붙잡혀 있습니다";
            if (IsAway(member)) return "자리를 비웠습니다. 돌아오면 가르치세요";
            if (member.IsInjured || !member.IsAvailable) return member.IsHumanoid ? "in repair" : "they are hurt";
            string place = member.Watching;
            if (_outposts.Any(o => o.Silent && (o.Id == place || o.AssignedCrewIds.Contains(member.Id)))) return "아무도 닿을 수 없습니다";
            if (Sol < member.TrainedSol) return "their next lesson is in " + (member.TrainedSol - Sol) + " sols";
            return Affords(TrainingMaterials) ? null : "needs " + TrainingMaterials.ToString("F0") + " materials";
        }

        /// <summary>Live rounds and hard days. Null, or why not.</summary>
        public string TrainPerson(string crewId, Field field = Field.Combat)
        {
            CrewMember member = CrewById(crewId);
            string refusal = WhyNoLesson(member);
            if (refusal != null) return refusal;
            if (member.LevelIn(field) >= Experience.MaxLevel) return "더 가르칠 수 없습니다";

            Resources.Consume(ResourceKind.Materials, TrainingMaterials);
            member.Learn(field, TrainingXp);
            member.TrainedSol = Testing ? Sol : Sol + SolsBetweenLessons;
            return null;
        }
    }
}
