using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Resources;

/// <summary>What happened, in words, in the order the player reads it.</summary>
internal sealed class EventLog
{
    private readonly List<(string Kind, string Text)> _events = new List<(string, string)>();

    /// <summary>Everything one sol brought. wellStocked is what the stores still held before it.</summary>
    public void AddSol(MarsColony colony, TickReport report, ICollection<ResourceKind> wellStocked)
    {
        AddBaseNews(colony, report);
        AddArrivals(colony, report);
        foreach (ResourceKind kind in report.Shortfalls.Keys.Where(wellStocked.Contains))
        {
            Add("short", Phrases.NameOf(kind) + "이(가) 부족합니다");
        }
        AddNewsAndPromotions(report);
        if (report.DroneFound != null)
        {
            Add("drone", "드론이 " + report.DroneFound.Name + "에서 " + MarsColony.Plainly(report.DroneFound.Kind) + "을(를) 발견했습니다");
        }
    }

    public void AddTrip(TripReport trip)
    {
        DeploymentOutcome outcome = trip.Outcome;
        Add("home", trip.Headline);
        foreach (string found in outcome.Found) Add("found", found);
        if (outcome.WastedForLackOfStorage > 0.5)
        {
            Add("short", outcome.WastedForLackOfStorage.ToString("F0") + "은(는) 저장고에 들어가지 않았습니다");
        }
        foreach (string name in outcome.Injured) Add("crew", name + "이(가) 이동 중 다쳤습니다");
        foreach (Promotion promotion in outcome.Promotions) AddPromotion(promotion);
    }

    public void AddScan(int contacts)
    {
        if (contacts > 0) Add("scan", "지도에 새 접촉 " + contacts + "곳");
    }

    public void AddRaid(TickReport report)
    {
        foreach (string death in report.Deaths) Add("death", death);
        foreach (string change in report.CrewStatusChanges) Add("crew", change);
        AddNewsAndPromotions(report);
    }

    public string ToJson()
    {
        return JsonText.Build(json =>
        {
            json.WriteStartArray();
            foreach ((string kind, string text) in _events)
            {
                json.WriteStartObject();
                json.WriteString("kind", kind);
                json.WriteString("text", text);
                json.WriteEndObject();
            }
            json.WriteEndArray();
        });
    }

    private void AddBaseNews(MarsColony colony, TickReport report)
    {
        string ModuleName(string id) => colony.ModuleById(id)?.Definition.DisplayName ?? id;

        foreach (string death in report.Deaths) Add("death", death);
        foreach (string id in report.ModulesFailed) Add("fail", ModuleName(id) + "이(가) 고장 났습니다");
        foreach (string id in report.ModulesRepaired) Add("good", ModuleName(id) + "이(가) 다시 돌아갑니다");
        foreach (string change in report.CrewStatusChanges) Add("crew", change);
        if (report.ConstructionCompleted != null) Add("built", report.ConstructionCompleted + " 완성");
    }

    private void AddArrivals(MarsColony colony, TickReport report)
    {
        if (report.ContactEstablished) Add("contact", "지구가 듣고 있습니다");
        if (report.SupplyDropLanded != null) Add("drop", report.SupplyDropLanded + "이(가) 지표에 내려왔습니다");
        if (report.RivalClaimed != null) Add("claim", (report.ClaimedBy ?? "다른 누군가") + "이(가) " + report.RivalClaimed + "을(를) 차지했습니다");
        if (report.DustDevilCleaned) Add("good", "회오리 먼지가 패널을 깨끗이 쓸어냈습니다");
    }

    private void AddNewsAndPromotions(TickReport report)
    {
        foreach (News news in report.News) Add(news.Kind, news.Text);
        foreach (Promotion promotion in report.Promotions) AddPromotion(promotion);
    }

    private void AddPromotion(Promotion promotion)
    {
        string field = promotion.Field.ToString().ToLowerInvariant();
        Add("level", promotion.Name + "이(가) " + field + "에서 레벨 " + promotion.Level + "이(가) 되었습니다");
    }

    private void Add(string kind, string text)
    {
        _events.Add((kind, text));
    }
}
