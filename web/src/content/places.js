// Everything the screens say about places on the map.
export const OUTPOST_TEXT = {
  'Ice Mine': '매 솔 물을 캡니다',
  'Ore Mine': '매 솔 자재를 캡니다',
  'Relay Station': '두 고리 더 멀리 갈 수 있습니다',
  'Fuel Depot': '더 멀리 가고 연료를 더 저장합니다',
  Waystation: '밤을 지낼 안전한 곳',
  'Cave Colony': '폭발과 약탈자에게서 안전합니다. 이 바위는 장갑과 벽을 더 튼튼하게 만듭니다',
  'Second Colony': '더 많은 사람이 살 집',
  Won: '당신 콜로니의 일부입니다. 모든 건물이 당신을 위해 일합니다',
};

/** Why anybody would go there. */
export const PLACE_TEXT = {
  Ice: '캘 수 있는 물',
  Ore: '캘 수 있는 자재',
  RareMetals: '희귀 금속',
  Wreck: '인양할 수 있지만 위험합니다',
  LavaTube: '옛 용암이 남긴 거대한 빈 통로. 좋은 암반이고 모든 것에서 피할 수 있습니다',
  Box: '누가 두고 갔는지 아무도 모릅니다',
  Settlement: '아직 누군가 살아 있을지도 모릅니다',
  Spot: '사람을 보내 확인한 뒤 두 번째 기지를 지으세요',
  Anomaly: '무엇인지 아무도 모릅니다',
  Signal: '여기서 누군가 신호를 보내고 있습니다',
  SupplyDrop: '무료 보급품',
  Cache: '무료 보급품',
  HighGround: '안테나가 지구를 또렷하게 볼 수 있는 곳',
  Unknown: '얼음일 수도, 광석일 수도, 잔해일 수도 있습니다',
};

export const PLACE_PICTURES = {
  Ice: 'Ice',
  Ore: 'Ore',
  RareMetals: 'Ore',
  Wreck: 'Wreck',
  LavaTube: 'Cave',
  Anomaly: 'Monolith',
  Signal: 'Beacon',
  SupplyDrop: 'Pod',
  Cache: 'Pod',
  HighGround: 'Crag1',
  Box: 'Box',
  Settlement: 'Lost',
  Spot: 'Flag',
  Rival: 'Rival',
};

export const PLACE_NAMES = {
  Ice: '얼음',
  Ore: '광석',
  RareMetals: '희귀 금속',
  Wreck: '잔해',
  LavaTube: '동굴',
  Anomaly: '이상 현상',
  Signal: '신호',
  SupplyDrop: '보급품',
  Cache: '보급품',
  HighGround: '능선',
  Unknown: '미확인',
  Box: '상자',
  Settlement: '콜로니',
  Spot: '표시된 곳',
  Rival: '라이벌 기지',
  Raiders: '약탈자',
  Gang: '무법자',
  City: '도시',
  Team: '당신의 대원',
  TeamFly: '당신의 대원',
  TeamDrone: '당신의 드론',
};

/** What the map can be cut down to, which also says what each colour means: key, label, icon, kinds of place. */
export const MAP_FILTERS = [
  ['', '전체', 'map'],
  ['Water', '얼음', '물', 'Ice'],
  ['Materials', '광석', '자재', 'Ore', 'RareMetals', 'Wreck', 'LavaTube'],
  ['Free', '보급품', 'star', 'SupplyDrop', 'Cache', 'Box'],
  ['Unknown', '미확인', 'eye', 'Unknown', 'Anomaly', 'Signal', 'HighGround', 'Settlement'],
  ['Bases', '콜로니', 'home', 'Spot', 'Rival', 'Raiders', 'Gang', 'City'],
];
