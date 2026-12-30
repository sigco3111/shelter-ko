// 한국어 표기 도우미. 규칙 쪽에서 오는 id를 화면에 보여줄 때 씁니다.
const RES = {
  Water: '물',
  Food: '식량',
  Power: '전력',
  Materials: '자재',
  Stone: '석재',
  Fuel: '연료',
  RareMetals: '희귀 금속',
  Credits: '크레딧',
  Luxuries: '사치품',
  LifeSupport: '생명유지',
};

const SEASONS = { Spring: '봄', Summer: '여름', Autumn: '가을', Winter: '겨울' };

export const res = (kind) => RES[kind] ?? kind;
export const season = (name) => SEASONS[name] ?? name;
