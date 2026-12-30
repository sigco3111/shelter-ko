using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// One person in every building before a second one anywhere.
    public sealed partial class MarsColony
    {
        /// <summary>Added to the rank of a place beside somebody who already works there. More than the last rank.</summary>
        private const int SecondHand = 10;

        /// <summary>Stores that count as enough, in sols of food for everybody.</summary>
        private const double EnoughFoodSols = 25.0, LowFoodSols = 12.0, PlentyOfFoodSols = 45.0;

        /// <summary>
        /// What the farms are counted on for is less than they should make: thin power and broken panels eat into it.
        /// With no margin and no look at power or dust, the trial colonies at Tharsis ended with one person instead of eight.
        /// </summary>
        private const double FarmMargin = 1.1;

        /// <summary>
        /// Somebody went from a full greenhouse to an empty building this sol. One a sol: what the farms make is
        /// only certain once the last one has gone.
        /// </summary>
        private bool _hasFarmerLeft;

        /// <summary>
        /// How much a place matters, lowest first, with that many others already in the building.
        ///
        /// Greenhouses used to take their second and third hand before the workshop or the antenna got a first,
        /// with the stores full (played, 2026-12-23). When food is short they still do.
        /// </summary>
        private static int RankWith(int others, ModuleType type, bool isFoodSafe)
        {
            int rank = ModuleStaffingPriority.For(type);
            bool comesFirst = type == ModuleType.Greenhouse ? !isFoodSafe : IsCriticalPost(type);
            return others > 0 && !comesFirst ? rank + SecondHand : rank;
        }

        /// <summary>The farms keep up with everybody, and still would with that much less.</summary>
        private bool IsFoodSafe(double sols, double without = 0.0)
        {
            if (Dust > 0.2 || Resources.AmountOf(ResourceKind.Power) < 120.0) return false;
            double eaten = (People.Count() + LocalsToFeed) * CrewNeeds.FoodPerSol;
            return Resources.AmountOf(ResourceKind.Food) >= eaten * sols
                && FoodProducedPerSol() - without >= eaten * FarmMargin;
        }

        /// <summary>Whether the farms can do without one of the people in this greenhouse.</summary>
        private bool CanSpareFarmer(ModuleInstance greenhouse)
        {
            if (_hasFarmerLeft || !greenhouse.Definition.ProductionPerSol.TryGetValue(ResourceKind.Food, out double food)) return false;
            return IsFoodSafe(PlentyOfFoodSols, food * WorkBonus(greenhouse) / greenhouse.Definition.CrewSlots);
        }

        /// <summary>Food in store for that many sols. Low batteries and dust are no reason to leave a building empty: a farmer cannot help with either.</summary>
        private bool HasStores(double sols)
        {
            return Resources.AmountOf(ResourceKind.Food) >= (People.Count() + LocalsToFeed) * CrewNeeds.FoodPerSol * sols;
        }

        /// <summary>
        /// No building stands empty while the second or third in another could be spared. Nine people used to
        /// leave the workshop empty for whole games with six of them farming (played, 2026-12-23).
        ///
        /// The repair crew stays as it is: taking its second pair of hands choked the panels, and the trial
        /// colonies at Tharsis and Valles lost three people each instead of none.
        /// </summary>
        private void CoverEmptyBuildings(List<CrewMember> free)
        {
            foreach (ModuleInstance empty in EmptyBuildings())
            {
                CrewMember hand = SpareHandFor(free);
                if (hand == null) return;
                AssignCrewToModule(hand.Id, empty.Id, fromAutopilot: true);
                hand.HeldBackReason = null;
            }
        }

        private List<ModuleInstance> EmptyBuildings()
        {
            return _modules
                .Where(m => m.IsOperational && m.Definition.CrewSlots > 0 && m.AssignedCrewIds.Count == 0
                    && (!IsChosenPost(m.Definition.Type) || HasFindToStudy(m)))
                .OrderBy(m => ModuleStaffingPriority.For(m.Definition.Type)).ToList();
        }

        private CrewMember SpareHandFor(List<CrewMember> free)
        {
            return free
                .Where(m => m.IsAvailable && m.StandingOrder == StandingOrder.Operations)
                .Where(m => m.Assignment == AssignmentKind.Module && !WorksAlone(m))
                .Where(m => !IsCriticalPost(ModuleById(m.AssignedModuleId).Definition.Type) || HasStores(EnoughFoodSols))
                .OrderByDescending(m => ModuleStaffingPriority.For(ModuleById(m.AssignedModuleId).Definition.Type))
                .ThenByDescending(m => ModuleById(m.AssignedModuleId).AssignedCrewIds.Count)
                .FirstOrDefault();
        }

        /// <summary>
        /// Whoever arrived, came home or got well this sol starts at once, and so does a building finished this sol.
        /// Both used to wait for the next one, so the player saw idle people beside empty buildings.
        /// </summary>
        private void PutIdleHandsToWork()
        {
            if (!AutopilotEnabled) return;
            TakeBackTheForgotten();
            List<CrewMember> free = CrewForTheAutopilot();
            foreach (CrewMember member in free.Where(m => m.IsAvailable && m.Assignment == AssignmentKind.Idle).ToList())
                PlaceUnderStandingOrder(member);
            CoverEmptyBuildings(free);
        }

        /// <summary>
        /// Whoever has nothing left to do at home goes to a mine with room, and stays with it. Only
        /// while the farms are safe, because miners eat and do not grow anything.
        /// </summary>
        private void SendSpareHandsToMines(IEnumerable<CrewMember> spare)
        {
            if (!IsFoodSafe(EnoughFoodSols)) return;
            Queue<CrewMember> hands = new Queue<CrewMember>(spare.Where(m => m.IsAvailable && m.CanEva
                && m.StandingOrder == StandingOrder.Operations
                && m.Assignment == AssignmentKind.Maintenance
                && IsSafeOutside(m, out _)).ToList());
            while (hands.Count > 0)
            {
                // an empty mine before a second pair of hands at another
                OutpostInstance mine = _outposts
                    .Where(o => !o.Silent && o.Locals == 0 && o.AssignedCrewIds.Count < o.OpenSlots)
                    .OrderBy(o => o.AssignedCrewIds.Count).FirstOrDefault();
                if (mine == null) return;
                CrewMember miner = hands.Dequeue();
                if (AssignCrewToOutpost(miner.Id, mine.Id, fromAutopilot: true)) miner.SetStandingOrder(StandingOrder.OutpostDuty);
            }
        }

        /// <summary>
        /// The player asks for every place to be filled: whoever was put somewhere by hand is free to move again,
        /// and everybody goes where they are needed now. Guards and miners keep their jobs, and nobody leaves
        /// a building empty behind them. Null, or why nothing changed.
        /// </summary>
        public string FillEveryPlace()
        {
            string before = WhoIsWhere();
            foreach (CrewMember member in LivingCrew.Where(m => m.IsAvailable && !IsAway(m) && !WorksAlone(m)).ToList())
            {
                bool isPlacedByHand = member.StandingOrder == StandingOrder.Manual
                    && (member.Assignment == AssignmentKind.Module || member.Assignment == AssignmentKind.Maintenance);
                bool isPinned = member.StandingOrder == StandingOrder.Maintenance || member.StandingOrder == StandingOrder.Fabrication;
                if (isPlacedByHand || isPinned) member.SetStandingOrder(StandingOrder.Operations);
            }
            ApplyStandingOrders(new TickReport { Sol = Sol });
            return WhoIsWhere() == before ? "모두 이미 가장 필요한 곳에 있습니다" : null;
        }

        private bool WorksAlone(CrewMember member)
        {
            return member.Assignment == AssignmentKind.Module && ModuleById(member.AssignedModuleId)?.AssignedCrewIds.Count == 1;
        }

        private string WhoIsWhere()
        {
            return string.Join(",", LivingCrew.Select(m => m.Id + ":" + m.Assignment + ":" + m.AssignedModuleId));
        }
    }
}
