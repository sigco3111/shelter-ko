namespace Shelter.Logic.Map
{
    /// <summary>
    /// Martian landform types, using real nomenclature.
    ///
    /// TERRAIN DETERMINES WHAT IS FOUND IN IT. That is what turns the map from a
    /// list of sites into a place: ice sits in crater floors and mid-latitude
    /// glaciers because that is where Mars actually keeps it, lava tubes only exist
    /// in volcanic provinces, and wrecks cluster on low flat plains because that is
    /// the only terrain a lander survives.
    ///
    /// It is also good play. Learning "the canyons have the rare metals" is
    /// knowledge the player builds, which uniform random scatter can never teach.
    /// </summary>
    public enum TerrainKind
    {
        /// <summary>Planitia — low, flat, dust-covered. Thicker air; where landers set down.</summary>
        Plain = 0,

        /// <summary>Terra — ancient cratered highlands. High, rough, heavily impacted.</summary>
        Highland = 1,

        /// <summary>Tharsis-style volcanic province. Basalt flows and LAVA TUBES.</summary>
        VolcanicField = 2,

        /// <summary>Chasma — deep canyon exposing billions of years of layered strata.</summary>
        Canyon = 3,

        /// <summary>Impact basins. Crater floors trap ice; central peaks exhume deep rock.</summary>
        CraterField = 4,

        /// <summary>Mid-latitude ice margin — debris-covered glaciers, confirmed by radar.</summary>
        PolarMargin = 5
    }

    /// <summary>Human-facing descriptions of each terrain, for the map view.</summary>
    public static class TerrainInfo
    {
        public static string NameOf(TerrainKind kind)
        {
            switch (kind)
            {
                case TerrainKind.Plain: return "평원";
                case TerrainKind.Highland: return "고원";
                case TerrainKind.VolcanicField: return "화산 지대";
                case TerrainKind.Canyon: return "협곡";
                case TerrainKind.CraterField: return "충돌 분지";
                case TerrainKind.PolarMargin: return "얼음 지대";
                default: return "미확인";
            }
        }

        public static string DescriptionOf(TerrainKind kind)
        {
            switch (kind)
            {
                case TerrainKind.Plain:
                    return "낮고 평평하며 먼지가 깊습니다. 공기가 짙어 착륙선이 이곳으로 내려옵니다.";
                case TerrainKind.Highland:
                    return "고대의 크레이터 고원. 길이 험하고 암반은 40억 년 되었습니다.";
                case TerrainKind.VolcanicField:
                    return "옛 현무암 용암대. 용암이 빠져나간 자리에 굴이 남았습니다.";
                case TerrainKind.Canyon:
                    return "수 킬로미터 깊이로 잘린 지층. 행성의 역사가 드러나 있습니다.";
                case TerrainKind.CraterField:
                    return "충돌 분지. 바닥에는 얼음이, 중앙 봉우리에는 묻혀 있던 것이 있습니다.";
                case TerrainKind.PolarMargin:
                    return "잔해에 덮인 빙하. 레이더로는 위보다 아래에 얼음이 더 많습니다.";
                default: return "";
            }
        }
    }
}
