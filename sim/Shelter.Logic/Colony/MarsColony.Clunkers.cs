using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// CLUNKERS (asked for, 2026-12-23): old robots, cheap to buy and dear to keep. They fill gaps and replace nobody:
    /// three at most, one job each, and none of them can fight.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const int MostClunkers = 3;
        public const double FixClunkerCost = 60.0;
        private const int ClunkersInYard = 3, SolsBetweenYards = 9, SolsBroken = 3, EyeForMachines = 2, SpecialQuality = 4;
        private const double ClunkerPower = 1.0, ClunkerPatch = 4.0, HaulsMore = .15, PicksPerSol = 3.0, DependableBreaks = .005;

        /// <summary>By quality, from 1.</summary>
        private static readonly double[] BreaksPerSol = { 0, .11, .06, .03, .005 }, WorthOf = { 0, 60, 90, 120, 130 };

        private static readonly string[] ClunkerNames =
        {
            "투덜이", "비스킷", "구 번호", "때움", "삐걱", "왼손", "거스", "페니", "도저", "이끼", "양철 리지", "단추",
        };
        private const int Pasts = 10;

        private readonly List<Clunker> _clunkers = new List<Clunker>();
        private int _clunkersEver;

        public IReadOnlyList<Clunker> Clunkers { get { return _clunkers; } }

        /// <summary>One left over from breaking up a clunker. The second one makes a full set of robot parts.</summary>
        public bool HasHalfKit { get; internal set; }

        internal void RestoreClunkers(IEnumerable<Clunker> clunkers, int ever)
        {
            _clunkers.AddRange(clunkers ?? Enumerable.Empty<Clunker>());
            _clunkersEver = ever;
        }

        internal int ClunkersEver { get { return _clunkersEver; } }

        public bool IsWorking(Clunker clunker) { return clunker.BrokenUntilSol == 0; }

        /// <summary>How many hands' worth there is of a job. Something special counts double.</summary>
        private double ClunkersAt(ClunkerJob job)
        {
            return _clunkers.Where(c => c.Job == job && IsWorking(c)).Sum(c => c.Quality == SpecialQuality ? 2.0 : 1.0);
        }

        /// <summary>They carry a bit more home from every mine and quarry.</summary>
        private double HaulingHelps { get { return 1.0 + HaulsMore * ClunkersAt(ClunkerJob.Hauler); } }

        private double ClunkerDemand { get { return _clunkers.Count(IsWorking) * ClunkerPower; } }

        /// <summary>Somebody here knows enough about machines to see through the paint.</summary>
        public bool CanJudgeClunkers { get { return LivingCrew.Any(c => c.LevelIn(Field.Building) >= EyeForMachines); } }

        // ------------------------------------------------------------- the yard ---

        private void AdvanceYard()
        {
            if (!CityHas(CityPlace.Market) || Sol < City.NextYardSol) return;
            City.NextYardSol = Sol + SolsBetweenYards;
            City.Yard = Enumerable.Range(0, ClunkersInYard).Select(_ => OldRobot()).ToList();
        }

        private Clunker OldRobot()
        {
            double luck = _rng.NextDouble();
            int quality = luck < .35 ? 1 : luck < .72 ? 2 : luck < .95 ? 3 : SpecialQuality;
            int number = _clunkersEver++;
            return new Clunker
            {
                Id = "clunker" + number, Name = ClunkerNames[number % ClunkerNames.Length],
                Job = (ClunkerJob)_rng.NextInt(0, 5), Past = _rng.NextInt(0, Pasts), Quality = quality,
                // the price says something about it, and not everything
                Price = Math.Round((WorthOf[quality] + _rng.NextInt(-25, 35)) / 5.0) * 5.0,
            };
        }

        public string WhyNotBuyClunker(Clunker clunker)
        {
            if (_clunkers.Count >= MostClunkers) return "세 대까지입니다. 그보다 많으면 아무도 감당하지 못합니다";
            return Credits >= clunker.Price || Testing ? null : "크레딧이 " + clunker.Price.ToString("F0") + " 필요합니다";
        }

        public string BuyClunker(string id)
        {
            Clunker clunker = City?.Yard.FirstOrDefault(c => c.Id == id);
            if (clunker == null) return "다른 사람이 가져갔습니다";
            string refusal = WhyNotBuyClunker(clunker);
            if (refusal != null) return refusal;
            PayCredits(clunker.Price);
            City.Yard.Remove(clunker);
            _clunkers.Add(clunker);
            return null;
        }

        // ------------------------------------------------------------- owning one ---

        private void AdvanceClunkers(TickReport report)
        {
            foreach (Clunker clunker in _clunkers)
            {
                if (IsWorking(clunker))
                {
                    if (_rng.NextDouble() < (clunker.IsDependable ? DependableBreaks : BreaksPerSol[clunker.Quality]))
                        clunker.BrokenUntilSol = Sol + SolsBroken;
                }
                else if (Sol >= clunker.BrokenUntilSol && Affords(ClunkerPatch))
                {
                    Draw(ResourceKind.Materials, ClunkerPatch, report);
                    clunker.BrokenUntilSol = 0;
                }
            }
            double picked = ClunkersAt(ClunkerJob.Picker) * PicksPerSol;
            bool hasGreenhouse = _modules.Any(m => m.IsOperational && m.Definition.Type == ModuleType.Greenhouse);
            if (picked > 0.0 && hasGreenhouse) Store(ResourceKind.Food, picked, report);
        }

        public string WhyNotFix(Clunker clunker)
        {
            if (clunker.IsDependable) return "새것처럼 잘 돕니다";
            if (BestTier(ModuleType.RobotBay) == 0) return "로봇 격납고가 필요합니다";
            return Affords(FixClunkerCost) ? null : "자재가 " + FixClunkerCost.ToString("F0") + " 필요합니다";
        }

        public string FixClunker(string id)
        {
            Clunker clunker = _clunkers.FirstOrDefault(c => c.Id == id);
            if (clunker == null) return "사라졌습니다";
            string refusal = WhyNotFix(clunker);
            if (refusal != null) return refusal;
            Resources.Consume(ResourceKind.Materials, FixClunkerCost);
            clunker.IsDependable = true;
            clunker.BrokenUntilSol = 0;
            return null;
        }

        /// <summary>Two of them give one set of robot parts.</summary>
        public string BreakUpClunker(string id)
        {
            Clunker clunker = _clunkers.FirstOrDefault(c => c.Id == id);
            if (clunker == null) return "사라졌습니다";
            _clunkers.Remove(clunker);
            if (HasHalfKit) RobotParts++;
            HasHalfKit = !HasHalfKit;
            return null;
        }
    }
}
