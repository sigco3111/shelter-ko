using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// A BASE THAT STOPS ANSWERING COULD BE ANYTHING. Weather and an attack look the same from here, on
    /// purpose: nothing arrives from it, and somebody or something has to go and look.
    /// </summary>
    public sealed partial class MarsColony
    {
        /// <summary>After this many sols without a word, whoever worked there has walked home with the news.</summary>
        public const int SolsUntilNews = 3;
        public const int MostHolders = 3;
        /// <summary>The kind of news that answers what happened at an outpost. The player always hears it.</summary>
        private const string OutpostNews = "outpost";
        private const int SolsBetweenNewcomers = 20;
        public const double DefendFuel = 15.0;
        public const int DefendSols = 2;

        public int NextAmbushSol { get; internal set; }
        internal bool WasStorming;

        /// <summary>What people call an outpost.</summary>
        public string Called(OutpostInstance outpost)
        {
            if (IsWonBase(outpost)) return LowerFirst(TitleOf(outpost));
            return outpost.Definition.DisplayName;
        }

        /// <summary>The same on a sign: "Ice Mine", "Old Vostok base".</summary>
        public string TitleOf(OutpostInstance outpost)
        {
            if (!IsWonBase(outpost)) return outpost.Definition.DisplayName;
            return (RivalById(outpost.SiteId)?.Name ?? "라이벌") + "의 옛 기지";
        }

        /// <summary>A Vostok, an Ironwood.</summary>
        private static string WithArticle(string name) { return name; }

        private static string LowerFirst(string text) { return char.ToLowerInvariant(text[0]) + text.Substring(1); }

        private void GoQuiet(OutpostInstance outpost)
        {
            outpost.Silent = true;
            outpost.SilentSol = Sol;
            outpost.Raiders = 0;
            outpost.TheirWorker = false;
            outpost.Seen = false;
        }

        private static void AnswerAgain(OutpostInstance outpost)
        {
            outpost.Silent = false;
            outpost.Raiders = 0;
            outpost.TheirWorker = false;
            outpost.Seen = false;
        }

        private void AdvanceContact(TickReport report)
        {
            LoseRadiosInStorm(report);
            if (NextAmbushSol > 0 && Sol >= NextAmbushSol)
            {
                NextAmbushSol = Sol + 80 + _rng.NextInt(0, 40);
                AttackAnOutpost(report);
            }
            foreach (OutpostInstance outpost in _outposts.Where(o => o.Silent).ToList())
            {
                if (!outpost.IsTaken) WaitForTheRadio(outpost, report);
                else HoldTheirMine(outpost, report);
            }
        }

        /// <summary>On the first sol of a storm, half of them drop off the air.</summary>
        private void LoseRadiosInStorm(TickReport report)
        {
            bool stormBegins = Weather.IsStorming && !WasStorming;
            WasStorming = Weather.IsStorming;
            if (!stormBegins) return;
            foreach (OutpostInstance outpost in _outposts.Where(o => !o.Silent).ToList())
            {
                if (_rng.NextDouble() >= .5) continue;
                GoQuiet(outpost);
                report.AddNews("quiet", Called(outpost) + "이(가) 응답을 멈췄습니다");
            }
        }

        private void AttackAnOutpost(TickReport report)
        {
            List<OutpostInstance> open = _outposts.Where(CanBeStormed).ToList();
            if (open.Count == 0) return;
            OutpostInstance target = LeastGuarded(open);
            Rival foe = NearestTo(Map.ById(target.SiteId ?? ""), WouldRob);
            if (foe == null) return;

            int raiders = Math.Min(MostHolders, 1 + Sol / 120);
            foe.Blame -= RobberyWrong;
            string guards = NamesOf(GuardsAt(target));
            if (HoldOutpost(target, raiders, report))
            {
                report.AddNews("good", (guards == "" ? "옛 포탑들이" : guards + "이(가)") + " " + foe.Name + "의 약탈자들을 " + Called(target) + "에서 몰아냈습니다");
                return;
            }
            GoQuiet(target);
            target.Raiders = raiders - 1; // one of them stays to work it
            target.TheirWorker = true;
            target.RaidedBy = foe.Id;
            report.AddNews("quiet", Called(target) + "이(가) 응답을 멈췄습니다");
        }

        /// <summary>Caves cannot be seen from outside, and nobody storms a cliff.</summary>
        private bool CanBeStormed(OutpostInstance outpost)
        {
            return !outpost.Silent
                && outpost.Definition != OutpostCatalog.CaveColony
                && outpost.Definition.CrewSlots > 0
                && Map.ById(outpost.SiteId ?? "")?.Terrain != TerrainKind.Highland;
        }

        private void WaitForTheRadio(OutpostInstance outpost, TickReport report)
        {
            if (FlareLeft > 0 || Weather.IsStorming || Sol < outpost.SilentSol + SolsUntilNews) return;
            outpost.Silent = false;
            report.AddNews(OutpostNews, Called(outpost) + "이(가) 다시 무전에 응답합니다. 모두 무사합니다");
        }

        /// <summary>
        /// They stay, and what it makes goes into their store, until you drive them out or settle
        /// things with them (asked for, 2026-12-23).
        /// </summary>
        private void HoldTheirMine(OutpostInstance outpost, TickReport report)
        {
            Rival holder = RivalById(outpost.RaidedBy);
            if (holder == null || holder.Beaten || holder.HasAgreement)
            {
                AnswerAgain(outpost);
                report.AddNews(OutpostNews, (holder?.Name ?? "약탈자들") + "이(가) 떠났습니다. " + Called(outpost) + "은(는) 다시 당신 것입니다");
                return;
            }
            if (outpost.TheirWorker)
                holder.Stores = Math.Min(100.0, holder.Stores + OneWorkersShare(outpost));
            if (Sol > outpost.SilentSol && (Sol - outpost.SilentSol) % SolsBetweenNewcomers == 0) SendNewcomer(outpost);
            if (Sol >= outpost.SilentSol + SolsUntilNews) DriveOutWorkers(outpost, holder, report);
        }

        private static double OneWorkersShare(OutpostInstance outpost)
        {
            return outpost.Definition.ProductionPerSol.Values.Sum() / Math.Max(1, outpost.Definition.CrewSlots);
        }

        /// <summary>A worker first, if they have none there, and then one guard after another.</summary>
        private static void SendNewcomer(OutpostInstance outpost)
        {
            if (!outpost.TheirWorker) outpost.TheirWorker = true;
            else outpost.Raiders = Math.Min(MostHolders, outpost.Raiders + 1);
        }

        /// <summary>Whoever worked there gets home hurt, and then you know who did it.</summary>
        private void DriveOutWorkers(OutpostInstance outpost, Rival holder, TickReport report)
        {
            List<CrewMember> workers = AliveAmong(outpost.AssignedCrewIds);
            foreach (CrewMember member in workers)
            {
                DetachFromCurrentOutpost(member);
                Wound(member, 8, report);
            }
            if (outpost.Seen && workers.Count == 0) return;
            outpost.Seen = true;
            report.AddNews(OutpostNews, holder.Name + "이(가) " + Called(outpost) + "을(를) 점령했습니다"
                + (workers.Count > 0 ? ". " + NamesOf(workers) + "이(가) 다쳐서 돌아왔습니다" : ""));
        }

        /// <summary>A drone overhead: it relays the radio, or shows who is really there.</summary>
        private News Overfly(OutpostInstance outpost)
        {
            if (!outpost.Silent) return new News("good", "공중에서 보니 " + Called(outpost) + "은(는) 괜찮아 보입니다");
            if (outpost.IsTaken)
            {
                outpost.Seen = true;
                return new News(OutpostNews, (RivalById(outpost.RaidedBy)?.Name ?? "누군가") + "이(가) "
                    + Called(outpost) + "을(를) 점령했습니다. 지원을 보내세요");
            }
            outpost.Silent = false;
            return new News(OutpostNews, Called(outpost) + "은(는) 괜찮습니다. 드론이 무전 연결을 고쳤습니다");
        }

        // -------------------------------------------------------- sending help ---

        private bool IsHelpOnItsWay(string outpostId)
        {
            return _missions.Any(m => m.Kind == MissionKind.Defend && m.RivalId == outpostId);
        }

        /// <summary>Sends people to an outpost that has gone quiet. Null, or why not.</summary>
        public string SendHelp(string outpostId, IList<string> crewIds)
        {
            OutpostInstance outpost = OutpostById(outpostId);
            if (outpost == null || !outpost.Silent) return "그곳에는 문제가 없습니다";
            List<CrewMember> team = KnownAmong(crewIds);
            if (team.Count == 0) return "누군가 고르세요";
            if (team.Count > 4) return "최대 네 명입니다";
            if (!team.All(c => c.CanEva && CanDefend(c))) return "그 팀에 갈 수 없는 사람이 있습니다";
            if (IsHelpOnItsWay(outpostId)) return "지원이 이미 가고 있습니다";
            if (PendingRaid != null) return "기지가 공격받고 있습니다";
            if (!Resources.Has(ResourceKind.Fuel, DefendFuel)) return "연료가 " + DefendFuel.ToString("F0") + " 필요합니다";

            Resources.Consume(ResourceKind.Fuel, DefendFuel);
            foreach (CrewMember member in team) LeavePostFor(member, AssignmentKind.Mission);
            _missions.Add(new Operation
            {
                RivalId = outpostId,
                Kind = MissionKind.Defend,
                CrewIds = crewIds.ToList(),
                ReturnSol = Sol + DefendSols,
            });
            return null;
        }

        private void FinishDefence(Operation mission, TickReport report)
        {
            OutpostInstance outpost = OutpostById(mission.RivalId);
            List<CrewMember> team = AliveAmong(mission.CrewIds);
            foreach (CrewMember member in team) Free(member);
            if (outpost == null || team.Count == 0) return;
            if (!outpost.Silent)
            {
                report.AddNews("good", NamesOf(team) + "이(가) " + Called(outpost) + "에서 돌아왔습니다. 모두 무사했습니다");
                return;
            }
            if (!outpost.IsTaken)
            {
                outpost.Silent = false;
                report.AddNews(OutpostNews, NamesOf(team) + "이(가) " + Called(outpost) + "에 도착했습니다. 무전 문제였고 시설은 무사합니다");
                return;
            }

            if (outpost.Raiders == 0)
            {
                TakeBack(outpost, team, report);
                return;
            }

            Skirmish fight = FightForOutpost(outpost, team, report);
            if (fight.Fighters.Any(f => f.Friendly && !f.Down))
            {
                TakeBack(outpost, team, report);
                return;
            }
            outpost.Raiders = Math.Max(1, outpost.Raiders - fight.RaidersDown);
            outpost.Seen = true;
            outpost.TheirWorker = false;
            report.AddNews(OutpostNews, NamesOf(team) + "은(는) 밀려났습니다. " + outpost.Raiders + "이(가) 아직 "
                + Called(outpost) + "을(를) 쥐고 있지만, 그들의 일꾼은 달아났습니다");
        }

        /// <summary>Fought by the same rules as a raid on the base, so guns, armour and training count.</summary>
        private Skirmish FightForOutpost(OutpostInstance outpost, List<CrewMember> team, TickReport report)
        {
            List<Fighter> fighters = team.Select((member, i) => FighterFor(member, i * 1.5, 0)).ToList();
            for (int k = 0; k < outpost.Raiders; k++)
                fighters.Add(Skirmish.Raider("r" + k, Math.Min(3, Sol / 110), k * 1.5, 14));
            Structure post = new Structure { Id = "post", X = 0, Z = -4, Radius = 2, Target = true };

            Skirmish fight = new Skirmish(new SeededRandom(_rng.NextInt(1, 1000000)), fighters, new[] { post });
            fight.RunToEnd();
            foreach (Fighter fighter in fight.Fighters.Where(f => f.Friendly))
            {
                CrewMember member = CrewById(fighter.Id);
                Teach(member, Field.Combat, Experience.PerFight, report);
                if (fighter.Down) Wound(member, 7, report);
            }
            return fight;
        }

        private void TakeBack(OutpostInstance outpost, List<CrewMember> team, TickReport report)
        {
            Rival foe = RivalById(outpost.RaidedBy);
            bool caughtOne = PrisonerOf == null && foe != null && !foe.Beaten;
            if (caughtOne) TakePrisoner(foe);
            AnswerAgain(outpost);
            report.AddNews(OutpostNews, NamesOf(team) + "이(가) " + Called(outpost) + "을(를) 되찾았습니다"
                + (caughtOne ? " 그리고 그중 하나를 사로잡았습니다" : ""));
        }
    }
}
