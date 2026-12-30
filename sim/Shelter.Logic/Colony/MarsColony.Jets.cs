using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// JETPACKS for robots (asked for, 2026-12-23). A team that can all fly needs no vehicle, is anywhere within a
    /// sol, and is back sooner from the other colonies. It burns a little fuel each time.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const double JetpackCost = 80.0, JetFuel = 3.0;

        /// <summary>Sols somebody saves by flying to another colony and back.</summary>
        private const int SolsSavedByAir = 2;

        /// <summary>Null, or why this one cannot have a jetpack.</summary>
        public string WhyNoJetpack(CrewMember member)
        {
            if (member == null || !member.IsHumanoid || member.Status == CrewStatus.Dead) return "로봇만 조종할 수 있습니다";
            if (member.HasJetpack) return "it has one";
            if (!Testing && BestTier(ModuleType.RobotBay) == 0) return "로봇 격납고가 필요합니다";
            return Affords(JetpackCost) ? null : "needs " + JetpackCost.ToString("F0") + " materials";
        }

        public string BuyJetpack(string crewId)
        {
            CrewMember member = CrewById(crewId);
            string refusal = WhyNoJetpack(member);
            if (refusal != null) return refusal;
            Resources.Consume(ResourceKind.Materials, JetpackCost);
            member.HasJetpack = true;
            return null;
        }

        /// <summary>One person on foot slows down everybody.</summary>
        private bool CanAllFly(ICollection<string> crewIds)
        {
            return crewIds != null && crewIds.Count > 0 && crewIds.All(id => CrewById(id)?.HasJetpack == true);
        }

        /// <summary>Near places are walked to, jetpack or not: it is not worth the fuel.</summary>
        public bool GoesByJet(MapSite site, ICollection<string> crewIds) { return !IsWalk(site) && CanAllFly(crewIds); }

        /// <summary>Rings a jetpack gets to without a vehicle: as far as a rover drives.</summary>
        public int JetReach
        {
            get { return LivingCrew.Any(c => c.HasJetpack) ? VehicleCatalog.Rover.MaxRange : 0; }
        }

        private bool CanFlyTo(MapSite site, ICollection<string> crewIds)
        {
            return !site.RequiresFlight && GoesByJet(site, crewIds) && site.Ring <= JetReach;
        }
    }
}
