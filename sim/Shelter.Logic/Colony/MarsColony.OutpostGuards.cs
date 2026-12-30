using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// SIX GUARDS, AND MORE PLACES THAN THAT TO LOOK AFTER. An empty mine can be robbed or taken over; one with
    /// a guard cannot be, or not easily. But whoever is out there is not at home when a raid comes (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        public const int GuardsPerOutpost = 2;

        public IEnumerable<CrewMember> GuardsAt(OutpostInstance outpost)
        {
            return LivingCrew.Where(c =>
                c.Watching == outpost.Id && c.Assignment == AssignmentKind.Security && !c.IsInjured);
        }

        public static bool IsOutThere(CrewMember member)
        {
            return member.Watching != null && member.Assignment == AssignmentKind.Security;
        }

        /// <summary>One guard goes to live there: the best who is at home. Null, or why not.</summary>
        public string GuardOutpost(string outpostId)
        {
            string refusal = WhyNoRoomForGuardAt(outpostId);
            if (refusal != null) return refusal;

            CrewMember best = Defenders().Where(c => !IsOutThere(c)).OrderByDescending(c => c.LevelIn(Field.Combat)).FirstOrDefault();
            if (best == null) return Guards.Any() ? "보낼 경비가 없습니다" : "경비가 없습니다";
            return StationGuard(best, outpostId);
        }

        /// <summary>
        /// This guard goes to live there, from the base or straight from another outpost. Null, or why not.
        /// </summary>
        public string SendGuard(string crewId, string outpostId)
        {
            CrewMember guard = CrewById(crewId);
            string refusal = WhyCannotGuard(guard, outpostId) ?? WhyNoRoomForGuardAt(outpostId);
            return refusal ?? StationGuard(guard, outpostId);
        }

        /// <summary>This guard leaves their outpost and guards the base again. Null, or why not.</summary>
        public string CallGuardHome(string crewId)
        {
            CrewMember guard = CrewById(crewId);
            if (guard == null || guard.Status == CrewStatus.Dead) return "그들은 여기 없습니다";
            if (guard.Watching == null || IsAway(guard)) return "그들은 전초기지를 지키고 있지 않습니다";
            guard.Watching = null;
            return null;
        }

        /// <summary>Everybody guarding that place comes home.</summary>
        public string LeaveOutpost(string outpostId)
        {
            List<CrewMember> guards = LivingCrew.Where(c => c.Watching == outpostId).ToList();
            if (guards.Count == 0) return "그곳에 경비가 없습니다";
            foreach (CrewMember guard in guards) guard.Watching = null;
            return null;
        }

        private static string WhyCannotGuard(CrewMember member, string outpostId)
        {
            if (member == null || member.Status == CrewStatus.Dead) return "그들은 여기 없습니다";
            if (RoleOf(member) != StandingOrder.Guard) return "경비만 할 수 있습니다";
            if (member.Assignment == AssignmentKind.Captive) return "붙잡혀 있습니다";
            if (IsAway(member)) return "일하러 나가 있습니다";
            if (!member.IsAvailable) return member.IsInjured ? "다쳤습니다" : "너무 아파서 갈 수 없습니다";
            return member.Watching == outpostId ? "이미 그곳에 있습니다" : null;
        }

        private string WhyNoRoomForGuardAt(string outpostId)
        {
            OutpostInstance outpost = OutpostById(outpostId);
            if (outpost == null) return "그곳에는 아무것도 없습니다";
            if (outpost.Silent) return "먼저 그곳에 무슨 일이 있었는지 확인하세요";
            return LivingCrew.Count(c => c.Watching == outpostId) >= GuardsPerOutpost ? "경비 두 명이면 충분합니다" : null;
        }

        private string StationGuard(CrewMember guard, string outpostId)
        {
            if (PendingRaid != null) return "기지가 공격받고 있습니다";
            guard.Watching = outpostId;
            DetachFromCurrentModule(guard);
            guard.AssignTo(AssignmentKind.Security);
            return null;
        }

        /// <summary>Whether the guards there drive off that many. They learn from it either way.</summary>
        private bool HoldOutpost(OutpostInstance outpost, int raiders, TickReport report)
        {
            List<CrewMember> guards = GuardsAt(outpost).Concat(HelpByRail(outpost)).ToList();
            double walls = WallsOf(outpost);
            if (guards.Count == 0 && walls <= 0.0) return false;

            double ours = walls + guards.Sum(c =>
                1.0 + LevelBeside(c, Field.Combat, guards) * .5 + (FirepowerOf(c) + c.Armour) * .25);
            bool held = _rng.NextDouble() < Clamp(.55 + (ours - raiders) * .15);
            foreach (CrewMember guard in guards)
            {
                Teach(guard, Field.Combat, Experience.PerMission, report);
                if (_rng.NextDouble() < (held ? .15 : .5)) Wound(guard, 7, report);
                if (!held) guard.Watching = null;
            }
            return held;
        }

        /// <summary>They go where nobody is watching, if there is such a place.</summary>
        private OutpostInstance LeastGuarded(List<OutpostInstance> outposts)
        {
            return outposts.OrderBy(o => GuardsAt(o).Count() + WallsOf(o) / 2.0).ThenBy(o => _rng.NextDouble()).First();
        }

        /// <summary>
        /// One of their spies helps himself at a place of yours, instead of breaking something at home.
        /// False when there was nothing to rob.
        /// </summary>
        private bool RobOutpost(Rival thief, TickReport report)
        {
            List<OutpostInstance> open = _outposts
                .Where(o => !o.Silent && o.Definition.CrewSlots > 0 && o.Definition != OutpostCatalog.CaveColony)
                .ToList();
            if (open.Count == 0) return false;

            OutpostInstance target = LeastGuarded(open);
            List<CrewMember> guards = GuardsAt(target).ToList();
            string place = LowerFirst(Called(target));
            if (guards.Count > 0 && _rng.NextDouble() < OddsOfCatchingThief(guards))
            {
                bool roomForPrisoner = PrisonerOf == null;
                if (roomForPrisoner) TakePrisoner(thief);
                report.AddNews(roomForPrisoner ? "prisoner" : "good",
                    guards[0].Name + " caught " + WithArticle(thief.Name) + " spy robbing " + place);
                return true;
            }

            double stolen = Math.Min(20.0, Resources.AmountOf(ResourceKind.Materials));
            if (stolen < 1.0) return false;
            Resources.Consume(ResourceKind.Materials, stolen);
            report.AddNews("raid", UpperFirst(WithArticle(thief.Name)) + " spy took " + stolen.ToString("F0") + " materials from " + place
                + (guards.Count == 0 ? ". Nobody was on guard" : ""));
            return true;
        }

        private static double OddsOfCatchingThief(List<CrewMember> guards)
        {
            return Clamp(.55 + guards.Count * .15 + guards.Max(c => c.LevelIn(Field.Combat)) * .04);
        }
    }
}
