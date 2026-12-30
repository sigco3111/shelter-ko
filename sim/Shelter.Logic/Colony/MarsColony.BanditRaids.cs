using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// What a gang does to you. They are careful: guards, a wall and a mast send them somewhere else, and only a big
    /// gang facing few defenders comes in the open (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        private const int OpenAttackFrom = 5, HackerSkill = 3, WreckerSkill = 2, SolsToGiveIn = 14, SolsOfWarning = 2;
        private const double WorthTheRisk = .4, TakesSomebody = .5, HacksRobot = .35, WrecksSomething = .3;
        private const double LeavesTracks = .5, MostTaken = .15;

        private static readonly ResourceKind[] WorthStealing =
        {
            ResourceKind.Food, ResourceKind.LifeSupport, ResourceKind.Materials,
        };

        /// <summary>The chance that they get in and out unseen.</summary>
        public double SneakOdds(Gang gang)
        {
            bool hasWall = BestTier(ModuleType.Wall) > 0, hasMast = BestTier(ModuleType.Watchtower) > 0;
            return Clamp(.62 + gang.Skill * .06
                - Defenders().Count() * .09
                - _modules.Count(m => m.Definition.Type == ModuleType.Turret && m.IsOperational) * .04
                - (hasWall ? .12 : 0.0)
                - (hasMast ? .15 : 0.0));
        }

        /// <summary>False when there is nothing here that is worth the risk.</summary>
        private bool ComeForYou(Gang gang, TickReport report)
        {
            if (gang.Men >= OpenAttackFrom && gang.Men > Defenders().Count())
            {
                gang.AttackSol = Sol + SolsOfWarning;
                gang.IsKnown = true;
                report.AddNews("raid", gang.Title() + "이(가) " + SolsOfWarning + "솔 뒤 옵니다. " + gang.Men + "명입니다");
                return true;
            }
            if (!HoldsSomebody(gang) && _rng.NextDouble() < TakesSomebody && KidnapWorker(gang, report)) return true;
            if (SneakOdds(gang) < WorthTheRisk) return false;
            if (_rng.NextDouble() < SneakOdds(gang)) GetIn(gang, report);
            else GetCaught(gang, report);
            return true;
        }

        private void AttackInTheOpen(Gang gang)
        {
            gang.AttackSol = 0;
            PendingRaid = new Raid
            {
                RivalId = gang.Id,
                Count = Math.Min(LargestRaid, gang.Men),
                Quality = Math.Min(MostQuality, gang.Skill),
            };
        }

        /// <summary>Whoever went down is gone for good. A gang that lost most of its people falls apart.</summary>
        private void AfterOpenAttack(Gang gang, int down, TickReport report)
        {
            string name = gang.Called();
            gang.Men = Math.Max(0, gang.Men - down);
            if (gang.Men <= 1) Disband(gang, name + "의 끝이었습니다", report);
        }

        // ------------------------------------------------------ outside the walls ---

        /// <summary>Somebody at work far from home with no guard beside them.</summary>
        private bool KidnapWorker(Gang gang, TickReport report)
        {
            List<OutpostInstance> lonely = _outposts
                .Where(o => CanBeStormed(o) && !GuardsAt(o).Any() && AliveAmong(o.AssignedCrewIds).Count > 0)
                .ToList();
            if (lonely.Count == 0) return false;
            OutpostInstance place = lonely[_rng.NextInt(0, lonely.Count)];
            CrewMember victim = AliveAmong(place.AssignedCrewIds)[0];
            DetachFromCurrentOutpost(victim);
            Hold(victim, gang);
            report.AddNews("kidnap", gang.Title() + "이(가) " + Called(place) + "에서 " + victim.Name + "을(를) 데려갔습니다");
            return true;
        }

        private void Hold(CrewMember victim, Gang gang)
        {
            Capture(victim, WhoIs(gang.Id));
            gang.CaptiveJoinsSol = Sol + SolsToGiveIn;
            gang.IsKnown = true; // they want you to know where to bring the ransom
        }

        public IEnumerable<CrewMember> HeldByGang(Gang gang) { return LivingCrew.Where(c => HeldBy(c.Id) == gang.Id); }

        private bool HoldsSomebody(Gang gang) { return HeldByGang(gang).Any(); }

        /// <summary>Nobody paid and nobody came. In the end it is easier to belong.</summary>
        private void WearDownCaptive(Gang gang, TickReport report)
        {
            if (Testing || Sol < gang.CaptiveJoinsSol) return;
            foreach (CrewMember captive in HeldByGang(gang).ToList())
            {
                _heldBy.Remove(captive.Id);
                _crew.Remove(captive);
                if (captive.Gun != null) gang.Goods.Add(captive.Gun);
                gang.Men = Math.Min(LargestGang, gang.Men + 1);
                report.AddNews("fail", captive.Name + (captive.IsHumanoid ? "은(는) 이제 " : "은(는) 기다리다 지쳐 ") + gang.Called() + (captive.IsHumanoid ? "을(를) 위해 일합니다" : "에 합류했습니다"));
            }
        }

        private void SetFree(Gang gang)
        {
            foreach (CrewMember captive in HeldByGang(gang).ToList()) BringBack(captive);
        }

        private void HandOver(Gang from, Gang to)
        {
            foreach (CrewMember captive in HeldByGang(from).ToList()) _heldBy[captive.Id] = to.Id;
            to.CaptiveJoinsSol = Math.Max(to.CaptiveJoinsSol, from.CaptiveJoinsSol);
        }

        // ------------------------------------------------------- inside the walls ---

        private void GetIn(Gang gang, TickReport report)
        {
            CrewMember robot = LivingCrew.FirstOrDefault(c => c.IsHumanoid && CanDefend(c) && RoleOf(c) != StandingOrder.Guard);
            if (robot != null && gang.Skill >= HackerSkill && !HomeKnows(Talent.ElectronicWarfare) && !HoldsSomebody(gang) && _rng.NextDouble() < HacksRobot)
            {
                Hold(robot, gang);
                report.AddNews("kidnap", gang.Title() + "이(가) " + robot.Name + "을(를) 해킹해 데려갔습니다");
                return;
            }
            bool isOpen = BestTier(ModuleType.Wall) == 0;
            ModuleInstance target = isOpen && gang.Skill >= WreckerSkill && _rng.NextDouble() < WrecksSomething ? SomethingToWreck() : null;
            string what;
            if (target != null)
            {
                BreakDown(target, report);
                gang.CostYou += target.Definition.RepairCostMaterials;
                what = " 경비를 뚫고 " + target.Definition.DisplayName + "을(를) 부쉈습니다";
            }
            else what = " 몰래 들어와 " + TakeSupplies(gang) + "을(를) 가져갔습니다";
            report.AddNews("theft", gang.Title() + what + FollowTracks(gang));
        }

        private ModuleInstance SomethingToWreck()
        {
            List<ModuleInstance> targets = _modules
                .Where(m => m.IsOperational && m.Definition.Type != ModuleType.Habitat && !IsChosenPost(m.Definition.Type))
                .ToList();
            return targets.Count == 0 ? null : targets[_rng.NextInt(0, targets.Count)];
        }

        /// <summary>Of what you have most of, and never so much that it kills you.</summary>
        private string TakeSupplies(Gang gang)
        {
            ResourceKind kind = WorthStealing.OrderByDescending(k => Resources.FractionOf(k)).First();
            double amount = Math.Floor(Math.Min(20.0 + 10.0 * gang.Men, Resources.AmountOf(kind) * MostTaken));
            Resources.Consume(kind, amount);
            gang.Loot += amount;
            gang.CostYou += amount;
            gang.Jobs++;
            string name = kind == ResourceKind.LifeSupport ? "water" : kind.ToString().ToLowerInvariant();
            return amount.ToString("F0") + " " + name;
        }

        private string FollowTracks(Gang gang)
        {
            if (gang.IsKnown || (!HomeKnows(Talent.Tracking) && _rng.NextDouble() >= LeavesTracks)) return "";
            gang.IsKnown = true;
            return ". 발자국이 야영지로 이어집니다";
        }

        private void GetCaught(Gang gang, TickReport report)
        {
            CrewMember guard = Defenders().OrderByDescending(c => c.LevelIn(Field.Combat)).FirstOrDefault();
            string name = gang.Called();
            if (guard == null)
            {
                report.AddNews("good", gang.Title() + "이(가) 들어오려다 달아났습니다");
                return;
            }
            Teach(guard, Field.Combat, Experience.PerMission, report);
            gang.Men--;
            bool isRoomInCell = PrisonerOf == null;
            if (isRoomInCell) TakePrisoner(WhoIs(gang.Id));
            report.AddNews(isRoomInCell ? "prisoner" : "good", gang.IsAround()
                ? guard.Name + " caught one of " + name + " sneaking in"
                : guard.Name + " caught " + name + " sneaking in");
            if (!gang.IsAround()) SetFree(gang);
        }
    }
}
