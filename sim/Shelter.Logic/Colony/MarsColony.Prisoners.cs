using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>People behind the wrong door: theirs in your cells, and yours in theirs.</summary>
    public sealed partial class MarsColony
    {
        public const double TradeMaterials = 50.0;
        public const double RansomMaterials = 80.0;
        public const double PrisonerWork = 2.0;
        public const int MaxPrisoners = 8;
        public const double ChangeSidesOdds = 0.012;

        private readonly List<string> _prisoners = new List<string>();
        private readonly Dictionary<string, string> _heldBy = new Dictionary<string, string>();

        /// <summary>Rival whose agent is waiting for a decision here, or null.</summary>
        public string PrisonerOf { get; internal set; }

        /// <summary>The one waiting for a decision has already said what they know.</summary>
        public bool PrisonerTalked { get; internal set; }

        /// <summary>People locked up here, by the rival they came from. They work for their keep.</summary>
        public IReadOnlyList<string> Prisoners { get { return _prisoners; } }

        internal void RestorePrisoner(string rivalId) { _prisoners.Add(rivalId); }

        /// <summary>Always materials: switching to stone once there was a quarry only confused people.</summary>
        public ResourceKind PrisonersDig
        {
            get { return ResourceKind.Materials; }
        }

        private void TakePrisoner(Rival from)
        {
            PrisonerOf = from.Id;
            PrisonerTalked = false;
            PrisonerRefused = false;
        }

        /// <summary>Settles what happens to the prisoner. Returns what came of it, or null if there is none.</summary>
        public string DecidePrisoner(PrisonerFate fate)
        {
            Rival sender = PrisonerOf == null ? null : WhoIs(PrisonerOf);
            if (sender == null) return null;
            Gang gang = GangById(PrisonerOf);
            switch (fate)
            {
                case PrisonerFate.Interrogate: return gang != null ? GiveAwayCamp(gang) : Interrogate(sender);
                case PrisonerFate.Imprison: return LockUp(sender);
                case PrisonerFate.Recruit: return AskToJoin(sender);
                default: return gang != null ? LetOutlawGo(gang) : HandBack(sender);
            }
        }

        /// <summary>Talking does not use them up: they still have to be traded or locked away.</summary>
        private string Interrogate(Rival sender)
        {
            PrisonerTalked = true;
            sender.KnownUntilSol = Math.Max(sender.KnownUntilSol, Sol + 40);
            sender.Alert = Math.Min(100.0, sender.Alert + 10.0);
            return sender.Name + "에는 병사가 " + sender.Strength + "명, " + Plans(sender);
        }

        private string GiveAwayCamp(Gang gang)
        {
            PrisonerTalked = true;
            if (!gang.IsAround()) return "마지막 한 명이었습니다";
            gang.IsKnown = true;
            return gang.Title() + (gang.Men == 1 ? "은(는) 혼자입니다" : "은(는) " + gang.Men + "명입니다") + ". 그들의 야영지가 지도에 있습니다";
        }

        /// <summary>For whoever they hold of yours. A gang has no materials to spare for its own.</summary>
        private string LetOutlawGo(Gang gang)
        {
            PrisonerOf = null;
            string swapped = NamesOf(HeldByGang(gang));
            SetFree(gang);
            if (gang.IsAround()) gang.Men++;
            return swapped.Length > 0 ? swapped + "과 교환했습니다" : "그들은 먼지 속으로 걸어갔습니다";
        }

        private string LockUp(Rival sender)
        {
            if (_prisoners.Count >= MaxPrisoners) return null;
            PrisonerOf = null;
            _prisoners.Add(sender.Id);
            return "Locked up. They dig " + PrisonerWork.ToString("F0") + " "
                + PrisonersDig.ToString().ToLowerInvariant() + " every sol";
        }

        /// <summary>For one of yours if they hold somebody, otherwise for materials.</summary>
        private string HandBack(Rival sender)
        {
            PrisonerOf = null;
            CrewMember held = FirstCaptive();
            if (held != null)
            {
                Free(held);
                return sender.Name + "이(가) " + held.Name + "을(를) 자기 요원과 교환했습니다";
            }
            double lost = Resources.Add(ResourceKind.Materials, TradeMaterials);
            return sender.Name + "이(가) 자기 요원을 위해 자재 " + (TradeMaterials - lost).ToString("F0") + "을(를) 냈습니다";
        }

        private void AdvancePrisoners(TickReport report)
        {
            if (_prisoners.Count == 0) return;
            Resources.Add(PrisonersDig, PrisonerWork * _prisoners.Count);

            // Fed, warm and useful beats a commander who sent you out alone. Some ask to stay.
            for (int i = _prisoners.Count - 1; i >= 0; i--)
            {
                if (_rng.NextDouble() >= ChangeSidesOdds) continue;
                Rival from = WhoIs(_prisoners[i]);
                string where = (GangById(_prisoners[i]) != null ? "the " : "") + (from?.Name ?? "outside");
                _prisoners.RemoveAt(i);
                Welcome(1, from?.Name ?? "");
                report.AddNews("join", where + " 출신 포로가 합류하고 싶어 합니다");
            }
        }

        // ---------------------------------------------------- yours, in theirs ---

        /// <summary>Who holds one of yours, or null.</summary>
        public string HeldBy(string crewId)
        {
            CrewMember member = CrewById(crewId);
            if (member == null || member.Assignment != AssignmentKind.Captive) return null;
            if (_heldBy.TryGetValue(crewId, out string rivalId) && WhoIs(rivalId) != null) return rivalId;
            // Saves from before this was written down.
            return _rivals.Where(r => !r.Beaten).Select(r => r.Id).FirstOrDefault();
        }

        internal IEnumerable<KeyValuePair<string, string>> Held { get { return _heldBy; } }

        internal void RestoreHeld(string crewId, string rivalId) { _heldBy[crewId] = rivalId; }

        /// <summary>Buys a captive back. Null, or why not.</summary>
        public string Ransom()
        {
            CrewMember held = FirstCaptive();
            if (held == null) return "붙잡힌 사람이 없습니다";
            if (!Resources.Has(ResourceKind.Materials, RansomMaterials))
                return "자재가 " + RansomMaterials.ToString("F0") + " 필요합니다";
            Resources.Consume(ResourceKind.Materials, RansomMaterials);
            BringBack(held);
            return null;
        }

        private CrewMember FirstCaptive()
        {
            return LivingCrew.FirstOrDefault(c => RivalById(HeldBy(c.Id)) != null);
        }

        private void Capture(CrewMember member, Rival captor)
        {
            StandingOrder role = RoleOf(member);
            DetachFromCurrentModule(member);
            member.OrderBeforeDeployment = role == StandingOrder.Manual ? StandingOrder.Operations : role;
            member.SetStandingOrder(StandingOrder.Manual);
            member.AssignTo(AssignmentKind.Captive);
            _heldBy[member.Id] = captor.Id;
        }

        private void BringBack(CrewMember captive)
        {
            Free(captive);
            _heldBy.Remove(captive.Id);
        }

        /// <summary>Home again, with the job they had before.</summary>
        private static void Free(CrewMember member)
        {
            member.AssignTo(AssignmentKind.Idle);
            member.SetStandingOrder(member.OrderBeforeDeployment);
        }
    }
}
