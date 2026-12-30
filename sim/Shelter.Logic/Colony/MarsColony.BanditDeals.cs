using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>What you can do about a gang: go after them, pay them, or give them a better life.</summary>
    public sealed partial class MarsColony
    {
        public const double HomeCost = 30.0;
        private const int HuntSols = 2, MostHunters = 4, FewEnoughToListen = 2;
        private const double Trusted = 50.0, GladToBeRid = 6.0;

        /// <summary>The chance that this team drives them out. Judged by the same sum when they get there.</summary>
        public double HuntOdds(Gang gang, IEnumerable<string> crewIds)
        {
            List<CrewMember> team = AliveAmong(crewIds);
            double ours = team.Sum(c => 1.0 + LevelBeside(c, Field.Combat, team) * .5 + (FirepowerOf(c) + c.Armour) * .3) + WeaponTier * .5;
            double theirs = gang.Men * (1.0 + gang.Skill * .3);
            return team.Count == 0 ? 0.0 : Clamp(.5 + (ours - theirs) * .13 + (AnyKnows(team, Talent.Tracking) ? TrackerHelps : 0.0));
        }

        /// <summary>Sends a team to their camp. Null, or why not.</summary>
        public string HuntGang(string gangId, IList<string> crewIds)
        {
            Gang gang = GangById(gangId);
            if (gang == null || !gang.IsAround()) return "이제 아무도 없습니다";
            List<CrewMember> team = KnownAmong(crewIds);
            if (team.Count == 0) return "누군가 고르세요";
            if (team.Count > MostHunters) return "최대 네 명입니다";
            if (!team.All(c => c.CanEva && CanDefend(c))) return "그 팀에 갈 수 없는 사람이 있습니다";
            if (_missions.Any(m => m.RivalId == gangId)) return "이미 팀이 가고 있습니다";
            if (PendingRaid != null) return "기지가 공격받고 있습니다";
            if (!Resources.Has(ResourceKind.Fuel, DefendFuel)) return "연료가 " + DefendFuel.ToString("F0") + " 필요합니다";

            Resources.Consume(ResourceKind.Fuel, DefendFuel);
            foreach (CrewMember member in team) LeavePostFor(member, AssignmentKind.Mission);
            _missions.Add(new Operation
            {
                RivalId = gangId,
                Kind = MissionKind.Hunt,
                CrewIds = crewIds.ToList(),
                ReturnSol = Sol + HuntSols,
            });
            return null;
        }

        private void FinishHunt(Operation mission, TickReport report)
        {
            Gang gang = GangById(mission.RivalId);
            List<CrewMember> team = AliveAmong(mission.CrewIds);
            double odds = gang == null ? 0.0 : HuntOdds(gang, mission.CrewIds);
            foreach (CrewMember member in team) Free(member);
            if (team.Count == 0) return;
            if (mission.Won != true && (gang == null || !gang.IsAround()))
            {
                report.AddNews("good", NamesOf(team) + "이(가) 빈 야영지를 발견했습니다");
                return;
            }
            bool won = mission.Won ?? _rng.NextDouble() < odds;
            foreach (CrewMember member in team) Teach(member, Field.Combat, Experience.PerFight * Lesson(member, Field.Combat, team), report);
            double risk = AnyKnows(team, Talent.JiuJitsu) ? .6 : 1.0;
            RollForWounds(team, (won ? .15 : .45) * risk, won ? 6 : 9, report);
            if (mission.Won == true) report.AddNews("good", NamesOf(team) + "이(가) 돌아왔습니다");
            else if (won)
            {
                bool isAlive = BringBackAlive(gang, team);
                BreakUp(gang, team, NamesOf(team) + " broke up " + gang.Called(), isAlive, report);
                if (isAlive) report.AddNews("prisoner", gang.Title() + " 조직원 한 명을 생포했습니다");
            }
            else
            {
                if (mission.Won == null) gang.Men = Math.Max(1, gang.Men - 1);
                report.AddNews("fail", UpperFirst(gang.Called()) + "이(가) " + NamesOf(team) + "을(를) 몰아냈습니다." + LossesAmong(team));
            }
        }

        /// <summary>That was the end of them. Whoever they held comes home, and what they had is yours.</summary>
        private void BreakUp(Gang gang, List<CrewMember> team, string how, bool isAlive, TickReport report)
        {
            string captives = NamesOf(HeldByGang(gang).ToList());
            double reward = CollectReward(gang);
            string haul = CollectHaul(gang, reward, isAlive);
            foreach (Rival rival in _rivals.Where(r => !r.Beaten && !r.AtWar)) Warm(rival, GladToBeRid);
            gang.Men = 0;
            SetFree(gang);
            report.AddNews("haul", how + "." + (captives.Length > 0 ? " " + captives + " is free." : "") + LossesAmong(team) + haul);
        }

        /// <summary>Pays for whoever they hold. Null, or why not.</summary>
        public string PayGang(string gangId)
        {
            Gang gang = GangById(gangId);
            if (gang == null || !HoldsSomebody(gang)) return "그들은 아무도 붙잡고 있지 않습니다";
            if (!Affords(RansomMaterials)) return "자재가 " + RansomMaterials.ToString("F0") + " 필요합니다";
            Resources.Consume(ResourceKind.Materials, RansomMaterials);
            gang.Loot += RansomMaterials;
            gang.CostYou += RansomMaterials;
            LetGo(gang);
            return null;
        }

        /// <summary>Gold is as good as steel to them. Null, or why not.</summary>
        public string PayGangInGold(string gangId, string item)
        {
            Gang gang = GangById(gangId);
            if (gang == null || !HoldsSomebody(gang)) return "그들은 아무도 붙잡고 있지 않습니다";
            if (LuxuryOf(item)?.Kind != LuxuryKind.Jewellery) return "그들은 금을 원합니다";
            if (!_luxuries.Remove(item)) return "가지고 있지 않습니다";
            gang.Goods.Add(item);
            gang.CostYou += PriceOf(LuxuryOf(item));
            LetGo(gang);
            return null;
        }

        private void LetGo(Gang gang)
        {
            gang.NextMoveSol = Math.Max(gang.NextMoveSol, Sol + 10);
            SetFree(gang);
        }

        /// <summary>
        /// Only thieves nobody has a price on: hungry people, not outlaws with a name. Whoever is wanted gets
        /// hunted instead (asked, 2026-12-23: why would you give a wanted outlaw a home?).
        /// </summary>
        public bool AreOnlyHungry(Gang gang)
        {
            return gang.Reward <= 0.0 && gang.Rank <= 0 && !HoldsSomebody(gang) && _missions.All(m => m.RivalId != gang.Id);
        }

        /// <summary>Why they would not come and live with you, or null when they would.</summary>
        public string WhyNoHomeFor(Gang gang)
        {
            if (gang.Men > FewEnoughToListen) return "숫자가 너무 많아 말을 듣지 않습니다";
            if (!AreOnlyHungry(gang)) return "그들은 수배 중입니다";
            if (Approval < Trusted) return "대원들의 만족도가 충분하지 않습니다";
            if (FreeBunks - Waiting < gang.Men) return "빈 침상이 없습니다";
            return Affords(HomeCost * gang.Men) ? null : "needs " + (HomeCost * gang.Men).ToString("F0") + " materials";
        }

        /// <summary>A bed, a meal and a clean start. Null, or why not.</summary>
        public string OfferHome(string gangId)
        {
            Gang gang = GangById(gangId);
            if (gang == null || !gang.IsAround()) return "이제 아무도 없습니다";
            string refusal = WhyNoHomeFor(gang);
            if (refusal != null) return refusal;
            Resources.Consume(ResourceKind.Materials, HomeCost * gang.Men);
            Welcome(gang.Men, gang.Name);
            gang.Men = 0;
            return null;
        }

        private static string UpperFirst(string text) { return char.ToUpperInvariant(text[0]) + text.Substring(1); }
    }
}
