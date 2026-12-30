using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Presentation
{
    /// <summary>One line of the account: what it is, and what it adds or takes each sol.</summary>
    public sealed class LedgerLine
    {
        public LedgerLine(string label, double perSol, string note)
        {
            Label = label; PerSol = perSol; Note = note;
        }

        public string Label { get; }
        public double PerSol { get; }

        /// <summary>Why it is not doing better, or null.</summary>
        public string Note { get; }
    }

    /// <summary>
    /// Where a resource comes from and where it goes, at today's staffing.
    ///
    /// EVERY DEATH MUST TRACE TO A DECISION (GAME-PLAN.md §3), and it cannot when the water
    /// figure falls and nothing says why. Uses the same arithmetic as the tick.
    /// </summary>
    public static class ResourceLedger
    {
        public static IReadOnlyList<LedgerLine> For(MarsColony colony, ResourceKind kind)
        {
            List<LedgerLine> lines = new List<LedgerLine>();
            foreach (IGrouping<string, ModuleInstance> group in colony.Modules.GroupBy(m => m.Definition.DisplayName))
                lines.AddRange(LinesForModules(colony, kind, group.ToList()));
            lines.AddRange(LinesForOutposts(colony, kind));
            lines.AddRange(LinesForPeople(colony, kind));
            if (kind == ResourceKind.Power) lines.AddRange(LinesForPower(colony));
            return lines.OrderByDescending(line => line.PerSol).ToList();
        }

        /// <summary>All modules of one kind together: what they make, what they use, and what they leak.</summary>
        private static IEnumerable<LedgerLine> LinesForModules(MarsColony colony, ResourceKind kind, List<ModuleInstance> modules)
        {
            ModuleDefinition definition = modules[0].Definition;
            string label = definition.DisplayName + (modules.Count > 1 ? " ×" + modules.Count : "");

            if (definition.ProductionPerSol.ContainsKey(kind))
                yield return new LedgerLine(label, MadeBy(colony, kind, modules), WhyNotMore(modules));

            double used = UsedBy(colony, kind, modules);
            if (used > 0.0) yield return new LedgerLine(label, -used, null);

            if (kind == ResourceKind.LifeSupport && definition.WaterFootprint > 0.0)
            {
                double leaked = modules.Count * definition.WaterFootprint * LeakRate(colony);
                yield return new LedgerLine(label + " (누수)", -leaked, null);
            }
        }

        private static double MadeBy(MarsColony colony, ResourceKind kind, List<ModuleInstance> modules)
        {
            double made = 0.0;
            foreach (ModuleInstance module in modules.Where(m => m.IsOperational))
            {
                double rated = module.Definition.ProductionPerSol[kind];
                made += rated * module.StaffingFraction * colony.YieldOf(module, kind)
                    * LocalConditions(colony, module.Definition.Type);
            }
            return made;
        }

        private static double UsedBy(MarsColony colony, ResourceKind kind, List<ModuleInstance> modules)
        {
            double used = 0.0;
            foreach (ModuleInstance module in modules.Where(m => m.IsOperational))
            {
                if (module.Definition.UpkeepPerSol.TryGetValue(kind, out double rated)) used += rated;
            }
            return used;
        }

        /// <summary>What the sky does to solar panels, and the ground to a fuel plant.</summary>
        private static double LocalConditions(MarsColony colony, ModuleType type)
        {
            LandingSite site = colony.Map.Site;
            switch (type)
            {
                case ModuleType.Generator:
                    return colony.SolarEfficiency * colony.Weather.SolarTransmission
                        * colony.Weather.SunStrength * (site?.SolarMultiplier ?? 1.0);
                case ModuleType.FuelPlant:
                    return site?.IsruEfficiency ?? 1.0;
                default:
                    return 1.0;
            }
        }

        /// <summary>The share of the water in use that is lost each sol.</summary>
        private static double LeakRate(MarsColony colony)
        {
            return colony.TotalWaterFootprint > 0.0 ? colony.WaterLossPerSol / colony.TotalWaterFootprint : 0.0;
        }

        private static string WhyNotMore(List<ModuleInstance> modules)
        {
            int broken = modules.Count(m => !m.IsOperational);
            if (broken > 0) return "고장 " + broken + "곳";
            return EmptyPosts(modules.Count * modules[0].Definition.CrewSlots, modules.Sum(m => m.AssignedCrewIds.Count));
        }

        /// <summary>Null when every post is filled.</summary>
        private static string EmptyPosts(int posts, int filled)
        {
            return posts > filled ? "빈자리 " + (posts - filled) + "/" + posts : null;
        }

        private static IEnumerable<LedgerLine> LinesForOutposts(MarsColony colony, ResourceKind kind)
        {
            foreach (OutpostInstance outpost in colony.Outposts)
            {
                OutpostDefinition definition = outpost.Definition;
                double used = colony.UsedAt(outpost, kind);
                if (used > 0.0) yield return new LedgerLine(colony.TitleOf(outpost) + " (사용)", -used, null);
                double sun = kind == ResourceKind.Power ? colony.WonSolar(outpost) * LocalConditions(colony, ModuleType.Generator) : 0.0;
                if (sun > 0.0) yield return new LedgerLine(colony.TitleOf(outpost), sun, null);
                if (!definition.ProductionPerSol.ContainsKey(kind)) continue;
                string note = EmptyPosts(definition.CrewSlots, outpost.Workers);
                yield return new LedgerLine(colony.TitleOf(outpost), colony.MakesNow(outpost, kind), note);
            }
        }

        private static IEnumerable<LedgerLine> LinesForPeople(MarsColony colony, ResourceKind kind)
        {
            int prisoners = colony.Prisoners.Count;
            if (prisoners > 0 && kind == colony.PrisonersDig)
            {
                string label = "포로 " + prisoners + "명";
                yield return new LedgerLine(label, prisoners * MarsColony.PrisonerWork, null);
            }

            int people = colony.People.Count();
            if (kind == ResourceKind.Food)
                yield return new LedgerLine("대원 " + people + "명", -people * CrewNeeds.FoodPerSol, null);
            if (kind == ResourceKind.LifeSupport)
            {
                // The minus goes on the whole number: with nobody left this must be 0, and not "-0" in the JSON.
                double leaks = -people * CrewNeeds.WaterFootprint * LeakRate(colony);
                yield return new LedgerLine("대원 " + people + "명 (누수)", leaks, null);
            }
        }

        private static IEnumerable<LedgerLine> LinesForPower(MarsColony colony)
        {
            int humanoids = colony.Humanoids.Count();
            if (humanoids > 0)
            {
                string label = "충전 중인 로봇 " + humanoids + "대";
                yield return new LedgerLine(label, -humanoids * MarsColony.HumanoidPower, null);
            }
            if (colony.HeatingPower > 0.5) yield return new LedgerLine("난방", -colony.HeatingPower, null);
            if (colony.ConstructionPowerDraw > 0.0)
                yield return new LedgerLine("건설", -colony.ConstructionPowerDraw, null);
        }
    }
}
