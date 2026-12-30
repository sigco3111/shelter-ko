using System.Collections.Generic;

namespace Shelter.Logic.Map
{
    /// <summary>
    /// One comparable line on a site-selection screen.
    ///
    /// A RATING, NOT A NUMBER. Nobody chooses a colony site by reading
    /// "solarMultiplier: 0.82" — they read "Solar: weak" and understand it. The
    /// raw multiplier stays available for anyone who wants it, but the rating is
    /// what the screen shows.
    /// </summary>
    public sealed class BriefingLine
    {
        public BriefingLine(string label, int rating, string verdict, bool higherIsBetter = true)
        {
            Label = label;
            Rating = rating;
            Verdict = verdict;
            HigherIsBetter = higherIsBetter;
        }

        public string Label { get; }

        /// <summary>0..4. Always oriented so MORE IS BETTER FOR THE PLAYER.</summary>
        public int Rating { get; }

        /// <summary>The word a person actually reads — "weak", "abundant", "severe".</summary>
        public string Verdict { get; }

        public bool HigherIsBetter { get; }

        /// <summary>Renders as a bar, for a console or a quick UI.</summary>
        public string Bar
        {
            get
            {
                string s = "";
                for (int i = 0; i < 4; i++) s += i < Rating ? "#" : ".";
                return s;
            }
        }
    }

    /// <summary>
    /// The player-facing summary of a landing site.
    ///
    /// This is the first real decision in the game, so it has to be legible AND
    /// honest: every site shows something it is bad at. The comparison is only
    /// meaningful if the costs are as visible as the advantages.
    /// </summary>
    public static class SiteBriefing
    {
        public static IReadOnlyList<BriefingLine> For(LandingSite site)
        {
            List<BriefingLine> lines = new List<BriefingLine>();

            lines.Add(Band("착륙 안전성", 1.0 - site.DescentRisk,
                0.55, 0.72, 0.85, "treacherous", "risky", "manageable", "safe"));

            lines.Add(Band("햇빛", site.SolarMultiplier,
                0.80, 0.90, 1.05, "poor", "weak", "good", "excellent"));

            // Inverted: less dust is better for the player.
            lines.Add(Band("깨끗한 공기", 2.0 - site.DustMultiplier,
                0.60, 0.90, 1.10, "choking", "dusty", "fair", "clear"));

            lines.Add(Band("잔잔한 하늘", 2.0 - site.StormMultiplier,
                0.45, 0.95, 1.15, "폭풍의 나라", "불안정", "안정", "잔잔함"));

            lines.Add(Band("광석 풍부도", site.YieldMultiplier,
                0.90, 1.05, 1.25, "buried", "average", "rich", "exceptional"));

            double water = site.TerrainWeights.ContainsKey(TerrainKind.PolarMargin)
                ? site.TerrainWeights[TerrainKind.PolarMargin]
                  + site.TerrainWeights[TerrainKind.CraterField] * 0.5
                : 0.0;
            lines.Add(Band("주변 물", water,
                0.08, 0.18, 0.30, "none", "scarce", "present", "abundant"));

            lines.Add(Band("연료 생산", site.IsruEfficiency,
                0.75, 1.0, 1.2, "starved", "limited", "steady", "plentiful"));

            // Inverted: less dose is better.
            lines.Add(Band("방사선 차폐", 2.0 - site.RadiationShielding,
                0.75, 0.95, 1.15, "exposed", "thin", "decent", "sheltered"));

            lines.Add(Band("보급 거리", 3 - site.SupplyDropRingBonus,
                1.5, 2.5, 3.0, "외딴 곳", "먼 곳", "가까운 곳", "문 앞"));

            return lines;
        }

        /// <summary>
        /// Buckets a value into a 0..4 rating with a word attached. Thresholds are
        /// ascending; the four verdicts describe the bands from worst to best.
        /// </summary>
        private static BriefingLine Band(string label, double value,
            double t1, double t2, double t3,
            string worst, string poor, string good, string best)
        {
            if (value < t1) return new BriefingLine(label, 1, worst);
            if (value < t2) return new BriefingLine(label, 2, poor);
            if (value < t3) return new BriefingLine(label, 3, good);
            return new BriefingLine(label, 4, best);
        }

        /// <summary>
        /// True when a site shows at least one genuine weakness. If this ever returns
        /// false the site has stopped being a choice and become the right answer.
        /// </summary>
        public static bool ShowsARealCost(LandingSite site)
        {
            foreach (BriefingLine line in For(site))
                if (line.Rating <= 2) return true;
            return false;
        }
    }
}
