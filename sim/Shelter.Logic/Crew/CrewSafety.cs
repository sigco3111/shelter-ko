namespace Shelter.Logic.Crew
{
    /// <summary>
    /// The autopilot's self-preservation rules, as pure functions over the situation.
    ///
    /// These are the decisions a competent colonist makes without being asked. They
    /// live here rather than inside the tick so they can be reasoned about and tested
    /// directly — and so the UI can explain a refusal in the same words the sim used.
    /// </summary>
    public static class CrewSafety
    {
        /// <summary>Dose at which the autopilot stops volunteering anyone for outside work.</summary>
        public const double DoseCautionMsv = 400.0;

        /// <summary>Hours of daylight the autopilot wants in hand before starting outside work.</summary>
        public const double DaylightMarginHours = 2.0;

        /// <summary>
        /// Should this crew member be outside at all right now?
        /// </summary>
        /// <param name="posture">How much risk the player has authorised.</param>
        /// <param name="isStorming">A dust storm is on top of the colony now.</param>
        /// <param name="stormIntensity">0..1. Even <see cref="RiskPosture.Press"/> comes in above 0.5.</param>
        /// <param name="stormWarningSols">Sols until a forecast storm lands; 0 means none forecast.</param>
        /// <param name="daylightHours">Hours of light left in the sol.</param>
        /// <param name="shelterInReach">A manned installation is close enough to reach.</param>
        /// <param name="doseMSv">Cumulative dose.</param>
        /// <param name="reason">Why not, in the words the UI should use.</param>
        public static bool WillWorkOutside(
            RiskPosture posture,
            bool isStorming,
            double stormIntensity,
            int stormWarningSols,
            double daylightHours,
            bool shelterInReach,
            double doseMSv,
            out string reason)
        {
            // A storm overhead ends the argument at every posture except a mild one
            // under Press — you cannot see your own hand out there.
            if (isStorming)
            {
                bool workable = posture == RiskPosture.Press && stormIntensity <= 0.5;
                if (!workable)
                {
                    reason = "모래 폭풍";
                    return false;
                }
            }

            // A forecast is a reason to finish up, not a reason to be out starting.
            if (stormWarningSols > 0 && posture == RiskPosture.Cautious)
            {
                reason = "폭풍 예보";
                return false;
            }

            // Darkness is the second clock. Being caught out after dark without shelter
            // is the cold-injury case, so the autopilot leaves itself a margin.
            if (daylightHours < DaylightMarginHours)
            {
                bool canPressOn = posture == RiskPosture.Press && shelterInReach;
                if (!canPressOn)
                {
                    reason = shelterInReach ? "nightfall" : "해질녘, 닿는 대피소 없음";
                    return false;
                }
            }

            // The autopilot will not spend somebody's remaining lifetime dose for them.
            // The player can; that is a decision, and it should feel like one.
            if (doseMSv >= DoseCautionMsv && posture != RiskPosture.Press)
            {
                reason = "방사선 피폭";
                return false;
            }

            reason = null;
            return true;
        }
    }
}
