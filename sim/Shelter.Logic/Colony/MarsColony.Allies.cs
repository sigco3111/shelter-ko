using System;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>What friends do for each other: lend soldiers, send supplies, and come when somebody is attacked.</summary>
    public sealed partial class MarsColony
    {
        public const int AllyFighters = 2;
        public const int LentSoldiers = 3, LentSols = 25, HelpEverySols = 30;

        /// <summary>Favours they will do before they want one back.</summary>
        public const int MostOwed = 2;

        /// <summary>The least soldiers they keep at home.</summary>
        public const int KeptHome = 2;

        /// <summary>What a shipment takes out of a full store.</summary>
        public const double Shipment = 35.0;
        public const double StoresPerSol = 1.0, AllianceEndsAt = 30.0;
        public const int DistressSols = 9;

        /// <summary>Allied soldiers staying here right now.</summary>
        public int Guests
        {
            get { return _rivals.Where(r => !r.Beaten && Sol < r.LentUntilSol).Sum(r => r.LentMen); }
        }

        /// <summary>What an ally would send: the emptiest of the stores that keep people alive, or materials.</summary>
        public ResourceKind HelpWith
        {
            get
            {
                return new[] { ResourceKind.Food, ResourceKind.LifeSupport, ResourceKind.Materials }
                    .OrderBy(k => Resources.FractionOf(k)).First();
            }
        }

        /// <summary>How many soldiers they can spare. Whoever comes here is not at home.</summary>
        public static int CanLend(Rival rival) { return Math.Max(0, Math.Min(LentSoldiers, rival.Strength - KeptHome)); }

        /// <summary>Why an ally would not help just now, or null.</summary>
        public string WhyNoHelp(Rival rival, bool soldiers)
        {
            if (rival == null || rival.Beaten) return "그들은 사라졌습니다";
            if (rival.Treaty != Treaty.Allied) return "동맹만이 해 줄 수 있습니다";
            if (rival.LentMen > 0 && soldiers) return "그들은 이미 여기 있습니다";
            if (Sol < rival.NextHelpSol) return "최근에 부탁했습니다. " + (rival.NextHelpSol - Sol) + "솔 뒤에 다시";
            if (rival.Owed >= MostOwed) return "그들에게 빚이 있습니다. 먼저 무언가 보내세요";
            if (rival.DistressUntilSol > 0) return "그들이 공격받고 있습니다";
            if (soldiers) return CanLend(rival) < 1 ? "그들은 모든 병력이 본진에 필요합니다" : null;
            return IsAsking(rival) || rival.Stores < Shipment ? "그들도 남은 것이 거의 없습니다" : null;
        }

        /// <summary>
        /// ASKING IS A LOAN, NOT A TAP (asked for, 2026-12-23: "you could just drain them"). Soldiers leave
        /// their own base thinner and can die here. Supplies come out of a store that fills slowly. Each
        /// favour costs more trust than the last, and after two they want one back.
        /// </summary>
        public string AskForHelp(string rivalId, bool soldiers)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNoHelp(rival, soldiers);
            if (refusal != null) return refusal;

            rival.Owed++;
            rival.NextHelpSol = Sol + (Testing ? 0 : HelpEverySols);
            Warm(rival, -8.0 * rival.Owed);
            if (soldiers) BorrowSoldiers(rival);
            else ReceiveSupplies(rival);
            return null;
        }

        private void BorrowSoldiers(Rival rival)
        {
            rival.LentMen = CanLend(rival);
            rival.Strength -= rival.LentMen;
            rival.LentUntilSol = Sol + LentSols;
        }

        private void ReceiveSupplies(Rival rival)
        {
            rival.Stores -= Shipment;
            rival.NextNeedSol = Math.Min(rival.NextNeedSol, Sol + 18);          // what they sent you, they will miss
            ResourceKind kind = HelpWith;
            Resources.Add(kind, kind == ResourceKind.LifeSupport ? 160.0 : 80.0);
        }

        // -------------------------------------------------------- lent soldiers ---

        private int FriendlyFighters(Rival against)
        {
            return _rivals.Where(r => r != against && !r.Beaten && r.Treaty != Treaty.None)
                .Sum(r => (r.Treaty == Treaty.Allied ? AllyFighters : 0) + r.LentMen);
        }

        /// <summary>Whoever was lent goes home when the time is up, or at once when the friendship is.</summary>
        private void AdvanceLentSoldiers(TickReport report)
        {
            foreach (Rival rival in _rivals)
            {
                bool isLeaving = Sol >= rival.LentUntilSol || rival.Treaty != Treaty.Allied;
                if (rival.LentMen == 0 || !isLeaving) continue;
                rival.Strength += rival.LentMen;
                rival.LentMen = 0;
                rival.LentUntilSol = 0;
                report.AddNews("talk", rival.Name + "의 병사들이 집으로 돌아갔습니다");
            }
            foreach (Rival rival in _rivals)
            {
                rival.Stores = Math.Min(100.0, rival.Stores + StoresPerSol);
                if (rival.Beaten || rival.Treaty != Treaty.Allied || rival.Relation >= AllianceEndsAt) continue;
                MakePeace(rival);
                report.AddNews("raid", rival.Name + "이(가) 동맹을 끝냈습니다. 평화는 유지됩니다");
            }
        }

        /// <summary>Lent soldiers fight in front, and some of them do not go home.</summary>
        private void CountLentLosses(int alliesDown, TickReport report)
        {
            Rival lender = _rivals.FirstOrDefault(r => r.LentMen > 0);
            int lost = lender == null ? 0 : Math.Min(lender.LentMen, alliesDown / 2);
            if (lost == 0) return;
            lender.LentMen -= lost;
            Warm(lender, -4.0 * lost);
            report.AddNews("raid", lost + " " + lender.Name + (lost > 1 ? " soldiers" : " soldier") + " died defending you");
        }

        // --------------------------------------------------- friends in trouble ---

        /// <summary>Friends get attacked too, by whoever is still nobody's friend. Turning up matters.</summary>
        private void AdvanceDistress(TickReport report)
        {
            foreach (Rival rival in _rivals.Where(WasLeftToFightAlone).ToList())
            {
                rival.DistressUntilSol = 0;
                rival.Strength = Math.Max(1, rival.Strength - 1);
                bool didTry = rival.BesiegersDown > 0;
                Warm(rival, didTry ? -5.0 : -15.0);
                report.AddNews("fail", didTry
                    ? rival.Name + " waited for more help, and fought on alone"
                    : rival.Name + " fought alone. They will remember that");
            }
            if (Sol % 35 != 20) return;

            Rival friend = _rivals.OrderBy(r => r.Stood)
                .FirstOrDefault(r => !r.Beaten && r.Treaty != Treaty.None && r.DistressUntilSol == 0);
            if (friend != null) CallForHelp(friend, report);
        }

        private void CallForHelp(Rival friend, TickReport report)
        {
            Rival foe = LeastFriendlyExcept(friend);
            if (foe == null) return;
            friend.DistressUntilSol = Sol + DistressSols;
            friend.AttackedBy = foe.Id;
            friend.BesiegersDown = 0;
            report.AddNews("help", foe.Name + "이(가) " + friend.Name + "을(를) 공격하고 있습니다. 도움을 청합니다");
        }

        private bool WasLeftToFightAlone(Rival rival)
        {
            return !rival.Beaten && rival.DistressUntilSol > 0 && Sol >= rival.DistressUntilSol
                && !_missions.Any(m => m.RivalId == rival.Id && m.Kind == MissionKind.Relief);
        }

        /// <summary>Who is attacking them, or null when nobody is.</summary>
        public Rival AttackerOf(Rival friend)
        {
            if (friend.DistressUntilSol == 0) return null;
            Rival foe = RivalById(friend.AttackedBy);
            return foe != null && !foe.Beaten ? foe : LeastFriendlyExcept(friend);
        }

        private Rival LeastFriendlyExcept(Rival friend)
        {
            return _rivals.Where(r => r != friend && !r.Beaten && r.Treaty != Treaty.Allied).OrderBy(r => r.Relation).FirstOrDefault();
        }

        /// <summary>Help got there in time. They will not forget it, and neither will whoever attacked them.</summary>
        private void Relieve(Rival friend, string helper, TickReport report, string losses = "")
        {
            Rival foe = AttackerOf(friend);
            friend.DistressUntilSol = 0;
            friend.Owed = 0;
            StandBeside(friend);
            Warm(friend, 25.0);
            Remember(friend, savedLives: true);
            if (foe != null)
            {
                foe.Strength = Math.Max(0, foe.Strength - 1);
                Warm(foe, -10.0);
            }
            report.AddNews("relief", helper + " saved " + friend.Name + (foe != null ? " and beat back " + foe.Name : "")
                + (losses == "" ? "" : "." + losses.TrimEnd('.')));
        }
    }
}
