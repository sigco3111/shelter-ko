using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// ONE HUNTER, ONE OUTLAW. You say who and how much it may cost. The hunter listens around, buys secrets and
    /// papers, and you hear from them only when it matters (asked for, 2026-12-23). A team storms a camp; a hunter
    /// waits until the leader is alone, so patience does here what numbers do there.
    /// </summary>
    public sealed partial class MarsColony
    {
        private const int MostBodyguards = 2, SolsInSight = 4, SolsOfRestAfterDefeat = 7;
        private const double Living = 1.0, SecretCost = 5.0, SecretCostPerSkill = 2.0, PapersCost = 10.0;
        private const double SecretForSale = .35, IsALie = .3, FirstLead = .35, KnowsTheCamp = .7, AfterSlippingAway = .3;

        /// <summary>What a hunter can be sent off with.</summary>
        public static readonly IReadOnlyList<double> HuntBudgets = new[] { 30.0, 60.0, 120.0 };

        private IEnumerable<Operation> Manhunts { get { return _missions.Where(m => m.Kind == MissionKind.Manhunt); } }

        public Operation ManhuntFor(string gangId) { return Manhunts.FirstOrDefault(m => m.RivalId == gangId); }

        private CrewMember HunterOf(Operation hunt) { return AliveAmong(hunt.CrewIds).FirstOrDefault(); }

        // -------------------------------------------------------------- your part ---

        /// <summary>Sends somebody after them, whether or not you know where they are. Null, or why not.</summary>
        public string StartManhunt(string gangId, string crewId, double budget)
        {
            Gang gang = GangById(gangId);
            CrewMember hunter = CrewById(crewId);
            if (gang == null || !gang.IsAround()) return "이제 아무도 없습니다";
            if (hunter == null) return "누군가 고르세요";
            if (RoleOf(hunter) != StandingOrder.Guard) return "보안 인원만 할 수 있습니다";
            if (!hunter.CanEva || !CanDefend(hunter)) return hunter.Name + " cannot go right now";
            if (_missions.Any(m => m.RivalId == gangId)) return "이미 누군가 쫓고 있습니다";
            if (budget <= 0.0) return "쓸 자금이 필요합니다";
            if (!Affords(budget)) return "자재가 " + budget.ToString("F0") + " 필요합니다";
            Resources.Consume(ResourceKind.Materials, budget);
            LeavePostFor(hunter, AssignmentKind.Mission);
            _missions.Add(new Operation
            {
                RivalId = gangId,
                Kind = MissionKind.Manhunt,
                CrewIds = new List<string> { crewId },
                ReturnSol = int.MaxValue,
                Pursuit = new Pursuit { Budget = budget, Trail = gang.IsKnown ? FirstLead : 0.0 },
            });
            return null;
        }

        public string AddToHunt(string gangId, double amount)
        {
            Operation hunt = ManhuntFor(gangId);
            if (hunt == null) return "아무도 쫓고 있지 않습니다";
            if (!Affords(amount)) return "자재가 " + amount.ToString("F0") + " 필요합니다";
            Resources.Consume(ResourceKind.Materials, amount);
            hunt.Pursuit.Budget += amount;
            hunt.Pursuit.IsBroke = false;
            return null;
        }

        /// <summary>The hunter comes home with whatever is left.</summary>
        public string CallHunterHome(string gangId)
        {
            Operation hunt = ManhuntFor(gangId);
            if (hunt == null) return "아무도 쫓고 있지 않습니다";
            hunt.IsAtCamp = false;
            hunt.Pursuit.Verdict = Verdict.None;
            hunt.ReturnSol = Sol + 1;
            return null;
        }

        /// <summary>Once they are in sight. It is done by the next sol.</summary>
        public string EndManhunt(string gangId, Verdict verdict)
        {
            Operation hunt = ManhuntFor(gangId);
            if (hunt == null || !hunt.IsAtCamp || hunt.Won != null) return "아직 시야에 없습니다";
            hunt.Pursuit.Verdict = verdict;
            hunt.ReturnSol = Sol + 1;
            return null;
        }

        /// <summary>The chance that the hunter gets them. Taking somebody alive is harder.</summary>
        public double ManhuntOdds(Operation hunt, Verdict verdict)
        {
            Gang gang = GangById(hunt.RivalId);
            CrewMember hunter = HunterOf(hunt);
            if (gang == null || hunter == null) return 0.0;
            bool isKill = verdict == Verdict.Kill;
            return Clamp(.5 + hunter.LevelIn(Field.Combat) * .07 + (FirepowerOf(hunter) + hunter.Armour) * .04
                - gang.Skill * .05 - (Facing(hunt, gang) - 1) * .07
                + (isKill ? .15 : 0.0) + (!isKill && hunter.Knows(Talent.JiuJitsu) ? .15 : 0.0));
        }

        // ---------------------------------------------------------- the hunter's part ---

        private void AdvanceManhunts(TickReport report)
        {
            foreach (Operation hunt in Manhunts.Where(m => m.ReturnSol == int.MaxValue).ToList())
            {
                Gang gang = GangById(hunt.RivalId);
                CrewMember hunter = HunterOf(hunt);
                if (hunter == null) _missions.Remove(hunt);
                else if (gang == null || !gang.IsAround()) hunt.ReturnSol = Sol + 1;
                else if (hunt.IsAtCamp) KeepWatch(hunt);
                else Follow(hunt, gang, hunter, report);
            }
        }

        /// <summary>Told nothing, a hunter does the decent thing.</summary>
        private void KeepWatch(Operation hunt)
        {
            if (Sol >= hunt.Pursuit.InSightUntilSol) EndManhunt(hunt.RivalId, Verdict.Arrest);
        }

        private void Follow(Operation hunt, Gang gang, CrewMember hunter, TickReport report)
        {
            Pursuit pursuit = hunt.Pursuit;
            double before = pursuit.Trail;
            Teach(hunter, Field.Spying, Experience.PerSolAbroad, report);
            pursuit.Trail += Pace(gang, hunter) * (pursuit.IsBroke ? .3 : 1.0);
            if (!pursuit.IsBroke) SpendOnTheTrail(hunt, gang, hunter, report);
            if (GetsNoticed(hunt, gang, hunter, report)) return;
            TellOfProgress(hunt, gang, hunter, before, report);
        }

        private static double Pace(Gang gang, CrewMember hunter)
        {
            return (.035 + .012 * hunter.LevelIn(Field.Spying))
                * (hunter.Knows(Talent.Tracking) ? 1.4 : 1.0) * (hunter.Knows(Talent.Surveillance) ? 1.2 : 1.0)
                / (1.0 + gang.Men * .06 + gang.Skill * .1);
        }

        /// <summary>A bed, papers, and whatever somebody in the know is asking for.</summary>
        private void SpendOnTheTrail(Operation hunt, Gang gang, CrewMember hunter, TickReport report)
        {
            Pursuit pursuit = hunt.Pursuit;
            Spend(hunt, gang, hunter, Living, report);
            if (!pursuit.HasPapers && pursuit.Trail > .2)
                pursuit.HasPapers = Spend(hunt, gang, hunter, hunter.Knows(Talent.Evasion) ? PapersCost / 2.0 : PapersCost, report);
            if (pursuit.IsBroke || _rng.NextDouble() >= SecretForSale) return;

            double price = Math.Round((SecretCost + SecretCostPerSkill * gang.Skill) * (hunter.Knows(Talent.Surveillance) ? .7 : 1.0));
            bool isLie = _rng.NextDouble() < IsALie, seesThrough = _rng.NextDouble() < hunter.LevelIn(Field.Spying) * .2;
            if (isLie && seesThrough) return;
            if (!Spend(hunt, gang, hunter, price, report)) return;
            if (isLie) report.AddNews("lead", hunter.Name + "이(가) 정보에 " + price.ToString("F0") + "을(를) 썼습니다. 거짓이었습니다");
            else pursuit.Trail += .08 + _rng.NextDouble() * .1;
        }

        /// <summary>False when there is not enough left. Then they go on slowly, and ask for more.</summary>
        private static bool Spend(Operation hunt, Gang gang, CrewMember hunter, double amount, TickReport report)
        {
            Pursuit pursuit = hunt.Pursuit;
            if (pursuit.IsBroke) return false;
            if (pursuit.Spent + amount > pursuit.Budget)
            {
                pursuit.IsBroke = true;
                report.AddNews("broke", hunter.Name + "은(는) 자금이 바닥났지만 여전히 " + gang.Called() + "을(를) 쫓고 있습니다");
                return false;
            }
            pursuit.Spent += amount;
            gang.HuntCost += amount;
            return true;
        }

        /// <summary>The outlaw turns round. They run, or they take whoever is following them.</summary>
        private bool GetsNoticed(Operation hunt, Gang gang, CrewMember hunter, TickReport report)
        {
            double risk = Math.Max(.005, .02 + gang.Skill * .008 - hunter.LevelIn(Field.Spying) * .005);
            bool canSlipAway = hunter.Knows(Talent.Evasion);
            if (Testing || _rng.NextDouble() >= risk * (canSlipAway ? 1.0 - SlipsAway : 1.0)) return false;
            bool isTaken = !canSlipAway && !HoldsSomebody(gang) && _rng.NextDouble() < .5;
            if (isTaken)
            {
                _missions.Remove(hunt);
                Hold(hunter, gang);
                report.AddNews("kidnap", gang.Title() + "이(가) " + hunter.Name + "을(를) 알아채고 잡아갔습니다");
                return true;
            }
            hunt.Pursuit.Trail = Math.Min(hunt.Pursuit.Trail, AfterSlippingAway);
            PitchCamp(gang);
            report.AddNews("lead", gang.Title() + "이(가) " + hunter.Name + "을(를) 알아채고 자리를 옮겼습니다");
            return true;
        }

        private void TellOfProgress(Operation hunt, Gang gang, CrewMember hunter, double before, TickReport report)
        {
            Pursuit pursuit = hunt.Pursuit;
            bool Passed(double mark) { return before < mark && pursuit.Trail >= mark; }
            // Not only on the sol the trail ends: whoever is this close must never be left looking for good.
            if (pursuit.Trail >= 1.0)
            {
                gang.IsKnown = true;
                hunt.IsAtCamp = true;
                pursuit.InSightUntilSol = Sol + SolsInSight;
                report.AddNews("sighted", hunter.Name + "이(가) " + gang.Leader + "을(를) 시야에 두었습니다");
            }
            else if (Passed(KnowsTheCamp) && !gang.IsKnown)
            {
                gang.IsKnown = true;
                report.AddNews("lead", hunter.Name + " knows where " + gang.Called() + (gang.Men == 1 ? " sleeps" : " sleep"));
            }
            else if (Passed(FirstLead)) report.AddNews("lead", hunter.Name + "이(가) " + gang.Leader + "을(를) 본 사람을 찾았습니다");
        }

        // ------------------------------------------------------------- how it ends ---

        private void FinishManhunt(Operation hunt, TickReport report)
        {
            Gang gang = GangById(hunt.RivalId);
            CrewMember hunter = HunterOf(hunt);
            Pursuit pursuit = hunt.Pursuit;
            Resources.Add(ResourceKind.Materials, pursuit.Budget - pursuit.Spent);
            if (hunter == null) return;
            Free(hunter);
            if (hunt.Won == true)
            {
                // the shootout is over, and what they had is already yours
                Teach(hunter, Field.Combat, Experience.PerFight, report);
                Teach(hunter, Field.Spying, Experience.PerMission, report);
                report.AddNews("good", hunter.Name + "이(가) 돌아왔습니다");
                return;
            }
            if (gang == null || !gang.IsAround())
            {
                report.AddNews("spy", hunter.Name + "이(가) 돌아왔습니다. 다른 누군가가 먼저 닿았습니다");
                return;
            }
            bool isOver = hunt.Won != null || pursuit.Verdict != Verdict.None;
            if (!isOver)
            {
                report.AddNews("spy", hunter.Name + "이(가) " + gang.Called() + "을(를) 포기하고 돌아왔습니다");
                return;
            }
            // whoever pulled the trigger in person was not making an arrest
            Verdict verdict = hunt.Won != null ? Verdict.Kill : pursuit.Verdict;
            Teach(hunter, Field.Combat, Experience.PerFight, report);
            Teach(hunter, Field.Spying, Experience.PerMission, report);
            if (hunt.Won == null && _rng.NextDouble() < ManhuntOdds(hunt, verdict)) BringIn(gang, hunter, verdict, report);
            else GetAway(gang, hunter, hunt.Won != null, report);
        }

        private void BringIn(Gang gang, CrewMember hunter, Verdict verdict, TickReport report)
        {
            bool isAlive = verdict == Verdict.Arrest, hadPeople = gang.Men > 1;
            string how = hunter.Name + (isAlive ? " arrested " : " killed ") + gang.Leader
                + (hadPeople ? ". Without a leader the " + gang.Name + " fell apart" : "");
            BreakUp(gang, new List<CrewMember> { hunter }, how, isAlive, report);
            if (!isAlive || PrisonerOf != null) return;
            TakePrisoner(WhoIs(gang.Id));
            report.AddNews("prisoner", gang.Leader + "이(가) 당신의 감방에 있습니다");
        }

        private void GetAway(Gang gang, CrewMember hunter, bool wasInPerson, TickReport report)
        {
            // in person the shootout has already said who was hurt
            if (!wasInPerson) RollForWounds(new List<CrewMember> { hunter }, .4, SolsOfRestAfterDefeat, report);
            PitchCamp(gang);
            report.AddNews("fail", gang.Leader + "이(가) " + hunter.Name + "에게서 달아났습니다." + LossesAmong(new List<CrewMember> { hunter }));
        }

        /// <summary>For test mode: whoever is being hunted is found next sol.</summary>
        private string CheatFound()
        {
            foreach (Operation hunt in Manhunts) hunt.Pursuit.Trail = 1.0;
            return "추적이 뜨겁습니다";
        }
    }
}
