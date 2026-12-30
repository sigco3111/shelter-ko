using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

/// <summary>Passes orders about people to the colony. Each answers "" or why not.</summary>
internal static class CrewOrders
{
    public static string Launch(MarsColony colony, string siteId, List<string> team, List<string> guards)
    {
        if (colony.PendingRaid != null) return "기지가 공격받고 있습니다.";
        MapSite site = colony.Map.ById(siteId);
        if (site == null || !site.IsAvailable) return "그곳에서 할 일이 남아 있지 않습니다.";
        if (team.Count == 0) return "최소 한 명을 고르세요.";
        TripPlan plan = colony.PlanTrip(siteId, team.Union(guards).ToList(), guards.Except(team).Count());
        if (plan.Refusal != null) return Phrases.Sentence(plan.Refusal);
        return colony.SendExpedition(siteId, team, guards) ? "" : "그 팀은 이번 이동을 할 수 없습니다.";
    }

    /// <summary>Puts somebody on a particular building's roster, by hand.</summary>
    public static string Post(MarsColony colony, string crewId, string moduleId)
    {
        ModuleInstance module = colony.ModuleById(moduleId);
        CrewMember member = colony.CrewById(crewId);
        if (module == null || member == null) return "이제 그곳에 없습니다.";
        if (!colony.CanDefend(member) && member.Assignment != AssignmentKind.Outpost) return member.Name + "은(는) 시간이 없습니다.";
        if (module.Definition.CrewSlots <= 0) return "그곳에서 일할 사람이 필요하지 않습니다.";
        if (module.AssignedCrewIds.Contains(crewId)) return "";
        if (module.AssignedCrewIds.Count >= module.Definition.CrewSlots) FreeFirstPlace(colony, module);
        return colony.AssignCrewToModule(crewId, moduleId) ? "" : member.Name + " cannot work there.";
    }

    /// <summary>Sends somebody to work at one of our mines, and keeps them on that job.</summary>
    public static string WorkAt(MarsColony colony, string crewId, string outpostId)
    {
        CrewMember member = colony.CrewById(crewId);
        if (member == null || !colony.CanDefend(member)) return "지금은 아무도 시간이 없습니다.";
        if (!colony.AssignCrewToOutpost(crewId, outpostId, fromAutopilot: true)) return "더 들어갈 자리가 없습니다.";
        member.SetStandingOrder(StandingOrder.OutpostDuty);
        return "";
    }

    /// <summary>Better gear or a hard week for one person.</summary>
    public static string Kit(MarsColony colony, string crewId, string what)
    {
        return Phrases.Sentence(what switch
        {
            "train" => colony.TrainPerson(crewId),
            "jet" => colony.BuyJetpack(crewId),
            "spy" => colony.TrainPerson(crewId, Field.Spying),
            _ when Enum.TryParse(what, out Talent talent) => colony.TeachTalent(crewId, talent),
            _ => colony.BuyKit(crewId),
        });
    }

    /// <summary>The new arrival takes over; whoever was there goes back on call.</summary>
    private static void FreeFirstPlace(MarsColony colony, ModuleInstance module)
    {
        CrewMember replaced = colony.CrewById(module.AssignedCrewIds[0]);
        colony.AssignCrew(replaced.Id, AssignmentKind.Maintenance);
        replaced.SetStandingOrder(StandingOrder.Operations);
    }
}
