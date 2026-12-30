using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Map;
using Shelter.Logic.Resources;

/// <summary>What the team that just came home brought, in words the player reads.</summary>
internal sealed class TripReport
{
    /// <summary>Less than this is not worth telling.</summary>
    private const double WorthTelling = 0.5;

    public TripReport(DeploymentOutcome outcome)
    {
        Outcome = outcome;
        Survey = outcome.Surveyed ? DescribeSurvey(outcome.Site.Kind) : "";
    }

    public DeploymentOutcome Outcome { get; }

    /// <summary>What the survey turned up, without a full stop. Empty when it was nothing special.</summary>
    public string Survey { get; }

    public string Headline
    {
        get
        {
            string survey = Survey == "" ? "" : ". " + Survey;
            return "팀이 돌아왔습니다" + DescribeReturn() + survey;
        }
    }

    public IEnumerable<KeyValuePair<ResourceKind, double>> Haul
    {
        get { return Outcome.Banked.Where(banked => banked.Value > WorthTelling); }
    }

    private string DescribeReturn()
    {
        if (Outcome.Lost) return ", 다친 채 빈손으로";
        List<string> haul = Haul
            .Select(banked => "+" + banked.Value.ToString("F0") + " " + Phrases.NameOf(banked.Key).ToLowerInvariant())
            .ToList();
        if (Outcome.Cargo) haul.Add("the supplies");
        return haul.Count == 0 ? "" : ": " + string.Join(", ", haul);
    }

    private static string DescribeSurvey(MapSiteKind kind)
    {
        return kind switch
        {
            MapSiteKind.IceDeposit => "캘 수 있는 얼음을 찾았습니다",
            MapSiteKind.OreDeposit => "캘 수 있는 광석을 찾았습니다",
            MapSiteKind.HighGround => "능선에서 지구가 또렷하게 보입니다",
            MapSiteKind.SignalSource => "누군가 그곳에 살았습니다",
            MapSiteKind.Anomaly => "본 것을 아무도 설명하지 못합니다",
            _ => "",
        };
    }
}
