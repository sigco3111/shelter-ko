using System;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Environment
{
    /// <summary>
    /// The weather, and it is not decoration.
    ///
    /// Every figure here is real, and each one does a job:
    ///
    ///  - MEAN SURFACE TEMPERATURE is about -63C, ranging from -140C in polar winter
    ///    to around +20C at equatorial noon in summer. Cold costs POWER, because
    ///    everything has to be heated.
    ///  - A REAL MARS YEAR IS 668 SOLS, and the orbit is eccentric enough that southern
    ///    summer is markedly warmer and dustier than northern summer. That gives the
    ///    year a real shape rather than a sine wave.
    ///  - WIND runs 2-10 m/s with gusts to ~30. It sounds dramatic and is not: at
    ///    0.6% of Earth's air pressure the force is negligible. Wind does not knock
    ///    things over on Mars. It LIFTS DUST, which is the part that matters.
    ///  - DUST STORMS are local and common, regional and seasonal, or global roughly
    ///    every three Mars years and lasting weeks. They are the signature crisis:
    ///    slow-onset, visible from orbit before they arrive, and aimed squarely at
    ///    solar power.
    /// </summary>
    public sealed class MarsEnvironment
    {
        /// <summary>
        /// A real year is 668 sols. Here it is shorter, so one game sees every season more than once
        /// (asked for, 2026-12-23).
        /// </summary>
        public const int SolsPerMarsYear = 200;
        public const int SolsPerSeason = SolsPerMarsYear / 4;

        /// <summary>You land in mild spring weather, with most of a year to get ready for winter.</summary>
        public const int LandingSolOfYear = 20;

        /// <summary>Mean surface temperature, Celsius.</summary>
        public const double MeanTemperatureC = -63.0;

        /// <summary>Seasonal swing either side of the mean.</summary>
        public const double SeasonalSwingC = 28.0;

        /// <summary>Southern summer — perihelion, warmer, and when the dust gets up.</summary>
        public const int DustSeasonStartSol = SolsPerSeason;
        public const int DustSeasonEndSol = SolsPerSeason * 2 - 1;

        private readonly IRandomSource _rng;

        public MarsEnvironment(IRandomSource rng)
        {
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
        }

        /// <summary>
        /// Regional storm frequency, from the landing site. The southern basins are
        /// where the great storms begin; a high dry volcanic flank sees far fewer.
        /// </summary>
        public double StormFrequencyMultiplier { get; set; } = 1.0;

        /// <summary>
        /// How much of the normal warning this site gets. You cannot see the sky from
        /// the bottom of a canyon, so Melas learns about a storm roughly half as early
        /// as anywhere else — and a warning you barely get is a warning you may not
        /// act on in time.
        /// </summary>
        public double WarningMultiplier { get; set; } = 1.0;

        /// <summary>Where we are in the Martian year.</summary>
        public int SolOfYear { get; private set; }

        public Season Season { get { return (Season)(SolOfYear / SolsPerSeason); } }
        public int SolsLeftInSeason { get { return SolsPerSeason - SolOfYear % SolsPerSeason; } }

        /// <summary>-1 in the middle of winter, 1 in the middle of summer.</summary>
        private double Warmth
        {
            get { return Math.Sin((SolOfYear - SolsPerSeason / 2.0) / SolsPerMarsYear * 2.0 * Math.PI); }
        }

        /// <summary>The sun stands lower in winter, and the panels feel it.</summary>
        public double SunStrength { get { return 1.0 + SunSwing * Warmth; } }
        private const double SunSwing = .12;

        /// <summary>This much colder than usual would take twice the power. No winter gets that cold.</summary>
        private const double DegreesToDouble = 110.0;

        /// <summary>Current mean surface temperature, Celsius.</summary>
        public double TemperatureC { get; private set; } = MeanTemperatureC;

        /// <summary>Surface wind, m/s. Mostly matters because of what it lifts.</summary>
        public double WindMetresPerSecond { get; private set; }

        /// <summary>Storm severity, 0 (clear) to 1 (global blackout).</summary>
        public double StormIntensity { get; private set; }

        /// <summary>Sols the current storm has left to run.</summary>
        public int StormSolsRemaining { get; private set; }

        /// <summary>
        /// Sols before an incoming storm arrives, or 0 when none is forecast.
        /// Orbital observation gives real warning — which is what makes a storm
        /// something you PREPARE for rather than something that happens to you.
        /// </summary>
        public int StormWarningSols { get; private set; }

        public bool IsStorming { get { return StormSolsRemaining > 0; } }

        /// <summary>True during southern spring and summer, when the dust gets up.</summary>
        public bool IsDustSeason
        {
            get { return SolOfYear >= DustSeasonStartSol && SolOfYear <= DustSeasonEndSol; }
        }

        /// <summary>
        /// Fraction of rated solar output the sky permits. A global storm can cut
        /// insolation to a fifth — which is exactly what killed Opportunity.
        /// </summary>
        public double SolarTransmission
        {
            get { return Math.Max(0.18, 1.0 - StormIntensity * 0.82); }
        }

        /// <summary>
        /// Extra power drawn keeping the colony warm, as a multiple of the baseline.
        /// Cold is not atmosphere; it is a bill.
        /// </summary>
        public double HeatingDemandMultiplier
        {
            get { return 1.0 + Math.Max(0.0, (MeanTemperatureC - TemperatureC) / DegreesToDouble); }
        }

        /// <summary>Advances one sol.</summary>
        public void Advance(int sol)
        {
            SolOfYear = (sol + LandingSolOfYear) % SolsPerMarsYear;

            TemperatureC = MeanTemperatureC + SeasonalSwingC * Warmth;

            if (StormSolsRemaining > 0)
            {
                StormSolsRemaining--;
                // Storms taper rather than switching off.
                if (StormSolsRemaining < 3) StormIntensity *= 0.6;
                if (StormSolsRemaining == 0) StormIntensity = 0.0;
            }
            else if (StormWarningSols > 0)
            {
                StormWarningSols--;
                if (StormWarningSols == 0) Arrive();
            }
            else
            {
                MaybeForecast();
            }

            // Wind rises with storms and with the season.
            double baseWind = 2.0 + (IsDustSeason ? 3.0 : 0.0);
            WindMetresPerSecond = Math.Round(baseWind + StormIntensity * 22.0 + _rng.NextDouble() * 3.0, 1);
        }

        private void MaybeForecast()
        {
            double chance = (IsDustSeason ? 0.03 : 0.003) * StormFrequencyMultiplier;
            if (_rng.NextDouble() >= chance) return;

            // You see it coming. That is the whole point.
            StormWarningSols = Math.Max(1, (int)Math.Round((3 + _rng.NextInt(0, 4)) * WarningMultiplier));
            _pendingIntensity = IsDustSeason
                ? 0.45 + _rng.NextDouble() * 0.5
                : 0.25 + _rng.NextDouble() * 0.3;
            _pendingDuration = IsDustSeason
                ? 6 + _rng.NextInt(0, 10)
                : 4 + _rng.NextInt(0, 6);
        }

        private double _pendingIntensity;
        private int _pendingDuration;

        private void Arrive()
        {
            StormIntensity = _pendingIntensity;
            StormSolsRemaining = _pendingDuration;
        }

        /// <summary>
        /// Forces a storm to be forecast. Exists for two real reasons, not just tests:
        /// a SCRIPTED FIRST STORM is how you teach the mechanic while the stakes are
        /// survivable, and a designer needs to be able to place one deliberately.
        ///
        /// It still announces itself — the warning is not skippable, because a storm
        /// that arrives unheralded is exactly the random punishment the design forbids.
        /// </summary>
        /// <summary>
        /// Puts back an in-progress or forecast storm. FOR PERSISTENCE ONLY.
        ///
        /// Without it, saving during a storm — or during the warning that precedes one —
        /// made the weather simply vanish on load, which is both a lost dramatic beat and a
        /// way to dodge every storm in the game by reloading.
        /// </summary>
        public void RestoreWeather(double intensity, int solsRemaining, int warningSols,
            double pendingIntensity, int pendingDuration)
        {
            StormIntensity = intensity;
            StormSolsRemaining = solsRemaining;
            StormWarningSols = warningSols;
            _pendingIntensity = pendingIntensity;
            _pendingDuration = pendingDuration;
        }

        /// <summary>Intensity of a forecast storm not yet arrived. Persistence reads this.</summary>
        public double PendingStormIntensity { get { return _pendingIntensity; } }

        /// <summary>Duration of a forecast storm not yet arrived. Persistence reads this.</summary>
        public int PendingStormDuration { get { return _pendingDuration; } }

        public void ForceStorm(double intensity, int durationSols, int warningSols = 3)
        {
            if (intensity <= 0.0 || durationSols <= 0) return;
            StormWarningSols = Math.Max(1, (int)Math.Round(warningSols * WarningMultiplier));
            _pendingIntensity = Math.Min(1.0, intensity);
            _pendingDuration = durationSols;
        }

        /// <summary>Short human-readable state, for the HUD.</summary>
        public string Conditions
        {
            get
            {
                if (IsStorming)
                    return "모래 폭풍  " + (StormIntensity * 100).ToString("F0") + "%  ("
                           + StormSolsRemaining + " sols)";
                if (StormWarningSols > 0)
                    return "폭풍 접근  " + StormWarningSols + " sols";
                return IsDustSeason ? "먼지 계절" : "clear";
            }
        }
    }

    public enum Season { Spring = 0, Summer = 1, Autumn = 2, Winter = 3 }
}
