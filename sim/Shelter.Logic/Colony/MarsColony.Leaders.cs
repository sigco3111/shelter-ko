using System;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>Who runs each of the other colonies, and what they are like: it decides what they enjoy and how grateful they are.</summary>
    public sealed partial class MarsColony
    {
        private const double HearsYouOut = .25;
        private const int ListensFor = 15;

        private static Character AnyCharacter(IRandomSource rng)
        {
            return (Character)rng.NextInt(0, Enum.GetValues(typeof(Character)).Length);
        }

        /// <summary>Somebody else is in charge now, and is not like the last one.</summary>
        private static void NewLeader(Rival rival, IRandomSource rng)
        {
            rival.Leader++;
            rival.Character = AnyCharacter(rng);
        }

        /// <summary>Gives every colony somebody in charge. Those who have a leader keep them.</summary>
        private void ElectLeaders(IRandomSource rng)
        {
            foreach (Rival rival in _rivals.Concat(_strangers).Where(r => r.Leader == 0)) NewLeader(rival, rng);
        }

        /// <summary>The next diplomat has a better chance, and is not turned away at the door.</summary>
        private void Listen(Rival rival)
        {
            rival.NextOfferSol = Math.Min(rival.NextOfferSol, Sol);
            rival.ListensUntilSol = Sol + ListensFor;
        }

        private string CheatRobbery(Rival foe)
        {
            foe.Blame = -RobberyWrong;
            return foe.Name + "이(가) 당신을 털었습니다. 외교관을 보내 항의하세요";
        }
    }
}
