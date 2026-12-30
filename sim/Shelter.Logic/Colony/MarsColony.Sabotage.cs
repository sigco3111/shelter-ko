using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// WHAT TO SABOTAGE (asked for, 2026-12-23). Once a scout has seen their buildings you pick one. Each hurts them
    /// in its own way, and one that a turret or a barracks looks out on is harder to get near. Without a target it is
    /// whatever weapons they come across.
    /// </summary>
    public sealed partial class MarsColony
    {
        /// <summary>How much a spy has to know before there is a choice.</summary>
        public const int IntelForTargets = 3;
        /// <summary>One crew does it, one building after another.</summary>
        public const int WreckRepairSols = 20;
        private const double PerWatcher = .12, HelpInTheDark = .1, HelpWithoutTurret = .12;
        private const double FoodLost = 50.0, Hunger = 14.0;
        private const int ResearchLost = 80, DarkSols = 15, GroundedSols = 40;

        public bool IsDown(Rival rival, string building)
        {
            return rival.Down.ContainsKey(building);
        }

        /// <summary>How long until it stands again, with everything they repair before it.</summary>
        public int RepairedIn(Rival rival, string building)
        {
            return RepairQueue(rival).TakeWhile(name => name != building).Append(building).Sum(name => rival.Down[name]);
        }

        /// <summary>What needs the least work comes first.</summary>
        private static IEnumerable<string> RepairQueue(Rival rival)
        {
            return rival.Down.OrderBy(d => d.Value).ThenBy(d => d.Key, StringComparer.Ordinal).Select(d => d.Key);
        }

        /// <summary>Wrecked stays wrecked until somebody repairs it (asked for, 2026-12-23).</summary>
        private void AdvanceRepairs(Rival rival, TickReport report)
        {
            if (rival.Down.Count == 0 || !HasHandsFree(rival)) return;
            string building = RepairQueue(rival).First();
            if (--rival.Down[building] > 0) return;
            rival.Down.Remove(building);
            if (rival.Beaten) report.AddNews("built", "The " + building.ToLowerInvariant() + " at " + rival.Name + " is repaired");
        }

        /// <summary>Nobody repairs anything under fire or in a revolt. At a base of yours it takes somebody who works there.</summary>
        private bool HasHandsFree(Rival rival)
        {
            if (rival.Beaten) return _outposts.Any(o => o.SiteId == rival.Id && !o.Silent && o.Workers > 0);
            return rival.DistressUntilSol <= Sol && rival.RevoltUntilSol <= Sol;
        }

        public List<RivalBuilding> BaseOf(Rival rival)
        {
            return RivalBase.LayOut(rival.Id, StrengthAsKnown(rival), name => IsDown(rival, name));
        }

        /// <summary>The same, as it is this very moment: what a drone overhead sees.</summary>
        public List<RivalBuilding> BaseSeenFromAbove(Rival rival)
        {
            return RivalBase.LayOut(rival.Id, rival.Strength, name => IsDown(rival, name));
        }

        /// <summary>Null, or why nobody can go for that.</summary>
        private string WhyNotTarget(Rival rival, string building)
        {
            if (string.IsNullOrEmpty(building)) return null;
            if (rival.Intel < IntelForTargets) return "먼저 정찰하세요";
            if (building == RivalBase.Dome || BaseOf(rival).All(b => b.Name != building)) return "그곳에 없습니다";
            return IsDown(rival, building) ? "이미 망가졌습니다" : null;
        }

        /// <summary>What the place itself adds to the odds, or takes away.</summary>
        private double OddsAt(Rival rival, string building)
        {
            double dark = IsDown(rival, RivalBase.Reactor) ? HelpInTheDark : 0.0;
            RivalBuilding target = BaseOf(rival).FirstOrDefault(b => b.Name == building);
            return target == null ? dark : dark - target.Watchers * PerWatcher;
        }

        /// <summary>Does the damage. Answers with what it means for them.</summary>
        private string Wreck(Rival rival, string building)
        {
            if (string.IsNullOrEmpty(building) || building == RivalBase.Barracks) WreckWeapons(rival);
            else Stir(rival, 6.0);
            if (string.IsNullOrEmpty(building)) return rival.Name + "의 무기. 다음 습격이 늦어지고 약해집니다";
            rival.Down[building] = WreckRepairSols;
            return "the " + building.ToLowerInvariant() + " at " + rival.Name + ". " + Damage(rival, building);
        }

        private string Damage(Rival rival, string building)
        {
            switch (building)
            {
                case RivalBase.Greenhouse:
                    rival.Stores = Math.Max(0.0, rival.Stores - FoodLost);
                    Stir(rival, Hunger);
                    return "식량이 모자라 사람들이 화가 나 있습니다";
                case RivalBase.Reactor:
                    rival.NextRaidSol = Math.Max(rival.NextRaidSol, Sol) + DarkSols;
                    return "어둠 속에 있습니다. 몰래 들어가기 쉽습니다";
                case RivalBase.Institute:
                    rival.ResearchLost += ResearchLost;
                    return "연구가 사라져 무기가 뒤처집니다";
                case RivalBase.Turret:
                    return "이제 공격이 더 쉽습니다";
                case RivalBase.HopperPad:
                    rival.NextRaidSol = Math.Max(rival.NextRaidSol, Sol) + GroundedSols;
                    return "한동안 약탈자를 보낼 수 없습니다";
                default:
                    return "당분간 새 병력이 없고 다음 습격이 약해집니다";
            }
        }

        /// <summary>Hungry, or with nowhere to train, they get no stronger.</summary>
        private bool CanGrow(Rival rival)
        {
            return !IsDown(rival, RivalBase.Barracks) && !IsDown(rival, RivalBase.Greenhouse);
        }
    }
}
