using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>Drones that fly by themselves: out, a look round, and home.</summary>
    public sealed partial class MarsColony
    {
        public const int DroneSols = 2;
        public const int DroneExtraReach = 2;
        public const double DronePower = 10.0;
        public const double DroneLossOdds = 0.3;

        private readonly List<DroneFlight> _drones = new List<DroneFlight>();

        public IReadOnlyList<DroneFlight> Drones { get { return _drones; } }

        internal void RestoreDrone(DroneFlight drone) { _drones.Add(drone); }

        /// <summary>One drone for every working pad.</summary>
        public int DronesReady
        {
            get
            {
                int owned = WorkingModules(ModuleType.DronePad).Sum(m => m.Definition.Tier);
                return Math.Max(0, owned - _drones.Count);
            }
        }

        /// <summary>How far past the vehicle a drone can go.</summary>
        public int DroneReach { get { return DroneExtraReach + (Knows(Science.LostTech) ? 2 : 0); } }

        /// <summary>
        /// Flies a drone out to look. It learns what is there; it cannot carry anything home, so
        /// it saves a wasted trip rather than replacing one. Null, or why not.
        /// </summary>
        public string SendDrone(string targetId)
        {
            string refusal = WhyNotLookAt(targetId) ?? WhyDronesAreGrounded();
            if (refusal != null) return refusal;
            Resources.Consume(ResourceKind.Power, DronePower);
            _drones.Add(new DroneFlight { TargetId = targetId, BackSol = Sol + DroneSols });
            return null;
        }

        private string WhyNotLookAt(string targetId)
        {
            MapSite site = Map.ById(targetId);
            Rival rival = RivalById(targetId);
            bool isQuietOutpost = _outposts.Any(o => o.SiteId == targetId && o.Silent && !o.Seen);
            if (!isQuietOutpost)
            {
                if (site == null && (rival == null || rival.Beaten)) return "그곳에는 볼 것이 없습니다";
                if (site != null && (site.Charted || site.State != MapSiteState.Detected))
                    return "you already know what is there";
            }
            if (site != null && site.Ring > EffectiveReach + DroneReach) return "드론으로는 너무 멉니다";
            return _drones.Any(d => d.TargetId == targetId) ? "a drone is already on its way" : null;
        }

        /// <summary>Null, or why no drone can fly now, by itself or by hand.</summary>
        private string WhyDronesAreGrounded()
        {
            if (!_modules.Any(m => m.Definition.Type == ModuleType.DronePad)) return "드론 패드가 필요합니다";
            if (DronesReady == 0) return "준비된 드론이 없습니다";
            if (Weather.IsStorming) return "drones cannot fly in a dust storm";
            if (FlareLeft > 0) return "the flare would burn out its radio";
            if (!Resources.Has(ResourceKind.Power, DronePower)) return "전력이 " + DronePower.ToString("F0") + " 필요합니다";
            return null;
        }

        private void AdvanceDrones(TickReport report)
        {
            foreach (DroneFlight drone in _drones.Where(d => d.BackSol <= Sol).ToList())
            {
                _drones.Remove(drone);
                ReportFromDrone(drone.TargetId, report);
            }
        }

        private void ReportFromDrone(string targetId, TickReport report)
        {
            OutpostInstance outpost = _outposts.FirstOrDefault(o => o.SiteId == targetId);
            if (outpost != null)
            {
                // it answers whatever it finds, even when the news got home before it did
                report.News.Add(Overfly(outpost));
                return;
            }

            MapSite site = Map.ById(targetId);
            if (site != null)
            {
                site.Charted = true;
                report.DroneFound = site;
                return;
            }

            Rival rival = RivalById(targetId);
            if (rival != null && !rival.Beaten) FlyOverRival(rival, report);
        }

        /// <summary>Films them, or helps them when they are under attack. Either may cost the drone.</summary>
        private void FlyOverRival(Rival rival, TickReport report)
        {
            bool helping = DronesArmed && rival.DistressUntilSol > 0;
            double lossOdds = helping ? .5 : rival.Treaty == Treaty.Allied ? 0.0 : DroneLossOdds;
            if (_rng.NextDouble() < lossOdds * (BestTier(ModuleType.DronePad) > 1 ? .5 : 1.0))
            {
                ModuleInstance pad = WorkingModules(ModuleType.DronePad).FirstOrDefault();
                if (pad != null) BreakDown(pad, report);
                report.AddNews("fail", helping
                    ? rival.Name + "을(를) 도우려다 드론이 격추되었습니다"
                    : rival.Name + "이(가) 드론을 격추했습니다");
                return;
            }
            if (helping)
            {
                Relieve(rival, "무장 드론", report);
                return;
            }
            rival.KnownUntilSol = Math.Max(rival.KnownUntilSol, Sol + 20);
            report.AddNews("spy", "드론이 " + rival.Name + "을(를) 촬영했습니다: 병사 " + rival.Strength + "명, " + Plans(rival));
        }
    }
}
