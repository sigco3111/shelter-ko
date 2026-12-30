using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>What keeps strangers out of the base at night, and the ones who come anyway.</summary>
    public sealed partial class MarsColony
    {
        /// <summary>
        /// NOBODY TOUCHES WHAT PEOPLE NEED TO LIVE: not your people, and not theirs. Air, water, food, power, beds and
        /// medicine are left alone, even between enemies (asked for, 2026-12-23).
        /// </summary>
        public static bool KeepsPeopleAlive(ModuleType type)
        {
            switch (type)
            {
                case ModuleType.Generator:
                case ModuleType.Reactor:
                case ModuleType.HeatWell:
                case ModuleType.LifeSupport:
                case ModuleType.Greenhouse:
                case ModuleType.Habitat:
                case ModuleType.Infirmary:
                case ModuleType.RadiationShelter:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Places the player sends people to. The autopilot never fills them, and nobody aims at them.</summary>
        private static bool IsChosenPost(ModuleType type)
        {
            switch (type)
            {
                case ModuleType.Barracks:
                case ModuleType.Laboratory:
                case ModuleType.Watchtower:
                case ModuleType.Barricade:
                case ModuleType.Wall:
                case ModuleType.Quarry:
                    return true;
                default:
                    return false;
            }
        }

        public int GuardsOnDuty
        {
            get { return LivingCrew.Count(IsOnGuard); }
        }

        private bool IsOnGuard(CrewMember member)
        {
            return member.IsAvailable && member.Assignment == AssignmentKind.Security && !IsOutThere(member);
        }

        /// <summary>
        /// Humanoids at home, charged and not on guard duty: they work through the night, and they notice things.
        /// </summary>
        public int HumanoidsOnWatch
        {
            get { return HasPower ? Humanoids.Count(c => CanDefend(c) && !IsOnGuard(c)) : 0; }
        }

        /// <summary>
        /// Chance that whoever comes in the night is caught. PEOPLE ARE ONE WAY OF SEVERAL: a colony
        /// of eight cannot spare four guards, so machines and walls count for as much (asked for, 2026-12-22).
        /// </summary>
        public double CatchOdds
        {
            get
            {
                int sharpestEyes = LivingCrew
                    .Where(c => c.IsAvailable && CanDefend(c))
                    .Select(c => c.LevelIn(Field.Spying))
                    .DefaultIfEmpty(0)
                    .Max();
                double odds = .05 + .04 * sharpestEyes;
                odds += LivingCrew
                    .Where(IsOnGuard)
                    .Select(c => .18 + .02 * c.LevelIn(Field.Combat))
                    .OrderByDescending(share => share)
                    .Take(3)
                    .Sum();
                odds += .06 * Math.Min(3, HumanoidsOnWatch);

                int mast = BestTier(ModuleType.Watchtower);
                int wall = BestTier(ModuleType.Wall);
                if (Guests > 0) odds += .14;
                if (mast > 0) odds += .1 + .08 * mast;
                if (wall > 0) odds += .06 + .06 * wall;
                return Clamp(odds);
            }
        }

        // -------------------------------------------------------- saboteurs ---

        /// <summary>Sol the next one comes. Zero for a colony without neighbours.</summary>
        public int NextSaboteurSol { get; internal set; }

        private void AdvanceSaboteurs(TickReport report)
        {
            if (Sol < NextSaboteurSol || NextSaboteurSol == 0) return;
            NextSaboteurSol = Sol + 34 + _rng.NextInt(0, 18);

            List<Rival> enemies = _rivals
                .Where(r => !r.Beaten && !r.HasAgreement && r.Relation < -10.0)
                .ToList();
            if (enemies.Count == 0) return;
            Rival sender = enemies[_rng.NextInt(0, enemies.Count)];

            List<ModuleInstance> targets = _modules.Where(IsSabotageTarget).ToList();
            bool triesOutpost = targets.Count == 0 || _rng.NextDouble() < .5;
            if (triesOutpost && RobOutpost(sender, report)) return;
            if (targets.Count == 0) return;
            Sabotage(targets[_rng.NextInt(0, targets.Count)], sender, report);
        }

        private static bool IsSabotageTarget(ModuleInstance module)
        {
            return module.IsOperational && !IsChosenPost(module.Definition.Type) && !KeepsPeopleAlive(module.Definition.Type);
        }

        private void Sabotage(ModuleInstance target, Rival sender, TickReport report)
        {
            string building = target.Definition.DisplayName;
            if (_rng.NextDouble() < CatchOdds)
            {
                bool roomForPrisoner = PrisonerOf == null;
                if (roomForPrisoner) TakePrisoner(sender);
                report.AddNews(roomForPrisoner ? "prisoner" : "good",
                    "경비가 " + building + "에서 " + WithArticle(sender.Name) + " 파괴공작원을 잡았습니다"
                    + (roomForPrisoner ? "" : " and drove them off"));
                return;
            }
            BreakDown(target, report);
            report.AddNews("raid", GuardsOnDuty + HumanoidsOnWatch > 0
                ? sender.Name + " sabotaged the " + building + " and slipped away"
                : "파괴 공작입니다. 경비가 없었습니다");
        }
    }
}
