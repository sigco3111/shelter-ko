using System.Collections.Generic;

namespace Shelter.Logic.Map
{
    /// <summary>
    /// Where on Mars the colony actually is.
    ///
    /// REAL PLACES, AND THE SCALE IS WHY THIS EXISTS. The map covers roughly 250 km.
    /// Valles Marineris is 4,000 km long; Olympus Mons is 600 km across and some
    /// 1,600 km from the canyon. No colony reaches all of them, so scattering
    /// landmarks across one local map would be a lie.
    ///
    /// Instead you pick a real region and the local terrain follows from it. Each
    /// start plays differently because the geology genuinely differs — replayability
    /// out of a data table rather than a system.
    /// </summary>
    public sealed class LandingSite
    {
        public LandingSite(
            string id, string name, string blurb,
            double elevationKm,
            IDictionary<TerrainKind, double> terrainWeights,
            string landmark,
            double solarMultiplier = 1.0,
            double dustMultiplier = 1.0,
            double stormMultiplier = 1.0,
            double yieldMultiplier = 1.0,
            int supplyDropRingBonus = 0,
            double surfacePressurePa = 610.0,
            double dustDevilChance = 0.0,
            double stormWarningMultiplier = 1.0,
            string advantage = "", string cost = "",
            double waterLossMultiplier = 1.0,
            int defence = 0, double buildEffort = 1.0)
        {
            Id = id;
            Name = name;
            Blurb = blurb;
            ElevationKm = elevationKm;
            TerrainWeights = new Dictionary<TerrainKind, double>(terrainWeights);
            Landmark = landmark;
            SolarMultiplier = solarMultiplier;
            DustMultiplier = dustMultiplier;
            StormMultiplier = stormMultiplier;
            YieldMultiplier = yieldMultiplier;
            SupplyDropRingBonus = supplyDropRingBonus;
            SurfacePressurePa = surfacePressurePa;
            DustDevilChance = dustDevilChance;
            StormWarningMultiplier = stormWarningMultiplier;
            Advantage = advantage;
            Cost = cost;
            WaterLossMultiplier = waterLossMultiplier;
            Defence = defence; BuildEffort = buildEffort;
        }

        /// <summary>0 open ground .. 3 a fortress. Rough country is hard to live in and hard to attack.</summary>
        public int Defence { get; }

        /// <summary>Work to put up a building here, against flat ground.</summary>
        public double BuildEffort { get; }

        public string Id { get; }
        public string Name { get; }
        public string Blurb { get; }

        /// <summary>
        /// Elevation relative to the Mars datum, km. LOW IS GOOD: more atmosphere
        /// overhead means better aerobraking and a gentler descent, which is precisely
        /// why real missions favour the northern lowlands and Hellas.
        /// </summary>
        public double ElevationKm { get; }

        /// <summary>What terrain this region tends to produce.</summary>
        public Dictionary<TerrainKind, double> TerrainWeights { get; }

        /// <summary>The named feature on the horizon. Flavour, and orientation.</summary>
        public string Landmark { get; }

        /// <summary>
        /// Solar yield relative to the datum. Altitude means LESS air overhead to
        /// scatter and absorb sunlight, so Tharsis actually collects more; high
        /// latitude means a lower sun angle, so the northern plains collect less.
        /// </summary>
        public double SolarMultiplier { get; }

        /// <summary>
        /// How readily dust settles here. A deep basin is a dust trap — Hellas
        /// collects what the rest of the hemisphere throws up.
        /// </summary>
        public double DustMultiplier { get; }

        /// <summary>Regional storm frequency. The southern basins are where they start.</summary>
        public double StormMultiplier { get; }

        /// <summary>
        /// How rich the local rock is. Canyon country exposes deep strata; a
        /// sedimentary basin has its useful minerals buried under kilometres of fill.
        /// </summary>
        public double YieldMultiplier { get; }

        /// <summary>
        /// Extra rings out that Earth's supply pods come down.
        ///
        /// Landing a pod accurately needs atmosphere to brake against and open ground
        /// to hit. Thin air over Tharsis and broken canyon country both push the
        /// landing ellipse outward, so aid arrives FURTHER AWAY and costs more to
        /// fetch. Hellas, with the thickest air on the planet, gets the tightest drops.
        /// </summary>
        public int SupplyDropRingBonus { get; }

        /// <summary>
        /// Surface atmospheric pressure, pascals. Mars averages about 610; HELLAS IS
        /// THE HIGHEST ON THE PLANET at roughly 1155, which is the one place where
        /// liquid water is briefly stable. Tharsis, six kilometres up, sees a third
        /// of that.
        ///
        /// One number doing two jobs — see <see cref="RadiationShielding"/> and
        /// <see cref="IsruEfficiency"/>.
        /// </summary>
        public double SurfacePressurePa { get; }

        /// <summary>
        /// Dose relative to the Martian average. AIR IS SHIELDING: twice the
        /// atmospheric column overhead is measurably less radiation reaching the
        /// ground. Crew in Hellas age slower than crew on Tharsis, which is a serious
        /// hidden advantage for the dust trap and a hidden cost for the sunny flank.
        /// </summary>
        public double RadiationShielding
        {
            get { return System.Math.Max(0.55, System.Math.Min(1.35, 610.0 / SurfacePressurePa)); }
        }

        /// <summary>
        /// Sabatier throughput relative to average. The reactor needs CO2, and more
        /// pressure means more CO2 per unit volume — so less compression work for the
        /// same methane. Cheap fuel down in the basin, expensive fuel up the mountain.
        /// </summary>
        public double IsruEfficiency
        {
            get { return System.Math.Max(0.6, System.Math.Min(1.5, SurfacePressurePa / 610.0)); }
        }

        /// <summary>
        /// Per-sol chance a dust devil crosses the array and CLEANS IT, for free.
        ///
        /// Not invented: both Spirit and Opportunity received unexpected "cleaning
        /// events" from passing dust devils, and they extended those missions by
        /// years. Some regions get far more of them than others.
        /// </summary>
        public double DustDevilChance { get; }

        /// <summary>
        /// How fast the water loop leaks here. "No ice, every drop is hauled" was only ever a
        /// line on the landing card: the site started with the same water as any other and
        /// could sit untouched for 150 sols without losing any.
        /// </summary>
        public double WaterLossMultiplier { get; }

        /// <summary>
        /// How much of the normal storm warning this site gets. YOU CANNOT SEE THE SKY
        /// FROM THE BOTTOM OF A CANYON — Melas gets roughly half the notice everyone
        /// else does, which turns its isolation into real tension.
        /// </summary>
        public double StormWarningMultiplier { get; }

        /// <summary>One line on what this site gives you.</summary>
        public string Advantage { get; }

        /// <summary>One line on what it takes. EVERY SITE TAKES SOMETHING.</summary>
        public string Cost { get; }

        /// <summary>
        /// Landing difficulty from elevation alone. Thin air over Tharsis is a real
        /// problem — there is less atmosphere to slow you down.
        /// </summary>
        public double DescentRisk
        {
            get { return System.Math.Max(0.0, (ElevationKm + 8.0) / 30.0); }
        }
    }

    /// <summary>The available starts. Content, not code.</summary>
    public static class LandingSites
    {
        private static Dictionary<TerrainKind, double> W(
            double plain, double highland, double volcanic, double canyon, double crater, double ice)
        {
            return new Dictionary<TerrainKind, double>
            {
                { TerrainKind.Plain, plain },
                { TerrainKind.Highland, highland },
                { TerrainKind.VolcanicField, volcanic },
                { TerrainKind.Canyon, canyon },
                { TerrainKind.CraterField, crater },
                { TerrainKind.PolarMargin, ice }
            };
        }

        /// <summary>
        /// The northern lowlands. Salvage and safe landings — but weak sun and poor rock.
        /// </summary>
        public static readonly LandingSite UtopiaPlanitia = new LandingSite(
            "utopia", "유토피아 플라니티아",
            "북쪽 저지대. 평평하고 낮고 먼지에 파묻혀 있습니다. 인류가 화성에 내려놓은 거의 " +
            "모든 것이 이런 곳에 내려앉은 이유입니다. 공기가 짙고 땅이 평탄해 짓기 쉽고, " +
            "오래된 장비가 아주 많습니다.",
            elevationKm: -4.5,
            W(plain: 0.50, highland: 0.10, volcanic: 0.04, canyon: 0.02, crater: 0.22, ice: 0.12),
            landmark: "바이킹 2호의 하강 단계, 동쪽 어딘가",
            // High latitude: a low sun angle all year. It is a sedimentary basin, so
            // the useful rock is buried under kilometres of fill.
            solarMultiplier: 0.82, dustMultiplier: 1.05, stormMultiplier: 0.9,
            yieldMultiplier: 0.85, supplyDropRingBonus: 0,
            surfacePressurePa: 700, dustDevilChance: 0.055, stormWarningMultiplier: 1.0,
            advantage: "곳곳에 인양할 것이 있고 착륙이 순탄하며 땅이 평평합니다. " +
                       "지구가 거의 문 앞까지 포드를 내려놓을 수 있습니다.",
            cost: "이렇게 북쪽은 햇빛이 약하고 광물이 묻혀 있습니다. 초반은 인양으로 " +
                  "초반을 버티게 하고, 그러다 멈춥니다.");

        /// <summary>
        /// The deepest ground on Mars. Gentlest landings and ice — and a dust trap.
        /// </summary>
        public static readonly LandingSite HellasPlanitia = new LandingSite(
            "hellas", "헬라스 플라니티아",
            "행성에서 가장 큰 충돌 분지의 바닥이자 화성에서 가장 낮은 땅. 어디보다 공기가 짙고, " +
            "가장 순한 하강을 할 수 있습니다. 이곳에는 얼음이 모입니다.",
            elevationKm: -7.2,
            W(plain: 0.22, highland: 0.10, volcanic: 0.04, canyon: 0.06, crater: 0.36, ice: 0.22),
            landmark: "분지 가장자리, 둘레 2천 킬로미터",
            // SO DOES DUST. Hellas is a basin in the southern hemisphere: it collects
            // what the rest of the hemisphere throws up, and the great storms start here.
            solarMultiplier: 0.90, dustMultiplier: 1.55, stormMultiplier: 1.7,
            yieldMultiplier: 1.0, supplyDropRingBonus: 0,
            surfacePressurePa: 1155, dustDevilChance: 0.02, stormWarningMultiplier: 1.15,
            advantage: "화성에서 가장 안전한 착륙, 분지 바닥의 얼음, 그리고 어디보다 짙은 " +
                       "공기 덕에 보급 포드가 가장 가까이 떨어집니다.",
            cost: "폭풍의 나라에 있는 먼지 함정. 패널은 절대 깨끗해지지 않고, " +
                  "큰 폭풍은 여기서 시작됩니다.",
            defence: 1);

        /// <summary>
        /// The great canyon. Rare metals and science — reachable only by air.
        /// </summary>
        public static readonly LandingSite VallesMarineris = new LandingSite(
            "valles", "마리너리스 협곡 — 멜라스 카스마",
            "길이 4천 킬로미터, 깊이 7킬로미터의 협곡. 벽을 따라 30억 년의 지층이 " +
            "잘려 드러나 있습니다. 과학적 가치는 대단합니다. 문제는 어디로 가는 것이 " +
            "힘들다는 점입니다.",
            elevationKm: -3.0,
            W(plain: 0.10, highland: 0.14, volcanic: 0.08, canyon: 0.50, crater: 0.12, ice: 0.06),
            landmark: "북쪽 벽, 5킬로미터 수직",
            // Canyon walls take hours out of every day, and everything worth reaching
            // is over a cliff — so the hopper is not a luxury, it is the whole
            // transport plan, and it burns fuel you have to make.
            solarMultiplier: 0.78, dustMultiplier: 0.85, stormMultiplier: 0.85,
            yieldMultiplier: 1.35, supplyDropRingBonus: 1,
            surfacePressurePa: 800, dustDevilChance: 0.01, stormWarningMultiplier: 0.45,
            advantage: "행성에서 가장 부유한 암반이 잘려 드러나 있습니다. 이곳의 모든 광맥은 " +
                       "다른 곳보다 3분의 1 더 나옵니다.",
            cost: "벽이 패널에 그늘을 드리우고, 바퀴로 닿을 수 있는 곳이 거의 없으며, " +
                  "험한 지형 때문에 지구의 포드는 한 고리 더 멀리 떨어집니다. 호퍼에 " +
                  "의지해 살게 되고, 호퍼는 연료에 의지합니다.",
            defence: 3, buildEffort: 1.2);

        /// <summary>
        /// Tharsis. The best sun and free radiation shielding — and no water.
        /// </summary>
        public static readonly LandingSite TharsisMontes = new LandingSite(
            "tharsis", "타르시스 산맥 — 파보니스 비탈",
            "북아메리카만 한 화산 지대가 기준면 위로 수 킬로미터 솟아 있습니다. 용암이 " +
            "빠져나간 자리에는 용암굴이 남았고, 그 굴은 짓지 않아도 되는 방사선 " +
            "차폐입니다.",
            elevationKm: 6.5,
            W(plain: 0.12, highland: 0.14, volcanic: 0.56, canyon: 0.10, crater: 0.06, ice: 0.02),
            landmark: "지평선의 올림푸스 몬스, 높이 22킬로미터",
            // Six kilometres up there is far less air to scatter the light, so the
            // panels do better than anywhere else — and far less air to slow a descent.
            // It is also high, equatorial and bone dry.
            solarMultiplier: 1.22, dustMultiplier: 0.75, stormMultiplier: 0.7,
            yieldMultiplier: 1.1, supplyDropRingBonus: 2,
            surfacePressurePa: 300, dustDevilChance: 0.035, stormWarningMultiplier: 1.25,
            advantage: "화성 최고의 햇빛, 깨끗하게 유지되는 패널, 그리고 용암굴. " +
                       "짓지 않아도 되는 방사선 차폐입니다.",
            cost: "이곳에는 얼음이 전혀 없습니다. 물 한 방울도 실어 오거나 찾아야 합니다. " +
                  "공기가 너무 없어 감속이 안 되므로 착륙은 위험하고, 지구의 포드는 " +
                  "두 고리 밖에 떨어집니다.",
            waterLossMultiplier: 1.11, defence: 2, buildEffort: 1.1);

        public static IReadOnlyList<LandingSite> All
        {
            get { return new[] { UtopiaPlanitia, HellasPlanitia, VallesMarineris, TharsisMontes }; }
        }

        public static LandingSite ById(string id)
        {
            foreach (LandingSite site in All)
                if (site.Id == id) return site;
            return UtopiaPlanitia;
        }
    }
}
