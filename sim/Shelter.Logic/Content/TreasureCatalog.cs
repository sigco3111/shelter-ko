using System.Collections.Generic;

namespace Shelter.Logic.Content
{
    /// <summary>Guns to collect, of which there is only one each, and jewellery (asked for, 2026-12-23).</summary>
    public static class TreasureCatalog
    {
        /// <summary>Where they turn up, when it is not with a colony.</summary>
        public const string Outlaws = "outlaws", Wrecks = "wrecks", Legends = "legends";

        internal static readonly IReadOnlyList<Luxury> Guns = new[]
        {
            Item("outlaws", "duster", "먼지떨이", LuxuryKind.Guns, 1),
            Item("outlaws", "tinsnap", "양철 딱총", LuxuryKind.Guns, 1),
            Item("outlaws", "lamplighter", "점등수", LuxuryKind.Guns, 1),
            Item("wrecks", "stationmaster", "역장", LuxuryKind.Guns, 1),
            Item("kestrel", "kestrelsnub", "해리어", LuxuryKind.Guns, 2),
            Item("outlaws", "quietword", "조용한 한마디", LuxuryKind.Guns, 2),
            Item("outlaws", "magpiepair", "왼손", LuxuryKind.Guns, 2),
            Item("outlaws", "drumroll", "드럼롤", LuxuryKind.Guns, 2),
            Item("solace", "solacecarved", "정원 문", LuxuryKind.Guns, 2),
            Item("wrecks", "nightporter", "야간 짐꾼", LuxuryKind.Guns, 2),
            Item("cassini", "cassinigilt", "추기경", LuxuryKind.Guns, 3),
            Item("outlaws", "lastorders", "마지막 주문", LuxuryKind.Guns, 3),
            Item("outlaws", "pipefitter", "배관공", LuxuryKind.Guns, 1),
            Item("outlaws", "dustrunner", "먼지 질주자", LuxuryKind.Guns, 1),
            Item("outlaws", "workhorse", "역마", LuxuryKind.Guns, 1),
            Item("wrecks", "surveyor", "측량사", LuxuryKind.Guns, 1),
            Item("ironwood", "ironwoodtrail", "길잡이 두목", LuxuryKind.Guns, 2),
            Item("vostok", "borderguard", "국경 수비", LuxuryKind.Guns, 2),
            Item("tianlong", "longmarch", "장정", LuxuryKind.Guns, 2),
            Item("outlaws", "twinvoice", "쌍둥이 목소리", LuxuryKind.Guns, 2),
            Item("outlaws", "sandpiper", "도요새", LuxuryKind.Guns, 2),
            Item("halcyon", "halcyonblue", "푸른 시간", LuxuryKind.Guns, 3),
            Item("outlaws", "ghostwriter", "대필가", LuxuryKind.Guns, 3),
            Item("outlaws", "kingmaker", "킹메이커", LuxuryKind.Guns, 3),
            Item("outlaws", "farsight", "멀리 보는 눈", LuxuryKind.Guns, 1),
            Item("wrecks", "wolfwatch", "늑대 감시", LuxuryKind.Guns, 1),
            Item("baikal", "baikalfrost", "된서리", LuxuryKind.Guns, 2),
            Item("aurora", "auroraglass", "오로라", LuxuryKind.Guns, 2),
            Item("outlaws", "oldpatience", "오랜 인내", LuxuryKind.Guns, 2),
            Item("outlaws", "horizonline", "지평선", LuxuryKind.Guns, 3),
            Item("meridian", "sundial", "해시계", LuxuryKind.Guns, 3),
            Item("outlaws", "widowsveil", "검은 장막", LuxuryKind.Guns, 3),
            Item("outlaws", "doorknocker", "노크 소리", LuxuryKind.Guns, 1),
            Item("outlaws", "rabble", "오합지졸", LuxuryKind.Guns, 1),
            Item("wrecks", "airlock", "에어록", LuxuryKind.Guns, 1),
            Item("outlaws", "thunderbox", "천둥통", LuxuryKind.Guns, 2),
            Item("outlaws", "twobarons", "두 남작", LuxuryKind.Guns, 2),
            Item("outlaws", "grandmother", "할머니", LuxuryKind.Guns, 3),
            Item("outlaws", "gravelking", "자갈 왕", LuxuryKind.Guns, 3),
            Item("outlaws", "glowworm", "반딧불", LuxuryKind.Guns, 1),
            Item("outlaws", "staticarc", "정전기", LuxuryKind.Guns, 2),
            Item("outlaws", "sunflower", "해바라기", LuxuryKind.Guns, 2),
            Item("outlaws", "bluebell", "블루벨", LuxuryKind.Guns, 2),
            Item("outlaws", "emberheart", "불씨 심장", LuxuryKind.Guns, 3),
            Item("outlaws", "coldstar", "차가운 별", LuxuryKind.Guns, 3),
            Item("legends", "marrowsdebt", "마로의 빚", LuxuryKind.Guns, 3),
            Item("legends", "whisper", "속삭임", LuxuryKind.Guns, 3),
            Item("legends", "coyotemoon", "코요테의 달", LuxuryKind.Guns, 3),
            Item("legends", "twotanks", "탱크 둘", LuxuryKind.Guns, 3),
            Item("legends", "redplanet", "붉은 행성", LuxuryKind.Guns, 3),
        };

        internal static readonly IReadOnlyList<Luxury> Jewellery = new[]
        {
            Item(Outlaws, "goldring", "금반지", LuxuryKind.Jewellery, 1),
            Item(Outlaws, "goldchain", "굵은 금목걸이", LuxuryKind.Jewellery, 1),
            Item(Outlaws, "cufflinks", "금 커프스 단추", LuxuryKind.Jewellery, 1),
            Item(Outlaws, "goldwatch", "금 회중시계", LuxuryKind.Jewellery, 2),
            Item(Outlaws, "emeraldring", "에메랄드 반지", LuxuryKind.Jewellery, 2),
            Item(Outlaws, "rubypendant", "루비 펜던트", LuxuryKind.Jewellery, 2),
            Item(Outlaws, "goldbars", "은행 금괴", LuxuryKind.Jewellery, 3),
            Item(Outlaws, "goldcrown", "금 티아라", LuxuryKind.Jewellery, 3),
        };

        private static Luxury Item(string home, string id, string name, LuxuryKind kind, int rarity)
        {
            return new Luxury { Home = home, Id = id, Name = name, Kind = kind, Rarity = rarity };
        }
    }
}
