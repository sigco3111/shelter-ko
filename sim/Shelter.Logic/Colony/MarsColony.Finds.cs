using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Map;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>The part of a trip worth telling somebody about: people, a box, a view of somewhere new.</summary>
    public sealed partial class MarsColony
    {
        public const double BasaltFromACave = 25.0;

        private void Discover(MapSite site, DeploymentOutcome outcome)
        {
            switch (site.Kind)
            {
                case MapSiteKind.LavaTube:
                    CutBasalt(outcome);
                    break;
                case MapSiteKind.Settlement:
                    site.Exploit();
                    Welcome(3, "옛 정착지");
                    outcome.Found.Add("그곳에서 세 사람이 살아 있었고, 당신과 함께하고 싶어 합니다");
                    break;
                case MapSiteKind.Box:
                    site.Exploit();
                    OpenBox(outcome);
                    break;
                case MapSiteKind.Wreck:
                    if (_rng.NextDouble() >= .3) break;
                    Welcome(1, "잔해");
                    outcome.Found.Add("잔해 속에 살아 있는 사람이 있었습니다. 당신과 함께하고 싶어 합니다");
                    break;
                default:
                    SpotSomethingOnTheWay(site, outcome);
                    break;
            }
        }

        private void CutBasalt(DeploymentOutcome outcome)
        {
            double lost = Resources.Add(ResourceKind.Materials, BasaltFromACave);
            double cut = BasaltFromACave - lost;
            outcome.Found.Add("동굴은 건조하고 깊습니다. " + (cut >= 1
                ? "벽에서 자재 " + cut.ToString("F0") + "을(를) 캐냈습니다"
                : "사람이 살 수 있겠습니다"));
        }

        private void SpotSomethingOnTheWay(MapSite site, DeploymentOutcome outcome)
        {
            if (site.Ring < 2 || _rng.NextDouble() >= .25) return;
            MapSite spotted = Map.Sites
                .Where(s => s.State == MapSiteState.Hidden && Math.Abs(s.Ring - site.Ring) <= 1)
                .OrderBy(s => Math.Abs(s.X - site.X) + Math.Abs(s.Y - site.Y))
                .FirstOrDefault();
            if (spotted == null) return;
            Chart(spotted);
            outcome.Found.Add("돌아오는 길에 " + Plainly(spotted.Kind) + "을(를) 발견했습니다");
        }

        private void OpenBox(DeploymentOutcome outcome)
        {
            switch (_rng.NextInt(0, 4))
            {
                case 0 when WeaponTier < MaxGear:
                    WeaponTier++;
                    outcome.Found.Add("상자에는 아무도 만들었다고 하지 않는 무기가 있었습니다. 이제 경비 모두가 하나씩 가졌습니다");
                    return;
                case 1 when ArmourTier < MaxGear:
                    ArmourTier++;
                    outcome.Found.Add("상자에는 봉인된 장갑복이 있었습니다. 이제 경비 모두가 하나씩 가졌습니다");
                    return;
                case 2 when ReadOldMaps(outcome):
                    return;
            }
            double lostMaterials = Resources.Add(ResourceKind.Materials, 90.0);
            double lostFuel = Resources.Add(ResourceKind.Fuel, 60.0);
            outcome.Found.Add("상자에는 예비 부품이 가득했습니다: 자재 " + (90.0 - lostMaterials).ToString("F0") + "과 "
                + (60.0 - lostFuel).ToString("F0") + " fuel");
        }

        /// <summary>False when there was nothing on them you did not know.</summary>
        private bool ReadOldMaps(DeploymentOutcome outcome)
        {
            List<MapSite> marked = Map.Sites
                .Where(s => s.State == MapSiteState.Hidden && s.Kind != MapSiteKind.SignalSource)
                .OrderBy(s => s.Ring)
                .Take(4)
                .ToList();
            if (marked.Count == 0) return false;
            foreach (MapSite site in marked) Chart(site);
            outcome.Found.Add("상자에 옛 지도가 있었습니다: 새 장소 " + marked.Count + "곳이 표시됩니다");
            return true;
        }

        /// <summary>What anybody would call it.</summary>
        public static string Plainly(MapSiteKind kind)
        {
            switch (kind)
            {
                case MapSiteKind.IceDeposit: return "얼음";
                case MapSiteKind.OreDeposit: return "광석";
                case MapSiteKind.RareMetals: return "희귀 금속";
                case MapSiteKind.LavaTube: return "동굴";
                case MapSiteKind.Wreck: return "잔해";
                case MapSiteKind.Anomaly: return "이상한 것";
                case MapSiteKind.Box: return "이상한 상자";
                case MapSiteKind.Settlement: return "작은 콜로니";
                case MapSiteKind.SignalSource: return "신호를 보내는 누군가";
                case MapSiteKind.HighGround: return "능선";
                default: return "보급품";
            }
        }
    }
}
