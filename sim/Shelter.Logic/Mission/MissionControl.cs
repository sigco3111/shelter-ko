using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Mission
{
    /// <summary>
    /// The opening act: land, survive, and get a signal home.
    ///
    /// The objectives are deliberately ordered by DEPENDENCY, not by difficulty.
    /// Power first because nothing else runs without it; then the water loop, because
    /// that is the clock you are racing; then food, because rations run out; then the
    /// dish, because it needs the other three to be standing before you can spare the
    /// power and the hands.
    ///
    /// Nobody is told this order. It is simply the only one that works, which is what
    /// makes it a tutorial that never announces itself.
    /// </summary>
    public sealed class MissionControl
    {
        private static bool HasWorking(MarsColony c, ModuleType type)
        {
            return c.Modules.Any(m => m.Definition.Type == type && m.IsOperational);
        }

        private static bool HasWorkingAndStaffed(MarsColony c, ModuleType type)
        {
            return c.Modules.Any(m => m.Definition.Type == type
                                      && m.IsOperational
                                      && m.StaffingFraction > 0.0);
        }

        /// <summary>The blackout objectives, in dependency order.</summary>
        public static IReadOnlyList<Objective> BlackoutObjectives
        {
            get
            {
                return new[]
                {
                    new Objective("power", "태양광 패널 세우기",
                        "이것 없이는 아무것도 돌아가지 않습니다. 하강 단계의 전지는 " +
                        "일주일도 못 갑니다.",
                        c => HasWorking(c, ModuleType.Generator), "build"),

                    new Objective("water", "물 순환 고리 완성",
                        "가져온 물이 전부입니다. 재순환기는 물을 만드는 것이 아니라 " +
                        "잃지 않게 막아 줍니다.",
                        c => HasWorking(c, ModuleType.LifeSupport), "build"),

                    new Objective("food", "작물 기르기",
                        "식량은 한정되어 있고 다음 배는 아주 멉니다. " +
                        "무언가 자라려면 누군가 온실에 있어야 합니다.",
                        c => HasWorkingAndStaffed(c, ModuleType.Greenhouse), "crew"),

                    new Objective("site", "높은 곳 찾기",
                        "기지의 안테나는 높은 곳에 중계 기둥이 없으면 지평선 너머 지구를 " +
                        "볼 수 없습니다. 지도에 능선이 있습니다. 누군가를 보내 조사하세요.",
                        c => c.HasTransmissionSite, "map"),

                    new Objective("comms", "지구와 교신",
                        "통신 안테나를 지으세요. 완성되기 전까지 지구에서는 이 착륙이 " +
                        "성공했는지 알 수 없습니다. 아무도 보낼 줄 모르니 아무것도 오지 않습니다.",
                        c => HasWorking(c, ModuleType.CommsArray), "build"),
                };
            }
        }

        /// <summary>
        /// The second act, once Earth is listening: stop depending on what you landed with,
        /// get further out, grow, and find out who else is transmitting. In play the goals
        /// simply stopped at first contact, on sol 7.
        /// </summary>
        public static IReadOnlyList<Objective> SettlementObjectives
        {
            get
            {
                return new[]
                {
                    new Objective("ice", "물 공급원 확보",
                        "순환은 언제나 샙니다. 지도에서 얼음을 찾아 그 위에 얼음 광산을 짓고 " +
                        "두 사람에게 전초기지 근무를 주세요. 재순환기를 업그레이드해 누수를 " +
                        "반으로 줄여도 됩니다.",
                        c => c.Outposts.Any(o => o.StaffingFraction > 0.0
                                 && o.Definition.ProductionPerSol.ContainsKey(ResourceKind.LifeSupport))
                             || c.WaterRecoveryRate >= WaterRecovery.Tier2, "map"),

                    new Objective("robots", "두 번째 로봇 만들기",
                        "로봇 격납고에서 로봇을 만들고 충전합니다. 로봇에게 필요한 것은 전력뿐입니다.",
                        c => c.Humanoids.Count() >= 2, "build"),

                    new Objective("bay", "차량고 짓기",
                        "로버로는 한계가 있습니다. 더 좋은 것은 지붕 아래에서 조립해야 합니다.",
                        c => c.HasOperationalVehicleBay || c.Vehicle.CanFly, "build"),

                    new Objective("hopper", "호퍼 건조",
                        "날아갑니다. 연료를 훨씬 많이 쓰는 대신 협곡 바닥과 먼 고리가 열립니다. " +
                        "차량고가 돌아가면 건설 목록 맨 아래에서 찾을 수 있습니다.",
                        c => c.Vehicle.CanFly, "build"),

                    new Objective("twelve", "열두 명",
                        "사람과 로봇을 합쳐서. 지구에서 오는 포드마다 로봇 한 대 분량의 부품이 " +
                        "들어 있습니다.",
                        c => c.LivingCrew.Count() >= 12, "crew"),

                    new Objective("signal", "송신자를 찾아내기",
                        "지도 저 끝에서 당신이 내리기 전부터 무언가가 신호를 보내고 있습니다. " +
                        "통신 안테나를 업그레이드해 위치를 듣고, 호퍼로 그곳까지 날아가세요. " +
                        "연료가 132 드는데, 거의 한 탱크 분량입니다.",
                        SignalFound, "map"),
                };
            }
        }

        /// <summary>True once somebody has stood at the source of the transmission.</summary>
        public static bool SignalFound(MarsColony colony)
        {
            return colony.Map.Sites.Any(s => s.Kind == Map.MapSiteKind.SignalSource
                && (s.State == Map.MapSiteState.Surveyed || s.State == Map.MapSiteState.Exploited));
        }

        /// <summary>The goals for the act the colony is in.</summary>
        public static IReadOnlyList<Objective> CurrentObjectives(MarsColony colony)
        {
            return colony.Phase == MissionPhase.Blackout ? BlackoutObjectives : SettlementObjectives;
        }

        /// <summary>Objectives still outstanding, in order. Empty means contact is possible.</summary>
        public static IReadOnlyList<Objective> Outstanding(MarsColony colony)
        {
            return BlackoutObjectives.Where(o => !o.IsMet(colony)).ToList();
        }

        /// <summary>
        /// The next thing to do. THE COMPULSION LOOP NEEDS A VISIBLE NEXT GOAL (§3),
        /// and during the prologue this is it.
        /// </summary>
        public static Objective NextObjective(MarsColony colony)
        {
            return Outstanding(colony).FirstOrDefault();
        }

        /// <summary>True when every blackout objective is satisfied.</summary>
        public static bool CanEstablishContact(MarsColony colony)
        {
            return Outstanding(colony).Count == 0;
        }

        /// <summary>Progress through the prologue, 0..1, for a bar the player can watch.</summary>
        public static double BlackoutProgress(MarsColony colony)
        {
            int total = BlackoutObjectives.Count;
            if (total == 0) return 1.0;
            return (total - Outstanding(colony).Count) / (double)total;
        }
    }
}
