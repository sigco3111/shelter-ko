using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>The neighbours: who they are and how they come to attack you. Off until <see cref="StartConflict"/>.</summary>
    public sealed partial class MarsColony
    {
        private readonly List<Rival> _rivals = new List<Rival>();
        private readonly List<Operation> _missions = new List<Operation>();

        public IReadOnlyList<Rival> Rivals { get { return _rivals; } }
        public IReadOnlyList<Operation> Missions { get { return _missions; } }

        public Rival RivalById(string id) { return _rivals.FirstOrDefault(r => r.Id == id); }
        internal void RestoreRival(Rival rival) { _rivals.Add(rival); }
        internal void RestoreMission(Operation mission) { _missions.Add(mission); }

        /// <summary>Trust at which a neighbour stops talking and gets ready to fight, and at which it stands down.</summary>
        public const double WarAt = -50.0, PeaceOfMindAt = -42.0;

        /// <summary>There are three settlements over the horizon. Takes its own dice so a resumed trip keeps its luck.</summary>
        public void StartConflict(SeededRandom rng)
        {
            StartHazards(new SeededRandom(rng.NextInt(1, 1000000)));
            if (NextSaboteurSol == 0) NextSaboteurSol = Sol + 24 + rng.NextInt(0, 8);
            bool hasNeighbours = _rivals.Count + _strangers.Count > 0;
            bool isFromBeforeAurora = hasNeighbours && _rivals.Concat(_strangers).All(r => r.Id != RivalIds.Aurora);
            if (!hasNeighbours) ExpectNeighbours(rng.NextDouble() * FullCircle, rng);
            ExpectBandits(rng);
            ExpectEnemies();
            if (isFromBeforeAurora) _rivals.Add(Aurora(_rivals[0].Angle));
        }

        /// <summary>
        /// The kind one. Every neighbour has a temper: Vostok starts hostile, Tianlong neutral, Aurora friendly.
        /// </summary>
        private static Rival Aurora(double vostokAngle)
        {
            return new Rival(RivalIds.Aurora, "Aurora", vostokAngle + 1.1) { Strength = 4, Relation = 30.0 };
        }

        /// <summary>Sols of warning: somebody on watch, or a recent look at them, buys time to get ready.</summary>
        public int RaidWarning(Rival rival)
        {
            return (Knows(Science.LostTech) ? 4 : 0) + 2 * (int)ClunkersAt(ClunkerJob.Lookout) + WarningFromWatch(rival);
        }

        private int WarningFromWatch(Rival rival)
        {
            int mast = BestTier(ModuleType.Watchtower);
            if (mast > 1) return 12;
            if (mast > 0 || Sol < rival.KnownUntilSol) return 8;
            return GuardsOnDuty + HumanoidsOnWatch > 0 ? 5 : 2;
        }

        private void AdvanceConflict(TickReport report)
        {
            if (PendingRaid != null) ResolveRaid(FightAlone(), report);
            AdvanceTreaties(report);
            AdvanceEnemies(report);
            foreach (Rival rival in _rivals)
            {
                AdvanceRepairs(rival, report);
                if (!rival.Beaten) AdvanceRival(rival, report);
            }
            foreach (Operation mission in _missions.Where(m => m.ReturnSol <= Sol).ToList())
            {
                _missions.Remove(mission);
                if (mission.Kind == MissionKind.Defend) FinishDefence(mission, report);
                else if (mission.Kind == MissionKind.Hunt) FinishHunt(mission, report);
                else if (mission.Kind == MissionKind.Manhunt) FinishManhunt(mission, report);
                else FinishMission(mission, report);
            }
        }

        private void AdvanceRival(Rival rival, TickReport report)
        {
            rival.Alert = Math.Max(0.0, rival.Alert - .25);
            // They live by the same limit as you: six soldiers. Losses come back slowly.
            if (Sol % 40 == 0 && CanGrow(rival)) rival.Strength = Math.Min(rival.Nature == Nature.Kind ? 4 : MostGuards, rival.Strength + 1);
            rival.Peak = Math.Max(rival.Peak, rival.Strength);
            AdvanceGrudge(rival, report);
            AdvanceWeariness(rival, report);
            AdvanceNeeds(rival, report);
            AdvanceThanks(rival, report);
            AdvanceCellar(rival);
            AdvanceTerms(rival);
            AdvanceTempers(rival, report);
            AdvanceUnrest(rival, report);
            AdvancePleas(rival, report);
            AdvanceBidding(rival, report);
            if (rival.Beaten) return;
            if (!rival.AtWar) return;

            int solsLeft = rival.NextRaidSol - Sol;
            if (solsLeft == RaidWarning(rival))
                report.AddNews("raid", rival.Name + "의 약탈자들이 " + solsLeft + "솔 뒤에 옵니다");
            if (solsLeft <= 0 && PendingRaid == null) LaunchRaid(rival);
        }

        private void LaunchRaid(Rival rival)
        {
            rival.RaidsSent++;
            Warm(rival, -5.0);
            rival.Blame -= RaidWrong;
            int sabotaged = rival.Disarmed ? 1 : 0;
            int hardToReach = Map.Site != null && Map.Site.Defence > 1 ? 1 : 0;
            PendingRaid = new Raid
            {
                RivalId = rival.Id,
                Count = Math.Max(1, Math.Min(rival.Strength, 2 + rival.RaidsSent) - hardToReach - sabotaged),
                Quality = Math.Max(0, Math.Min(MostQuality, Math.Max(0, Sol - rival.ResearchLost) / 80) - sabotaged),
            };
            rival.Disarmed = false;
            rival.NextRaidSol = Sol + (rival.Grudge ? 34 : 60) + _rng.NextInt(0, 14) - (int)(rival.Alert / 5.0);
        }

        /// <summary>
        /// How a neighbour comes to attack you. A proud one wants this ground and sours a little every sol; a wary one
        /// only turns on you for something you did. War is announced, and can be talked down until the day it comes.
        /// </summary>
        private void AdvanceTempers(Rival rival, TickReport report)
        {
            if (rival.Treaty != Treaty.None)
            {
                rival.AtWar = false;
                return;
            }
            DriftTowardsNature(rival);
            if (!rival.AtWar && rival.Relation <= WarAt)
            {
                GoToWar(rival);
                report.AddNews("raid", rival.Name + "이(가) 전쟁을 준비하고 있습니다");
            }
            else if (rival.AtWar && rival.Relation > PeaceOfMindAt)
            {
                rival.AtWar = false;
                report.AddNews("good", rival.Name + "이(가) 진정되었습니다. 공격은 오지 않습니다");
            }
        }

        private static void DriftTowardsNature(Rival rival)
        {
            switch (rival.Nature)
            {
                case Nature.Proud:
                    if (rival.Relation < 20.0 && rival.Relation > -60.0) Warm(rival, -.35);
                    break;
                case Nature.Kind:
                    if (rival.Relation < 15.0) Warm(rival, .25);
                    break;
                default:
                    if (rival.Relation < 0.0) Warm(rival, .1);
                    break;
            }
        }

        /// <summary>What they mean to do, in a few words.</summary>
        private string Plans(Rival rival)
        {
            return rival.AtWar
                ? Math.Max(0, rival.NextRaidSol - Sol) + "솔 뒤 공격"
                : "공격 계획 없음";
        }

        /// <summary>A chance that is never nothing and never certain.</summary>
        private static double Clamp(double odds) { return Math.Max(.03, Math.Min(.95, odds)); }
    }
}
