using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>Attacks on the base: who turns out, the ground they fight on, and what it costs.</summary>
    public sealed partial class MarsColony
    {
        public const int LargestRaid = 6, MostQuality = 4;

        /// <summary>Where raiders are first seen on foot, in metres from the middle of the base.</summary>
        public const double RaidDistance = 52.0;

        /// <summary>An attack waiting to be fought. Fought automatically if the sol moves on without it.</summary>
        public Raid PendingRaid { get; internal set; }

        /// <summary>Metres a mast covers. Every gun inside the circle shoots further.</summary>
        public static double SensorRadius(int tier) { return tier > 1 ? 24.0 : 15.0; }

        /// <summary>Metres a turret reaches on open ground.</summary>
        public static double TurretRange(int tier) { return 13.0 + tier * 5.0; }

        /// <summary>
        /// Thick walls at last do something: half the radiation indoors, tougher defenders, and
        /// wounds that do not kill. It used to be four bunks and a name (played, 2026-12-22).
        /// </summary>
        public bool HasBunker { get { return BestTier(ModuleType.RadiationShelter) > 0; } }

        /// <summary>Everything that matters runs underground.</summary>
        public bool HasTunnels { get { return BestTier(ModuleType.Tunnels) > 0; } }

        /// <summary>Somebody is living in a cave and cutting basalt: fibre for suits, slabs for walls.</summary>
        public bool HasBasalt
        {
            get { return _outposts.Any(o => o.Definition == OutpostCatalog.CaveColony && !o.Silent); }
        }

        /// <summary>Seconds a raider needs to break a building, against 14 for a tent on open ground.</summary>
        public double WallFactor
        {
            get
            {
                int deepest = Math.Max(BestTier(ModuleType.Tunnels), BestTier(ModuleType.RadiationShelter));
                return 1.0 + deepest * .5 + (HasBasalt ? .5 : 0.0);
            }
        }

        // -------------------------------------------------------- who fights ---

        /// <summary>Who turns out for a raid: security, and the humanoids on auto. Whoever is at home, that is.</summary>
        public IEnumerable<CrewMember> Defenders()
        {
            return LivingCrew.Where(c => (CanDefend(c) || ComesByRail(c)) && (c.StandingOrder == StandingOrder.Guard || LendsAHand(c)));
        }

        /// <summary>A humanoid with no job of its own drops its tools when there is trouble.</summary>
        private bool LendsAHand(CrewMember member)
        {
            return member.IsHumanoid && member.StandingOrder == StandingOrder.Operations && HasPower;
        }

        public bool CanDefend(CrewMember member)
        {
            return member.IsAvailable
                && !IsOutThere(member)
                && member.Assignment != AssignmentKind.Mission
                && member.Assignment != AssignmentKind.Deployment
                && member.Assignment != AssignmentKind.Outpost;
        }

        public Fighter FighterFor(CrewMember member, double x, double z, IEnumerable<CrewMember> with = null)
        {
            int level = with == null ? LevelOnDuty(member, Field.Combat) : LevelBeside(member, Field.Combat, with);
            Fighter fighter = member.IsHumanoid
                ? Skirmish.Humanoid(member.Id, level, member.Weapon, Knows(Science.Magnets), x, z)
                : Skirmish.Defender(member.Id, level, x, z);
            double toughness = BestTier(ModuleType.RadiationShelter) * 25
                + (ArmourTier + member.Armour) * 20
                + (HasBasalt ? 25 : 0);
            fighter.Hp += toughness;
            fighter.MaxHp += toughness;
            bool isUnarmed = member.IsHumanoid && member.Weapon == 0 && member.Gun == null;
            if (isUnarmed) return fighter;
            fighter.Damage += (WeaponTier + FirepowerOf(member)) * 4;
            fighter.Aim += (WeaponTier + FirepowerOf(member)) * .05;
            return fighter;
        }

        private List<Fighter> GuardsInLine()
        {
            List<CrewMember> guards = Defenders().ToList();
            return guards.Select((guard, i) => FighterFor(guard, -2 + i * 1.3, 9, guards)).ToList();
        }

        // --------------------------------------------------------- the fight ---

        /// <summary>
        /// Starts the pending fight on the given ground. A wall arrives as many pieces called
        /// "wall#0", "wall#1"; a turret may bring how far it sees in each direction, because only
        /// the screen knows where the ridges are.
        /// </summary>
        public Skirmish BeginRaid(IList<Structure> ground)
        {
            Raid raid = PendingRaid;
            Rival attacker = WhoIs(raid.RivalId);
            List<Fighter> fighters = GuardsInLine();
            fighters.AddRange(PrepareGround(ground));
            int allies = FriendlyFighters(attacker);
            for (int k = 0; k < allies; k++) fighters.Add(Skirmish.Defender("ally" + k, 2, 2 + k * 1.3, 12));
            fighters.AddRange(RaidersOnTheirWay(raid, attacker.Angle, ground));

            double siteCover = Map.Site != null ? 1.0 - .18 * Map.Site.Defence : 1.0;
            return new Skirmish(new SeededRandom(_rng.NextInt(1, 1000000)), fighters, ground)
            {
                GroundCover = siteCover * (Shielded ? .5 : 1.0),
                WallFactor = WallFactor,
            };
        }

        /// <summary>Works out what each building is good for in a fight. Answers with the guns that can shoot.</summary>
        private List<Fighter> PrepareGround(IList<Structure> ground)
        {
            List<Fighter> guns = new List<Fighter>();
            foreach (Structure structure in ground.ToList())
            {
                ModuleInstance module = ModuleById(ModuleIdOf(structure));
                if (IsWallPiece(structure))
                {
                    if (module == null || !module.IsOperational) ground.Remove(structure);
                    else RaiseWall(structure, module);
                    continue;
                }
                if (module == null) continue;
                PrepareBuilding(structure, module);
                bool canShoot = module.Definition.Type == ModuleType.Turret && module.IsOperational
                    && Resources.AmountOf(ResourceKind.Power) > 0.0;
                if (canShoot) guns.Add(GunOn(structure, module));
            }
            return guns;
        }

        private static bool IsWallPiece(Structure structure) { return structure.Id.IndexOf('#') >= 0; }

        private static string ModuleIdOf(Structure structure)
        {
            int cut = structure.Id.IndexOf('#');
            return cut < 0 ? structure.Id : structure.Id.Substring(0, cut);
        }

        private void RaiseWall(Structure piece, ModuleInstance wall)
        {
            piece.Wall = true;
            piece.Strength = (wall.Definition.Tier > 1 ? 2.2 : 1.1) * (Knows(Science.Steel) ? 1.5 : 1.0);
        }

        private static void PrepareBuilding(Structure structure, ModuleInstance module)
        {
            ModuleType type = module.Definition.Type;
            structure.Cover = module.IsOperational && type == ModuleType.Barricade;
            structure.Tower = module.IsOperational && type == ModuleType.Watchtower;
            if (structure.Tower) structure.Sensor = SensorRadius(module.Definition.Tier);
            structure.Target = module.IsOperational && !structure.Cover && !structure.Tower
                && type != ModuleType.Turret && type != ModuleType.Habitat;
        }

        private static Fighter GunOn(Structure structure, ModuleInstance turret)
        {
            Fighter gun = Skirmish.TurretAt(turret.Id, structure.X, structure.Z, turret.Definition.Tier);
            gun.Range = TurretRange(turret.Definition.Tier);
            gun.Sight = structure.Sight;
            return gun;
        }

        /// <summary>In rows of eight across the direction they come from, and never inside the wall.</summary>
        private static IEnumerable<Fighter> RaidersOnTheirWay(Raid raid, double angle, IList<Structure> ground)
        {
            double wallEdge = ground.Where(s => s.Wall)
                .Select(s => Math.Sqrt(s.X * s.X + s.Z * s.Z) + 7.0)
                .DefaultIfEmpty(0.0)
                .Max();
            double firstRow = Math.Max(RaidDistance, wallEdge);
            double across = angle + Math.PI / 2;
            for (int k = 0; k < raid.Count; k++)
            {
                double offset = (k % 8 - (Math.Min(raid.Count, 8) - 1) / 2.0) * 2.0;
                double distance = firstRow + k / 8 * 2.0;
                yield return Skirmish.Raider("r" + k, raid.Quality,
                    Math.Cos(angle) * distance + Math.Cos(across) * offset,
                    -Math.Sin(angle) * distance - Math.Sin(across) * offset);
            }
        }

        /// <summary>Nobody is watching: the buildings stand in a spiral, with the wall in a ring around them.</summary>
        private Skirmish FightAlone()
        {
            List<Structure> ground = _modules
                .Where(m => m.Definition.Type != ModuleType.Wall)
                .Select((m, i) => StructureAt(m.Id, i * 2.4, 3 + (i + 1) * 1.6, 2.5))
                .ToList();
            ModuleInstance wall = _modules.FirstOrDefault(m => m.Definition.Type == ModuleType.Wall);
            if (wall != null)
            {
                for (int k = 0; k < 32; k++) ground.Add(StructureAt(wall.Id + "#" + k, k * Math.PI / 16, 32, 3));
            }
            Skirmish fight = BeginRaid(ground);
            fight.RunToEnd();
            return fight;
        }

        private static Structure StructureAt(string id, double angle, double distance, double radius)
        {
            return new Structure { Id = id, X = Math.Cos(angle) * distance, Z = Math.Sin(angle) * distance, Radius = radius };
        }

        // ---------------------------------------------------------- the cost ---

        /// <summary>Applies what the fight did. Ends it on the spot if it was still going.</summary>
        public void ResolveRaid(Skirmish fight, TickReport report)
        {
            if (PendingRaid == null) return;
            Rival attacker = WhoIs(PendingRaid.RivalId);
            Gang gang = GangById(PendingRaid.RivalId);
            PendingRaid = null;
            if (!fight.Over) fight.RunToEnd();

            BreakWhatTheyWrecked(fight, report);
            TendTheDefenders(fight, report);
            attacker.Strength = Math.Max(0, attacker.Strength - (fight.RaidersDown + 1) / 2);

            int wrecked = fight.Structures.Count(s => s.Wrecked && !s.Wall);
            if (wrecked == 0) CelebrateVictory(attacker, fight, report);
            else CountTheLoss(attacker, fight, wrecked, report);

            int alliesDown = fight.Fighters.Count(f => f.Down && f.Id.StartsWith("ally"));
            CountLentLosses(alliesDown, report);
            if (gang != null) AfterOpenAttack(gang, fight.RaidersDown, report);
            else if (attacker.Beaten) Fall(attacker, report);
        }

        private void BreakWhatTheyWrecked(Skirmish fight, TickReport report)
        {
            // However many pieces of it fell, there is one wall to repair.
            Structure hole = fight.Structures.FirstOrDefault(s => s.Wall && s.Wrecked);
            IEnumerable<Structure> buildings = fight.Structures.Where(s => s.Wrecked && !s.Wall);
            foreach (Structure structure in hole == null ? buildings : buildings.Prepend(hole))
            {
                ModuleInstance module = ModuleById(ModuleIdOf(structure));
                if (module != null) BreakDown(module, report);
            }
        }

        /// <summary>Guns that were hit stop working; people are wounded, and learn from having been there.</summary>
        private void TendTheDefenders(Skirmish fight, TickReport report)
        {
            List<Fighter> ours = fight.Fighters.Where(f => f.Friendly).ToList();
            foreach (Fighter gun in ours.Where(f => f.Turret && f.Down))
            {
                ModuleInstance turret = ModuleById(gun.Id);
                if (turret != null) BreakDown(turret, report);
            }

            List<Fighter> people = ours.Where(f => !f.Turret && CrewById(f.Id) != null).ToList();
            List<CrewMember> fought = people.Select(f => CrewById(f.Id)).ToList();
            foreach (Fighter fighter in people)
            {
                CrewMember member = CrewById(fighter.Id);
                if (fighter.Down) Wound(member, 9, report);
                Teach(member, Field.Combat, Experience.PerFight * Lesson(member, Field.Combat, fought), report);
            }
        }

        private void CountTheLoss(Rival attacker, Skirmish fight, int wrecked, TickReport report)
        {
            int gotAway = fight.Fighters.Count(f => !f.Friendly && !f.Down);
            double stolen = Math.Min(Resources.AmountOf(ResourceKind.Materials), gotAway * 3.0);
            if (stolen > 0.0) Resources.Consume(ResourceKind.Materials, stolen);
            report.AddNews("fail", attacker.Name + "이(가) 건물 " + wrecked + "동을 부쉈습니다"
                + (stolen >= 1.0 ? ", 자재 " + stolen.ToString("F0") + "도 가져갔습니다" : ""));
        }

        private void CelebrateVictory(Rival attacker, Skirmish fight, TickReport report)
        {
            report.AddNews("good", attacker.Name + "의 습격을 막아냈습니다");
            if (fight.RaidersDown > 0 && PrisonerOf == null && _rng.NextDouble() < .6)
            {
                TakePrisoner(attacker);
                report.AddNews("prisoner", attacker.Name + "의 약탈자 하나가 항복했습니다");
            }
            Stir(attacker, 12.0);
            if (attacker.Beaten || !attacker.AtWar) return;

            // They lost people for nothing. It takes a long time to want to try that again.
            attacker.AtWar = false;
            Warm(attacker, 25.0);
            report.AddNews("good", attacker.Name + "은(는) 사람을 너무 많이 잃었습니다. 물러납니다");
        }

        private void Wound(CrewMember member, int sols, TickReport report)
        {
            // With no infirmary and nowhere safe to fall back to, a bad wound can kill.
            if (!Testing && !member.IsHumanoid && HealingRate <= 1.0 && !HasBunker && sols >= 9 && _rng.NextDouble() < .15)
            {
                RecordDeath(member, "전투 중 사망", report);
                return;
            }
            DetachFromCurrentModule(member);
            member.Injure(sols);
            report.CrewStatusChanges.Add(member.Name + (member.IsHumanoid ? "이(가) 파손됐습니다" : "이(가) 다쳤습니다"));
        }
    }
}
