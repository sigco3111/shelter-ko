using System.Collections.Generic;

namespace Shelter.Logic.Conflict
{
    /// <summary>
    /// OUTLAWS, NOT A COLONY. People somebody threw out, who live by stealing: from you and from everybody else.
    /// They start as one or two and grow, join up, or finish each other off (asked for, 2026-12-23).
    /// Also written to saved games as it is.
    /// </summary>
    public sealed class Gang
    {
        public string Id;
        public string Name;

        /// <summary>Who started it. One outlaw alone goes by this name.</summary>
        public string Leader;

        /// <summary>The colony that threw them out.</summary>
        public string From;

        public double Angle, Distance;
        public int Men;

        /// <summary>0 to 4. Good ones get past guards, hack robots and shoot straight.</summary>
        public int Skill;

        /// <summary>What they stole and still have, in materials.</summary>
        public double Loot;

        /// <summary>What whoever brings them in gets, in materials. Colonies and you put it up together.</summary>
        public double Reward;

        /// <summary>Who put up the most recent part of it.</summary>
        public string WantedBy;

        /// <summary>You know where their camp is.</summary>
        public bool IsKnown;
        public int NextMoveSol;

        /// <summary>When they come in the open. Zero when they are not coming.</summary>
        public int AttackSol;

        /// <summary>When whoever they hold gives in and joins them.</summary>
        public int CaptiveJoinsSol;

        /// <summary>What they own besides materials, by id: guns, gold and good bottles.</summary>
        public List<string> Goods = new List<string>();

        /// <summary>From 0, a small thief, to 3, a legend. Minus one before anybody has heard of them.</summary>
        public int Rank = -1;

        /// <summary>How often they got away with it.</summary>
        public int Jobs;
        public bool HasRobot;

        /// <summary>What they took from you and what you repaired and paid because of them, in materials.</summary>
        public double CostYou;

        /// <summary>What going after them has cost, in materials.</summary>
        public double HuntCost;

        public bool IsAround() { return Men > 0; }

        /// <summary>In the middle of a sentence.</summary>
        public string Called() { return Men == 1 ? Leader : Name; }

        /// <summary>At the start of one.</summary>
        public string Title() { return Men == 1 ? Leader : Name; }
    }
}
