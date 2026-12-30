using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Mission;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// TEST MODE. For whoever is making the game, not for playing it: buildings finish the moment
    /// they are ordered, stores stay full, nobody stays hurt, and anything can be made to happen now.
    /// Everything still goes through the real rules, so what works here works in the game.
    /// </summary>
    public sealed partial class MarsColony
    {
        public bool Testing { get; internal set; }

        /// <summary>Whether there are materials for it. Always, when testing.</summary>
        private bool Affords(double materials) { return Testing || Resources.Has(ResourceKind.Materials, materials); }

        public void SetTesting(bool on)
        {
            Testing = on;
            if (!on) return;
            MeetEverybody();
            FinishBuilding();
            Refresh();
        }

        /// <summary>Fills every store and gets everybody and everything ready to go again.</summary>
        internal void Refresh()
        {
            foreach (ResourceKind kind in ResourcePool.AllKinds) Resources.Add(kind, Resources.CapOf(kind));
            VehicleReadySol = Math.Min(VehicleReadySol, Sol);
            RoverReadySol = Math.Min(RoverReadySol, Sol);
            _drones.RemoveAll(d => d.TargetId == DroneFlight.Charging || d.TargetId == DroneFlight.Rebuilding);
            foreach (CrewMember member in LivingCrew)
            {
                while (member.IsInjured) member.HealOneSol(100.0);
            }
        }

        /// <summary>Everything on the build list is done, now. Returns what was finished.</summary>
        public string FinishBuilding()
        {
            TickReport unread = new TickReport();
            List<string> finished = new List<string>();
            foreach (ConstructionProject project in _building.ToList())
            {
                _building.Remove(project);
                CompleteProject(project, unread);
                finished.Add(project.What);
            }
            Refresh();
            return string.Join(", ", finished);
        }

        /// <summary>Makes one thing happen. Returns what to say about it, or null when it could not.</summary>
        public string Cheat(string what)
        {
            if (!Testing) return null;
            Rival foe = _rivals.Where(r => !r.Beaten).OrderBy(r => r.Relation).FirstOrDefault();
            return what switch
            {
                "people" => CheatPeople(),
                "skills" => CheatSkills(),
                "map" => CheatMap(),
                "earth" => CheatEarth(),
                "robots" => CheatRobots(),
                "science" => CheatScience(),
                "flare" => CheatFlare(),
                "meteor" => CheatMeteor(),
                "quake" => CheatQuake(),
                "quiet" => CheatQuiet(),
                "landing" => CheatLanding(),
                "bandits" => CheatBandits(),
                "found" => CheatFound(),
                "guns" => CheatGuns(),
                "city" => CheatCity(),
                _ => foe == null ? null : CheatWith(foe, what),
            };
        }

        /// <summary>The things that take a neighbour: whoever likes you least.</summary>
        private string CheatWith(Rival foe, string what)
        {
            return what switch
            {
                "raid" => CheatRaid(foe),
                "prisoner" => CheatPrisoner(foe),
                "war" => CheatWar(foe),
                "caught" => CheatCaught(foe),
                "revolt" => CheatRevolt(foe),
                "ally" => CheatAlly(foe),
                "plea" => CheatPlea(foe),
                "bids" => CheatBids(foe),
                "robbed" => CheatRobbery(foe),
                "siege" => CheatSiege(foe),
                _ => null,
            };
        }

        private string CheatPeople()
        {
            for (int i = 0; i < 10; i++) Newcomer();
            return "열 명이 들어왔습니다";
        }

        private string CheatSkills()
        {
            foreach (CrewMember member in LivingCrew)
            {
                for (int i = 0; i < Experience.Fields; i++)
                {
                    Field field = (Field)i;
                    int level = member.LevelIn(field);
                    if (level < Experience.MaxLevel)
                        member.Learn(field, Experience.NeededFor(level + 1) - member.ExperienceIn(field));
                }
            }
            return "모두 한 단계 올랐습니다";
        }

        private string CheatMap()
        {
            foreach (MapSite site in Map.Sites) Chart(site);
            foreach (Rival rival in _rivals) rival.KnownUntilSol = Sol + 400;
            return "지도 전체가 열렸습니다";
        }

        private string CheatEarth()
        {
            if (!IsCutOff) return "지구가 이미 당신을 듣고 있습니다";
            Phase = MissionPhase.Established;
            return "지구가 듣고 있습니다";
        }

        private string CheatRobots()
        {
            const int more = 3;
            for (int i = 0; i < more; i++) AddHumanoid("h" + (1 + _crew.Count(c => c.IsHumanoid)));
            return "로봇 세 대 추가";
        }

        private string CheatScience()
        {
            List<Science> unknown = EveryScience().Where(s => !_known.Contains(s)).ToList();
            if (unknown.Count == 0) return "더 배울 것이 없습니다";
            if (!_finds.Contains(unknown[0])) _finds.Insert(0, unknown[0]);
            return "연구소에 " + FindName(_finds[0]) + "이(가) 있습니다";
        }

        private string CheatFlare()
        {
            NextFlareSol = Sol + FlareWarningSols + 1;
            FlareLeft = 0;
            return "태양 폭발이 오고 있습니다";
        }

        private string CheatMeteor()
        {
            NextStrikeSol = Sol + 1;
            return "다음 솔에 운석이 떨어집니다";
        }

        private string CheatQuake()
        {
            NextQuakeSol = Sol + 1;
            return "다음 솔에 지진이 옵니다";
        }

        private string CheatQuiet()
        {
            OutpostInstance outpost = _outposts.FirstOrDefault(o => !o.Silent);
            if (outpost == null) return "아직 두 번째 기지가 없습니다";
            GoQuiet(outpost);
            return "기지 하나가 응답을 멈췄습니다";
        }

        private string CheatRaid(Rival foe)
        {
            if (PendingRaid != null) return null;
            foe.RaidsSent++;
            PendingRaid = new Raid
            {
                RivalId = foe.Id,
                Count = Math.Max(3, Math.Min(LargestRaid, foe.Strength)),
                Quality = Math.Min(3, Sol / 110),
            };
            return foe.Name + "이(가) 공격하고 있습니다";
        }

        private string CheatPrisoner(Rival foe)
        {
            if (PrisonerOf != null) return null;
            TakePrisoner(foe);
            return "포로가 있습니다";
        }

        private string CheatAlly(Rival foe)
        {
            foe.AtWar = false;
            foe.Blame = 0.0;
            foe.Trading = foe.Stood = true;
            foe.Treaty = Treaty.Allied;
            foe.Relation = 95.0;
            return foe.Name + " is your closest ally";
        }

        private string CheatSiege(Rival foe)
        {
            Rival friend = _rivals.FirstOrDefault(r => r != foe && !r.Beaten);
            if (friend == null) return null;
            CheatAlly(friend);
            CallForHelp(friend, new TickReport());
            return friend.Name + " is under attack";
        }

        private string CheatPlea(Rival foe)
        {
            foe.AtWar = false;
            foe.Relation = Math.Max(30.0, foe.Relation);
            foe.PleaUntilSol = Sol + PleaSols;
            return foe.Name + " asks to join your colony";
        }

        private string CheatBids(Rival foe)
        {
            OpenBidding(foe);
            return foe.Name + " looks for a colony to take it in";
        }

        private string CheatWar(Rival foe)
        {
            BreakOff(foe);
            foe.Relation = -80;
            foe.AtWar = true;
            SetVehicle(VehicleTier.Lander);
            return "War with " + foe.Name + ", and you have a hopper";
        }

        private string CheatCaught(Rival foe)
        {
            CrewMember caught = LivingCrew.LastOrDefault(c => CanDefend(c) && RoleOf(c) != StandingOrder.Guard);
            if (caught == null) return null;
            Capture(caught, foe);
            return foe.Name + " caught " + caught.Name;
        }

        private static string CheatRevolt(Rival foe)
        {
            foe.Unrest = 100.0;
            return foe.Name + "의 사람들이 곧 봉기하려 합니다";
        }
    }
}
