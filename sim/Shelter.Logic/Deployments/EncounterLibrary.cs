using System.Collections.Generic;
using Shelter.Logic.Map;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Deployments
{
    /// <summary>
    /// Authored encounters. CONTENT, NOT CODE — this file is where the game gets
    /// longer, per the governing rule in §1. Every entry follows one shape:
    ///
    ///     a PUSH option — more reward, more oxygen, real risk
    ///     a CAUTIOUS option — less reward, cheap, safe
    ///     sometimes a TURN BACK option — bank everything now
    ///
    /// That shape is the press-your-luck engine. Keep it.
    /// </summary>
    public static class EncounterLibrary
    {
        private static Dictionary<ResourceKind, double> Reward(ResourceKind kind, double amount)
        {
            return new Dictionary<ResourceKind, double> { { kind, amount } };
        }

        public static Encounter DustSlope()
        {
            return new Encounter("dust_slope",
                "먼지가 막힌 비탈이 광맥을 향해 내려갑니다. 이곳 표토는 헐겁습니다.",
                new List<EncounterChoice>
                {
                    new EncounterChoice("곧장 내려갑니다. 빠르지만 발밑이 좋지 않습니다.",
                        oxygenCost: 18, successChance: 0.60, hoursCost: 12,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 22),
                        doseOnFailure: 4, injuresOnFailure: true),
                    new EncounterChoice("가장자리를 돌아갑니다. 느리지만 아무도 떨어지지 않습니다.",
                        oxygenCost: 30, successChance: 0.92, hoursCost: 42,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 12)),
                });
        }

        public static Encounter CollapsedLander()
        {
            return new Encounter("collapsed_lander",
                "수십 년 전에 내려앉은 보급 착륙선. 선체는 멀쩡합니다. 탱크는 아닐지도 모릅니다.",
                new List<EncounterChoice>
                {
                    new EncounterChoice("압력 용기를 잘라 엽니다.",
                        oxygenCost: 22, successChance: 0.55,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 34),
                        doseOnFailure: 9, injuresOnFailure: true),
                    new EncounterChoice("외부 패널만 떼어 냅니다.",
                        oxygenCost: 12, successChance: 0.90, hoursCost: 20,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 11)),
                    new EncounterChoice("사진만 찍고 돌아갑니다.",
                        oxygenCost: 4, successChance: 1.0, endsDeployment: true),
                });
        }

        public static Encounter SolarWarning()
        {
            // The solar particle event: real, and the best acute threat available
            // precisely because it comes with WARNING. Preparation must matter.
            return new Encounter("spe_warning",
                "통신이 폭발 경보를 전합니다. 입자는 한 시간 안에 닥칩니다.",
                new List<EncounterChoice>
                {
                    new EncounterChoice("측량을 마칩니다. 한 시간이면 됩니다.",
                        oxygenCost: 14, successChance: 0.45,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 26),
                        doseOnFailure: 38),
                    new EncounterChoice("로버에 숨어 지나가기를 기다립니다.",
                        oxygenCost: 26, successChance: 0.95, hoursCost: 40,
                        doseOnFailure: 8),
                    new EncounterChoice("중단하고 콜로니로 달려갑니다.",
                        oxygenCost: 8, successChance: 1.0, endsDeployment: true),
                });
        }

        public static Encounter IceShelf()
        {
            return new Encounter("ice_shelf",
                "지하 얼음이 조사 결과보다 얕습니다. 물이 아주 많습니다.",
                new List<EncounterChoice>
                {
                    new EncounterChoice("깊게 시추해 실을 수 있는 만큼 가져옵니다.",
                        oxygenCost: 24, successChance: 0.70,
                        rewardOnSuccess: Reward(ResourceKind.LifeSupport, 40),
                        doseOnFailure: 5),
                    new EncounterChoice("얕게 시료만 채취하고 전초기지 후보로 표시합니다.",
                        oxygenCost: 10, successChance: 0.95, hoursCost: 18,
                        rewardOnSuccess: Reward(ResourceKind.LifeSupport, 14)),
                });
        }

        /// <summary>
        /// Dark catches the team out. Not a threat that arrives — a CONSEQUENCE of
        /// having spent the day the way you did.
        /// </summary>
        public static Encounter Nightfall()
        {
            return new Encounter("nightfall",
                "해가 지평선에 걸렸고 기온은 벌써 떨어집니다. " +
                "한 시간 안에 영하 80도가 됩니다.",
                new List<EncounterChoice>
                {
                    new EncounterChoice("계속 작업합니다. 램프는 버틸 것입니다.",
                        oxygenCost: 20, successChance: 0.50, hoursCost: 30,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 28),
                        doseOnFailure: 3, injuresOnFailure: true),
                    new EncounterChoice("단단히 여미고 지금 돌아갑니다.",
                        oxygenCost: 8, successChance: 1.0, hoursCost: 10,
                        endsDeployment: true),
                });
        }

        public static Encounter NarrowFissure()
        {
            return new Encounter("fissure",
                "통로가 좁아집니다. 짐을 내려놓아야 지나갈 수 있습니다.",
                new List<EncounterChoice>
                {
                    new EncounterChoice("가장 작은 대원을 들여보냅니다.",
                        oxygenCost: 20, successChance: 0.50,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 30),
                        doseOnFailure: 6, injuresOnFailure: true),
                    new EncounterChoice("입구만 측량하고 물러납니다.",
                        oxygenCost: 9, successChance: 1.0,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 5)),
                });
        }

        /// <summary>
        /// Descent to a flight-only site. THE MOMENT THE HOPPER EARNS ITS FUEL —
        /// and the closest this game gets to piloting: a decision under pressure with
        /// real stakes, rather than a physics minigame that would cost a real-time 3D
        /// terrain renderer and throw out the pre-rendered art pipeline.
        /// </summary>
        public static Encounter Descent()
        {
            return new Encounter("descent",
                "지형 레이더 수치가 궤도 조사보다 나쁩니다. " +
                "주 착륙 지대에 바위 지대가 깔렸습니다.",
                new List<EncounterChoice>
                {
                    new EncounterChoice("그대로 주 지점으로 갑니다. 장비라면 버팁니다.",
                        oxygenCost: 10, successChance: 0.62,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 20),
                        doseOnFailure: 7, injuresOnFailure: true),
                    new EncounterChoice("4킬로미터 떨어진 대체 지점으로 돌립니다.",
                        oxygenCost: 28, successChance: 0.93,
                        rewardOnSuccess: Reward(ResourceKind.Materials, 8)),
                    new EncounterChoice("중단하고 콜로니로 돌아갑니다.",
                        oxygenCost: 6, successChance: 1.0, endsDeployment: true),
                });
        }

        // ---------------------------------------------------- scenes by place ---
        //
        // Every destination used to draw from the same three scenes, so by the third trip
        // there was nothing left to read (playtest, 2026-12-22). Each kind of place now has
        // its own pool, and what you can bring home depends on where you went.

        private static EncounterChoice Push(string text, double air, double odds, ResourceKind kind, double amount,
            double hours = 0, double dose = 4, bool hurts = true)
        {
            return new EncounterChoice(text, air, odds, hours, Reward(kind, amount), dose, hurts);
        }

        private static EncounterChoice Careful(string text, double air, double odds, ResourceKind kind, double amount,
            double hours)
        {
            return new EncounterChoice(text, air, odds, hours, Reward(kind, amount));
        }

        private static EncounterChoice Leave(string text)
        {
            return new EncounterChoice(text, oxygenCost: 5, successChance: 1.0, endsDeployment: true);
        }

        private static Encounter Scene(string id, string text, params EncounterChoice[] choices)
        {
            return new Encounter(id, text, choices);
        }

        private const ResourceKind Mats = ResourceKind.Materials, Water = ResourceKind.LifeSupport,
            Food = ResourceKind.Food, Fuel = ResourceKind.Fuel;

        private static Encounter[] IceScenes()
        {
            return new[]
            {
                IceShelf(),
                Scene("ice_scarp",
                    "밤새 절벽이 무너져 내렸습니다. 꼭대기에 파란 얼음이 드러났는데, 그 위가 안정적이지 않습니다.",
                    Push("올라가 새로 드러난 면을 잘라 냅니다.", 20, .58, Water, 46, 14),
                    Careful("아래에 떨어진 덩어리들을 처리합니다.", 16, .90, Water, 18, 34)),
                Scene("ice_brine",
                    "드릴이 젖은 채 올라옵니다. 압력이 걸린 염수이고, 비트가 얼어붙기 시작합니다.",
                    Push("계속 돌려 탱크를 모두 채웁니다.", 24, .55, Water, 52, 16, 5, false),
                    Careful("비트를 빼고 진흙을 담습니다.", 12, .94, Water, 15, 22),
                    Leave("드릴을 살리고 돌아갑니다.")),
                Scene("ice_hollow",
                    "로버 앞바퀴가 껍질을 뚫습니다. 발밑은 비어 있고 벽에는 얼음이 있습니다.",
                    Push("윈치로 누군가를 내려보냅니다.", 22, .60, Water, 44, 24),
                    Careful("천천히 빠져나와 가장자리를 채취합니다.", 14, .92, Water, 12, 28)),
            };
        }

        private static Encounter[] OreScenes()
        {
            return new[]
            {
                DustSlope(),
                Scene("ore_seam",
                    "머리 높이로 절벽을 따라 검은 광맥이 이어집니다. 그 위 암반은 완전히 갈라져 있습니다.",
                    Push("밑을 파 들어갑니다. 좋은 광석은 안쪽에 있습니다.", 20, .57, Mats, 36, 18),
                    Careful("이미 떨어진 것만 챙깁니다.", 14, .92, Mats, 14, 30)),
                Scene("ore_boulders",
                    "충돌 직후의 철 바위가 널려 있습니다. 제일 좋은 것은 로버 무게의 절반입니다.",
                    Push("통째로 윈치로 끌어 올립니다.", 14, .62, Mats, 30, 26, 0),
                    Careful("쪼개서 조각으로 나릅니다.", 28, .90, Mats, 20, 36)),
                Scene("ore_dustbowl",
                    "측량 말뚝이 밀가루처럼 고운 먼지 웅덩이에 박혀 있습니다. 깊이를 알 수 없습니다.",
                    Push("로프를 매고 걸어 들어갑니다.", 22, .60, Mats, 32, 20),
                    Careful("장대로 가장자리를 찔러 봅니다.", 18, .93, Mats, 11, 34),
                    Leave("표시만 하고 돌아갑니다.")),
            };
        }

        private static Encounter[] WreckScenes()
        {
            return new[]
            {
                CollapsedLander(),
                Scene("wreck_battery",
                    "세월이 지나도 전력부는 아직 살아 있습니다. 누가 건드리지 않았다면 좋은 전지입니다.",
                    Push("뜨거울 때 전지 팩을 통째로 뽑습니다.", 16, .58, Mats, 36, 14, 0),
                    Careful("먼저 방전시킨 뒤 뜯어냅니다.", 18, .92, Mats, 16, 44)),
                Scene("wreck_tanks", "추진제 탱크 두 개가 선체 밖에 있습니다. 하나는 햇볕에 달아오르며 딱딱 소리를 냅니다.",
                    Push("가득 찬 쪽에서 뽑아냅니다.", 18, .60, Fuel, 34, 16, 3),
                    Careful("차가운 쪽을 비웁니다.", 14, .93, Fuel, 13, 26)),
                Scene("wreck_galley", "화물 고리는 찌그러졌지만 뒤쪽 식량 보관함은 밀봉된 것 같습니다.",
                    Push("고리를 잘라 지나갑니다.", 22, .60, Food, 40, 20),
                    Careful("손을 뻗어 가까운 보관함만 가져옵니다.", 12, .92, Food, 14, 18)),
                Scene("wreck_log",
                    "비행 기록 장치는 지붕을 받치는 보 아래 제자리에 있습니다.",
                    Push("보를 들어 올려 항전 장비까지 가져갑니다.", 20, .55, Mats, 40, 24),
                    Careful("밖에서 기록 장치만 잘라 냅니다.", 20, .94, Mats, 12, 36),
                    Leave("그대로 두고 갑니다.")),
            };
        }

        private static Encounter[] CacheScenes()
        {
            return new[]
            {
                Scene("pod_chute",
                    "낙하산이 아직 붙어 있고 바람이 계속 부풀립니다. 그때마다 포드가 흔들립니다.",
                    Push("달려가 줄을 자릅니다.", 10, .64, Mats, 22, 6, 0),
                    Careful("바람이 잦아들기를 기다립니다.", 14, .95, Mats, 10, 46)),
                Scene("pod_hatch", "옆으로 넘어져 해치가 아래로 깔렸습니다.",
                    Push("아래를 파 들어갑니다.", 24, .62, Food, 32, 20, 0),
                    Careful("대신 반대편 패널을 풀어 냅니다.", 20, .93, Food, 14, 34)),
                Scene("pod_scatter",
                    "내려오다 화물칸이 갈라졌습니다. 상자가 1킬로미터에 걸쳐 흩어져 있고, 빛이 관건입니다.",
                    Push("흩어져 닥치는 대로 챙깁니다.", 26, .64, Mats, 34, 24),
                    Careful("함께 다니며 가까운 것만 챙깁니다.", 14, .95, Mats, 15, 24)),
                Scene("pod_leak", "착륙 탱크 하나가 새고 있습니다. 서리가 화물 쪽으로 번집니다.",
                    Push("손으로 밸브를 잠그고 연료를 지킵니다.", 16, .60, Fuel, 32, 10, 0),
                    Careful("화물을 옮기고 새게 둡니다.", 18, .95, Mats, 12, 24)),
            };
        }

        private static Encounter[] CaveScenes()
        {
            return new[]
            {
                NarrowFissure(),
                Scene("cave_skylight",
                    "앞쪽 천장이 더 무너져 있습니다. 햇빛 한 줄기, 긴 낙차, 바닥에 뭔가 희끄무레한 것.",
                    Push("로프로 내려갑니다.", 26, .56, Water, 42, 22),
                    Careful("카메라와 삽을 내려보냅니다.", 14, .93, Water, 12, 28)),
                Scene("cave_floor", "발밑 바닥이 텅 빈 소리를 냅니다.",
                    Push("뚫고 들어갑니다. 아래 용암 속에 금속이 있습니다.", 20, .58, Mats, 36, 18),
                    Careful("벽을 따라가며 시료만 떼어 냅니다.", 18, .94, Mats, 14, 26)),
                Scene("cave_dark", "400미터 들어가자 무전이 조용해집니다. 통로는 계속 이어집니다.",
                    Push("선을 깔고 계속 갑니다.", 28, .60, Mats, 38, 26, 0),
                    Careful("마지막으로 신호가 잡힌 곳에서 돌아섭니다.", 12, .96, Mats, 9, 16),
                    Leave("교신이 끊기면 안 됩니다. 귀환.")),
            };
        }

        private static Encounter[] RidgeScenes()
        {
            return new[]
            {
                Scene("ridge_scree",
                    "마지막 100미터는 간신히 버티는 각도의 헐거운 자갈밭입니다.",
                    Push("안테나를 업고 곧장 올라갑니다.", 18, .64, Mats, 20, 12),
                    Careful("지그재그로 길을 냅니다.", 26, .95, Mats, 8, 38)),
                Scene("ridge_gust", "능선에는 기댈 수 있을 만큼 바람이 붑니다. 안테나가 날아가려 합니다.",
                    Push("더 나빠지기 전에 지금 세웁니다.", 14, .62, Mats, 22, 8),
                    Careful("엎드려 바람이 잦아들기를 기다립니다.", 20, .94, Mats, 9, 40)),
                Scene("ridge_vein", "여기서 내려다보니 다음 비탈을 가로지르는 밝은 광맥이 보입니다.",
                    Push("내려가서 조금 캡니다.", 22, .60, Mats, 32, 22),
                    Careful("나중을 위해 사진만 찍습니다.", 8, .98, Mats, 4, 10)),
                Scene("ridge_probe",
                    "꼭대기 바위틈에 옛 기상 탐침이 끼어 있고, 패널이 아직 해를 따라 기웁니다.",
                    Push("한 덩어리로 지레로 떼어 냅니다.", 16, .60, Mats, 28, 14, 0),
                    Careful("풀리는 나사만 풉니다.", 20, .93, Mats, 13, 30)),
            };
        }

        private static Encounter[] StrangeScenes()
        {
            return new[]
            {
                Scene("strange_edge", "모서리가 있습니다. 이곳 어느 것에도 모서리가 없습니다. 먼지도 앉지 않습니다.",
                    Push("만져 봅니다.", 14, .50, Mats, 40, 8, 26, false),
                    Careful("모든 계측기를 켜고 주위를 돕니다.", 24, .92, Mats, 12, 38),
                    Leave("위치를 기록하고 떠납니다.")),
                Scene("strange_hum",
                    "슈트 히터가 한꺼번에 켜집니다. 표면 가까이라 땅이 따뜻합니다.",
                    Push("따뜻한 땅을 시추합니다.", 22, .54, Water, 50, 18, 20, false),
                    Careful("센서를 두고 물러납니다.", 16, .95, Mats, 10, 22)),
                Scene("strange_track",
                    "얕은 구덩이가 일직선으로 이어지고, 간격이 모두 똑같습니다.",
                    Push("따라갑니다.", 28, .56, Mats, 44, 34, 8),
                    Careful("하나만 파 보고 더는 가지 않습니다.", 14, .95, Mats, 12, 24)),
            };
        }

        /// <summary>The transmission itself. The far end of the map, and of the story.</summary>
        public static Encounter TheSignal()
        {
            return Scene("the_signal",
                "반송파가 이빨에 느껴질 만큼 강합니다. 분화구 중앙에 작은 안테나가 있고, " +
                "손으로 만든 것이며 옆에 땅을 파 만든 은신처가 있습니다. 누군가 여기 살았습니다.",
                Push("은신처를 엽니다.", 18, .70, Mats, 60, 14, 0, false),
                Careful("먼저 같은 주파수로 응답합니다.", 12, .97, Mats, 25, 20));
        }

        /// <summary>Trouble that belongs to the journey rather than the place.</summary>
        private static Encounter[] RoadScenes()
        {
            return new[]
            {
                SolarWarning(),
                Scene("road_front",
                    "먼지 벽이 지평선을 넘어옵니다. 아래는 갈색, 위는 분홍입니다.",
                    Push("닥칠 때까지 계속 작업합니다.", 16, .52, Mats, 28, 16, 2),
                    new EncounterChoice("바람을 정면으로 두고 버팁니다.", 22, .95, 44),
                    Leave("폭풍보다 먼저 달려 돌아갑니다.")),
                Scene("road_seal",
                    "누군가의 슈트가 압력을 잃고 있습니다. 천천히. 수리 키트는 딱 이 상황을 위한 한 번짜리입니다.",
                    Push("때우고 계속 갑니다.", 20, .66, Mats, 24, 12, 0),
                    new EncounterChoice("로버로 바꿔 태우고 인원이 모자란 채 마칩니다.", 24, .94, 34),
                    Leave("모두 들어옵니다. 귀환.")),
                Scene("road_wheel", "바퀴 모터가 고착됐습니다. 로버는 갈 수 있지만 좋아하지는 않을 것입니다.",
                    Push("여기서 모터를 뜯어 챙깁니다.", 22, .60, Mats, 26, 30, 0),
                    new EncounterChoice("바퀴를 고정하고 끌고 갑니다.", 12, .92, 36)),
            };
        }

        private static Encounter[] PoolFor(MapSiteKind kind)
        {
            switch (kind)
            {
                case MapSiteKind.IceDeposit: return IceScenes();
                case MapSiteKind.OreDeposit:
                case MapSiteKind.RareMetals: return OreScenes();
                case MapSiteKind.Wreck: return WreckScenes();
                case MapSiteKind.SupplyDrop:
                case MapSiteKind.PreDeployedCache: return CacheScenes();
                case MapSiteKind.LavaTube: return CaveScenes();
                case MapSiteKind.HighGround: return RidgeScenes();
                default: return StrangeScenes();
            }
        }

        private static void Draw(List<Encounter> into, Encounter[] pool, int count, IRandomSource rng)
        {
            List<Encounter> left = new List<Encounter>(pool);
            for (int i = 0; i < count && left.Count > 0; i++)
            {
                int pick = rng.NextInt(0, left.Count);
                into.Add(left[pick]);
                left.RemoveAt(pick);
            }
        }

        /// <summary>
        /// Builds an encounter run for a site: scenes that belong to the place, then trouble
        /// on the way. Deeper rings get more, so the far map is a longer press-your-luck
        /// chain as well as a richer one.
        /// </summary>
        public static List<Encounter> For(MapSite site, IRandomSource rng)
        {
            List<Encounter> run = new List<Encounter>();

            // Looking at ground, knocking on a door or opening a box is not an adventure in itself.
            if (site.Kind == MapSiteKind.BaseSpot || site.Kind == MapSiteKind.Settlement || site.Kind == MapSiteKind.Box)
            {
                if (site.Ring >= 2) Draw(run, RoadScenes(), 1, rng);
                return run;
            }

            // Getting there is the hard part when there is no road.
            if (site.RequiresFlight) run.Add(Descent());

            Draw(run, PoolFor(site.Kind), site.Ring >= 4 ? 3 : 2, rng);

            // Distance means exposure.
            if (site.Ring >= 2) Draw(run, RoadScenes(), 1, rng);

            // The further out, the likelier the day runs out before the work does.
            if (site.Ring >= 3) run.Add(Nightfall());

            // Nothing after this one could matter.
            if (site.Kind == MapSiteKind.SignalSource)
            {
                run.RemoveAll(e => e.Id == "nightfall" || e.Id == "strange_track");
                run.Add(TheSignal());
            }
            return run;
        }
    }
}
