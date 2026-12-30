using System.Collections.Generic;
using System.Linq;

namespace Shelter.Logic.Content
{
    /// <summary>Everything there is. Most colonies brought ten of their own from Earth.</summary>
    public static class LuxuryCatalog
    {
        /// <summary>Homes that are not colonies: found on trips, and made by your own people.</summary>
        public const string Mars = "mars", Workshop = "workshop";

        public static readonly IReadOnlyList<Luxury> All = new[]
        {
            Item("vostok", "saperavi", "진흙 항아리의 사페라비", LuxuryKind.Wine, 1),
            Item("vostok", "kindzmarauli", "카헤티의 달콤한 레드", LuxuryKind.Wine, 2),
            Item("vostok", "ararat10", "아르메니아 브랜디 10년", LuxuryKind.Brandy, 1),
            Item("vostok", "ararat20", "아르메니아 브랜디 20년", LuxuryKind.Brandy, 2),
            Item("vostok", "ararat40", "아르메니아 브랜디 40년", LuxuryKind.Brandy, 3),
            Item("vostok", "ryevodka", "겨울 호밀 보드카", LuxuryKind.Spirits, 1),
            Item("vostok", "horseradish", "홀스래디시 보드카", LuxuryKind.Spirits, 1),
            Item("vostok", "papirosy", "흑해 담배", LuxuryKind.Tobacco, 1),
            Item("vostok", "osetra", "오세트라 캐비아", LuxuryKind.Treats, 3),
            Item("vostok", "zefir", "초콜릿 곰", LuxuryKind.Treats, 1),

            Item("tianlong", "sauce5", "수수 바이주", LuxuryKind.Spirits, 1),
            Item("tianlong", "sauce30", "30년 숙성 바이주", LuxuryKind.Spirits, 3),
            Item("tianlong", "shaoxing", "사오싱 쌀술 20년", LuxuryKind.Wine, 2),
            Item("tianlong", "osmanthus", "계화주", LuxuryKind.Wine, 1),
            Item("tianlong", "ningxia", "닝샤 레드", LuxuryKind.Wine, 2),
            Item("tianlong", "puerh", "보이차 1998", LuxuryKind.Treats, 2),
            Item("tianlong", "puerhold", "고목 보이차", LuxuryKind.Treats, 3),
            Item("tianlong", "bigred", "암벽의 암차", LuxuryKind.Treats, 3),
            Item("tianlong", "lotus", "연꽃 월병", LuxuryKind.Treats, 1),
            Item("tianlong", "yunnan", "윈난 시가", LuxuryKind.Tobacco, 1),

            Item("aurora", "aquavit", "캐러웨이 아쿠아비트", LuxuryKind.Spirits, 1),
            Item("aurora", "seaaquavit", "적도를 두 번 건넌 아쿠아비트", LuxuryKind.Spirits, 2),
            Item("aurora", "aquavit25", "25년 숙성 아쿠아비트", LuxuryKind.Spirits, 3),
            Item("aurora", "cloudberry", "클라우드베리 리큐어", LuxuryKind.Spirits, 1),
            Item("aurora", "icecider", "아이스 사이더", LuxuryKind.Wine, 1),
            Item("aurora", "riesling", "모젤 리슬링 1990", LuxuryKind.Wine, 2),
            Item("aurora", "beerenauslese", "건포도 리슬링", LuxuryKind.Wine, 3),
            Item("aurora", "swedewhisky", "북유럽 싱글 몰트", LuxuryKind.Whisky, 2),
            Item("aurora", "snus", "자작나무 통의 스누스", LuxuryKind.Tobacco, 1),
            Item("aurora", "saltlic", "짠 감초", LuxuryKind.Treats, 1),

            Item("meridian", "malbec", "안데스 고원의 말벡", LuxuryKind.Wine, 1),
            Item("meridian", "carmenere", "카르메네르, 오래된 포도나무", LuxuryKind.Wine, 2),
            Item("meridian", "anejo", "오크 3년 데킬라", LuxuryKind.Spirits, 1),
            Item("meridian", "extraanejo", "오크 10년 데킬라", LuxuryKind.Spirits, 3),
            Item("meridian", "mezcal", "야생 아가베 메스칼", LuxuryKind.Spirits, 2),
            Item("meridian", "cachaca", "암부라나 향나무통 카샤사", LuxuryKind.Spirits, 1),
            Item("meridian", "zacaparum", "구름 위의 럼 23년", LuxuryKind.Spirits, 3),
            Item("meridian", "habano", "섬에서 손으로 만 시가", LuxuryKind.Tobacco, 3),
            Item("meridian", "robusto", "에스텔리의 짧은 시가", LuxuryKind.Tobacco, 2),
            Item("meridian", "cacao", "단일 농장 초콜릿", LuxuryKind.Treats, 2),

            Item("baikal", "aszu5", "토카이 5 푸토뇨시", LuxuryKind.Wine, 2),
            Item("baikal", "aszuess", "토카이 에센시아", LuxuryKind.Wine, 3),
            Item("baikal", "bullsblood", "에게르의 황소피", LuxuryKind.Wine, 1),
            Item("baikal", "plumold", "자두 브랜디 12년", LuxuryKind.Brandy, 2),
            Item("baikal", "apricotpal", "살구 브랜디", LuxuryKind.Brandy, 1),
            Item("baikal", "cedarnut", "잣 증류주", LuxuryKind.Spirits, 1),
            Item("baikal", "bisongrass", "들소풀 보드카", LuxuryKind.Spirits, 1),
            Item("baikal", "mead", "15년 숙성 봉밀주", LuxuryKind.Wine, 2),
            Item("baikal", "latakia", "훈연 파이프 담배", LuxuryKind.Tobacco, 2),
            Item("baikal", "beluga", "벨루가 캐비아", LuxuryKind.Treats, 3),

            Item("solace", "bordeaux", "좌안 보르도 2005", LuxuryKind.Wine, 2),
            Item("solace", "oldbordeaux", "보르도 1982", LuxuryKind.Wine, 3),
            Item("solace", "burgundy", "레드 부르고뉴 그랑크뤼", LuxuryKind.Wine, 3),
            Item("solace", "sauternes", "소테른 2001", LuxuryKind.Wine, 2),
            Item("solace", "champagne", "빈티지 샴페인", LuxuryKind.Wine, 1),
            Item("solace", "prestige", "고목 샴페인", LuxuryKind.Wine, 3),
            Item("solace", "vsop", "코냑 VSOP", LuxuryKind.Brandy, 1),
            Item("solace", "xo25", "코냑 25년", LuxuryKind.Brandy, 2),
            Item("solace", "horsdage", "코냑 60년", LuxuryKind.Brandy, 3),
            Item("solace", "armagnac", "아르마냑 1979", LuxuryKind.Brandy, 2),

            Item("kestrel", "speyside12", "스페이사이드 스카치 12년", LuxuryKind.Whisky, 1),
            Item("kestrel", "sherry25", "셰리 캐스크 스카치 25년", LuxuryKind.Whisky, 3),
            Item("kestrel", "islay16", "아일라 스카치 16년", LuxuryKind.Whisky, 2),
            Item("kestrel", "islay30", "아일라 스카치 30년", LuxuryKind.Whisky, 3),
            Item("kestrel", "campbeltown", "캠벨타운 스카치 21년", LuxuryKind.Whisky, 2),
            Item("kestrel", "highland18", "하이랜드 스카치 18년", LuxuryKind.Whisky, 2),
            Item("kestrel", "potstill", "아일랜드 포트 스틸 위스키", LuxuryKind.Whisky, 1),
            Item("kestrel", "sloegin", "슬로 진", LuxuryKind.Spirits, 1),
            Item("kestrel", "flake", "네이비 플레이크", LuxuryKind.Tobacco, 2),
            Item("kestrel", "shortbread", "버터 쇼트브레드", LuxuryKind.Treats, 1),

            Item("halcyon", "daiginjo", "진주처럼 깎은 사케", LuxuryKind.Wine, 2),
            Item("halcyon", "koshu", "숙성 사케 15년", LuxuryKind.Wine, 3),
            Item("halcyon", "junmai", "산지 사케", LuxuryKind.Wine, 1),
            Item("halcyon", "umeshu", "매실주", LuxuryKind.Wine, 1),
            Item("halcyon", "mizunara18", "일본 위스키 18년", LuxuryKind.Whisky, 2),
            Item("halcyon", "mizunara35", "일본 위스키 35년", LuxuryKind.Whisky, 3),
            Item("halcyon", "imo", "고구마 소주", LuxuryKind.Spirits, 1),
            Item("halcyon", "awamori", "섬 아와모리 25년", LuxuryKind.Spirits, 2),
            Item("halcyon", "gyokuro", "차광 재배 녹차", LuxuryKind.Treats, 2),
            Item("halcyon", "kizami", "가는잎 파이프 담배", LuxuryKind.Tobacco, 1),

            Item("ironwood", "highrye", "켄터키 버번, 하이라이", LuxuryKind.Whisky, 1),
            Item("ironwood", "wheated12", "밀 버번 12년", LuxuryKind.Whisky, 2),
            Item("ironwood", "wheated23", "버번 23년", LuxuryKind.Whisky, 3),
            Item("ironwood", "bonded", "본디드 라이 위스키", LuxuryKind.Whisky, 1),
            Item("ironwood", "tennessee", "테네시 위스키 싱글 배럴", LuxuryKind.Whisky, 2),
            Item("ironwood", "applejack", "애플잭 15년", LuxuryKind.Brandy, 2),
            Item("ironwood", "napacab", "나파 카베르네", LuxuryKind.Wine, 2),
            Item("ironwood", "icewine", "캐나다 아이스와인", LuxuryKind.Wine, 2),
            Item("ironwood", "perique", "루이지애나 페리크", LuxuryKind.Tobacco, 3),
            Item("ironwood", "maple", "진한 메이플 시럽", LuxuryKind.Treats, 1),

            Item("cassini", "barolo", "바롤로 2010", LuxuryKind.Wine, 2),
            Item("cassini", "brunello", "브루넬로 1997", LuxuryKind.Wine, 3),
            Item("cassini", "prosecco", "프로세코", LuxuryKind.Wine, 1),
            Item("cassini", "vinsanto", "빈 산토 10년", LuxuryKind.Wine, 2),
            Item("cassini", "vintageport", "빈티지 포트 1977", LuxuryKind.Wine, 3),
            Item("cassini", "tawny20", "토니 포트 20년", LuxuryKind.Wine, 1),
            Item("cassini", "madeira", "마데이라 1920", LuxuryKind.Wine, 3),
            Item("cassini", "jerez", "헤레스 브랜디", LuxuryKind.Brandy, 2),
            Item("cassini", "grappa", "바롤로 그라파", LuxuryKind.Spirits, 1),
            Item("cassini", "toscano", "토스카나 시가", LuxuryKind.Tobacco, 2),

            Item("mars", "fireopal", "화성의 화오팔", LuxuryKind.Keepsakes, 2),
            Item("mars", "olivine", "화산에서 나온 초록 결정", LuxuryKind.Keepsakes, 2),
            Item("mars", "blueberries", "화성 블루베리", LuxuryKind.Keepsakes, 1),
            Item("mars", "impactglass", "분화구의 유리", LuxuryKind.Keepsakes, 1),
            Item("mars", "meteorite", "철 운석 조각", LuxuryKind.Keepsakes, 2),
            Item("mars", "ripples", "옛 호수의 돌", LuxuryKind.Keepsakes, 1),
            Item("mars", "firstflag", "첫 착륙의 깃발", LuxuryKind.Keepsakes, 3),
            Item("mars", "oldwheel", "옛 로버의 바퀴", LuxuryKind.Keepsakes, 3),

            Item("workshop", "peacepipe", "평화의 파이프", LuxuryKind.Keepsakes, 2),
            Item("workshop", "marsvase", "화성 유리 화병", LuxuryKind.Keepsakes, 1),
            Item("workshop", "basemodel", "당신 기지의 모형", LuxuryKind.Keepsakes, 1),
            Item("workshop", "goldrifle", "금도금 소총", LuxuryKind.Keepsakes, 2),
            Item("workshop", "goldrobot", "금도금 로봇", LuxuryKind.Keepsakes, 3),

            Item("harmattan", "mintteagold", "민트를 넣은 주차", LuxuryKind.Treats, 1),
            Item("harmattan", "yirgacheffe", "야생 숲 커피", LuxuryKind.Treats, 2),
            Item("harmattan", "boukha", "튀니지 무화과 증류주", LuxuryKind.Spirits, 1),
            Item("harmattan", "constantia", "콘스탄시아 스위트 와인", LuxuryKind.Wine, 3),
            Item("harmattan", "pinotage", "피노타주, 오래된 덤불 포도", LuxuryKind.Wine, 1),
            Item("harmattan", "capebrandy", "케이프 브랜디 20년", LuxuryKind.Brandy, 2),
            Item("olympia", "retsina", "통에서 나온 레치나", LuxuryKind.Wine, 1),
            Item("olympia", "santorini", "화산의 화이트 와인", LuxuryKind.Wine, 2),
            Item("olympia", "commandaria", "코만다리아 30년", LuxuryKind.Wine, 3),
            Item("olympia", "ouzo", "레스보스 우조", LuxuryKind.Spirits, 1),
            Item("olympia", "mastiha", "마스티하 리큐어", LuxuryKind.Spirits, 2),
            Item("olympia", "metaxa", "그리스 브랜디 40년", LuxuryKind.Brandy, 3),
            Item("lakshmi", "darjeeling", "첫물 다즐링", LuxuryKind.Treats, 2),
            Item("lakshmi", "kesar", "사프란 과자", LuxuryKind.Treats, 1),
            Item("lakshmi", "amrut", "인도 싱글 몰트", LuxuryKind.Whisky, 2),
            Item("lakshmi", "oldmonk", "다크 럼 18년", LuxuryKind.Spirits, 1),
            Item("lakshmi", "feni", "캐슈 페니", LuxuryKind.Spirits, 2),
            Item("lakshmi", "sandal", "백단향 담배", LuxuryKind.Tobacco, 2),
            Item("pacifica", "kona", "화산 비탈의 커피", LuxuryKind.Treats, 2),
            Item("pacifica", "manuka", "마누카 꿀", LuxuryKind.Treats, 1),
            Item("pacifica", "shiraz", "바로사 시라즈 1998", LuxuryKind.Wine, 3),
            Item("pacifica", "sauvignon", "말버러 소비뇽", LuxuryKind.Wine, 1),
            Item("pacifica", "tasmalt", "태즈메이니아 싱글 몰트", LuxuryKind.Whisky, 3),
            Item("pacifica", "overproof", "오버프루프 네이비 럼", LuxuryKind.Spirits, 2),
        };

        private static readonly Dictionary<string, Luxury> ById =
            All.Concat(TreasureCatalog.Guns).Concat(TreasureCatalog.Jewellery).ToDictionary(luxury => luxury.Id);

        /// <summary>Guns and jewellery too.</summary>
        public static IEnumerable<Luxury> Everything { get { return ById.Values; } }

        /// <summary>Null for something that is no longer in the game.</summary>
        public static Luxury Find(string id) { return id != null && ById.TryGetValue(id, out Luxury found) ? found : null; }

        public static IEnumerable<Luxury> From(string colonyId) { return Everything.Where(luxury => luxury.Home == colonyId); }

        private static Luxury Item(string home, string id, string name, LuxuryKind kind, int rarity)
        {
            return new Luxury { Home = home, Id = id, Name = name, Kind = kind, Rarity = rarity };
        }
    }
}
