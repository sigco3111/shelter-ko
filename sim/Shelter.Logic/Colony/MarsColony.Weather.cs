using System;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Environment;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// Storms, and the dust they leave on the panels.
    public sealed partial class MarsColony
    {
        private void AdvanceWeather(TickReport report)
        {
            Weather.Advance(Sol);
            report.TemperatureC = Weather.TemperatureC;
            report.Conditions = Weather.Conditions;
            AnnounceSeason(report);
        }

        private const int SeasonNoticeSols = 5;

        /// <summary>The two seasons worth getting ready for are called out before they start.</summary>
        private void AnnounceSeason(TickReport report)
        {
            if (Weather.SolsLeftInSeason != SeasonNoticeSols) return;
            string soon = " in " + SeasonNoticeSols + " sols. ";
            if (Weather.Season == Season.Autumn)
                report.AddNews("season", "겨울이 시작됩니다" + soon + "난방에 전력이 더 들고 햇빛이 약해집니다");
            else if (Weather.Season == Season.Spring)
                report.AddNews("season", "여름이 시작됩니다" + soon + "따뜻해지고 모래 폭풍이 잦아집니다");
        }

        /// <summary>
        /// Solar output lost per sol to settling dust.
        ///
        /// A FRACTION, NOT A QUANTITY. Dust falls on every square metre alike, so a
        /// big array and a small one lose the same PERCENTAGE of their output. An
        /// earlier model scaled accumulation by array count, which was wrong: it made
        /// two small arrays silt up twice as fast as one, which is not how dust works.
        ///
        /// The size of the farm bites on the CLEANING side instead — see
        /// <see cref="DustClearedPerTechnicianPerSol"/>. That is the honest version of
        /// the same lesson: expansion is never free, but for the right reason.
        /// </summary>
        public const double DustAccumulationPerSol = 0.024;

        /// <summary>Reference solar output one technician's clearing rate is defined against.</summary>
        public const double ReferenceSolarOutput = 66.0;
        //  one technician clears 0.030/sol, so:
        //    3 arrays (0.024/sol)  -> comfortably held clean by one
        //    5 arrays (0.040/sol)  -> needs a second
        //  The starting farm is manageable; GROWTH is what demands more hands.

        /// <summary>
        /// Panel area one technician can clear per sol, against
        /// <see cref="ReferenceSolarOutput"/>. A bigger farm is more square metres to
        /// scrub, so the same technician clears a smaller FRACTION of it — which is
        /// where the size of your solar farm actually costs you.
        /// </summary>
        public const double DustClearedPerTechnicianPerSol = 0.030;

        /// <summary>Dust never fully buries an array; some output always survives.</summary>
        public const double MinimumSolarEfficiency = 0.25;

        /// <summary>
        /// Dust on the solar arrays, 0 (clean) to 1 (buried).
        ///
        /// Mars's defining nuisance. Every real mission has lost power to it, and two
        /// rovers died of it. It accumulates every sol and is cleared only by
        /// technicians — which is what gives the Maintenance assignment a second job
        /// beyond repairs, and what makes solar output something you TEND rather than
        /// something you install and forget.
        /// </summary>
        public double Dust { get { return _dust; } }

        /// <summary>Fraction of rated solar output currently achievable.</summary>
        public double SolarEfficiency
        {
            get { return Math.Max(MinimumSolarEfficiency, 1.0 - _dust); }
        }

        /// <summary>Dust settles, a dust devil may help, technicians clean. Net movement per sol.</summary>
        private void AdvanceDust(TickReport report)
        {
            double panelArea = RatedSolarOutput();
            // A storm buries the arrays several times faster than a calm sol does.
            // A basin is a dust trap; a high dry flank is not.
            double siteDust = Map.Site?.DustMultiplier ?? 1.0;
            double stormFactor = 1.0 + Weather.StormIntensity * 4.0;
            if (panelArea > 0.0)
                _dust += DustAccumulationPerSol * stormFactor * siteDust;

            RollForDustDevil(report);

            // More panels, more to scrub: the same technician clears a smaller share.
            double areaFactor = panelArea > 0.0 ? ReferenceSolarOutput / panelArea : 1.0;
            _dust -= (MaintenanceCrewCount + ClunkersAt(ClunkerJob.Sweeper)) * DustClearedPerTechnicianPerSol * areaFactor;
            _dust = Math.Max(0.0, Math.Min(1.0, _dust));
            report.Dust = _dust;
        }

        /// <summary>Total rated solar output, which stands in for panel area.</summary>
        private double RatedSolarOutput()
        {
            double total = 0.0;
            foreach (ModuleInstance module in _modules)
            {
                if (module.Definition.Type != ModuleType.Generator) continue;
                if (module.Definition.ProductionPerSol.TryGetValue(ResourceKind.Power, out double rated))
                    total += rated;
            }
            return total;
        }

        /// <summary>
        /// A DUST DEVIL CROSSES THE ARRAY AND CLEANS IT, for free. Not invented:
        /// Spirit and Opportunity both received unexpected cleaning events that
        /// extended those missions by years.
        /// </summary>
        private void RollForDustDevil(TickReport report)
        {
            double chance = Map.Site?.DustDevilChance ?? 0.0;
            if (chance <= 0.0 || _dust <= 0.05 || _rng.NextDouble() >= chance) return;
            _dust *= 0.35;
            report.DustDevilCleaned = true;
        }

        /// <summary>Per-sol injury chance for crew outside, scaled by storm intensity.</summary>
        public const double StormInjuryChancePerSol = 0.05;

        /// <summary>
        /// A storm catches the crew who are OUTSIDE. Outpost duty during a dust storm is
        /// genuinely dangerous — visibility drops to nothing and the temperature goes with it.
        /// </summary>
        private void InjureCrewCaughtInStorm(TickReport report)
        {
            if (!Weather.IsStorming) return;
            foreach (CrewMember member in LivingCrew.ToList())
            {
                if (member.Assignment != AssignmentKind.Outpost || member.IsInjured) continue;
                if (_rng.NextDouble() >= Weather.StormIntensity * StormInjuryChancePerSol) continue;

                member.Injure(5);
                report.CrewStatusChanges.Add(member.Name + " — injured in the storm");
            }
        }
    }
}
