// What there is to wreck at another colony, once a scout has seen it.

/** The model that stands for each building in the picture of a base, and what losing it does to them. */
export const TARGETS = {
  Dome: { model: 'Habitat3', forYou: '침상 6개와 작업장' },
  Greenhouse: {
    model: 'Greenhouse2',
    forYou: '식량을 기릅니다',
    about: '식량이 부족해지면 성장을 멈추고 지도자를 탓합니다.',
  },
  Reactor: {
    model: 'Reactor1',
    forYou: '연료를 만듭니다',
    about:
      '불이 꺼지고 방어막도 사라집니다. 다음 습격이 늦어지고 몰래 들어오기 쉬워집니다.',
  },
  Institute: {
    model: 'Laboratory2',
    forYou: '연구 속도를 높입니다',
    about: '연구가 사라집니다. 무기가 당신보다 뒤처집니다.',
  },
  Barracks: {
    model: 'Barracks1',
    forYou: '약탈자를 막습니다',
    about: '수리될 때까지 새 병력이 없고 다음 습격이 약해집니다.',
  },
  '기관포': {
    model: 'Turret2',
    forYou: '약탈자를 막습니다',
    about: '무너져 있는 동안 공격이 쉬워집니다.',
  },
  '호퍼 패드': { model: 'DronePad2', forYou: '더 멀리 갈 수 있습니다', about: '오랫동안 습격이 없습니다.' },
  // only ever built by you, once a colony is yours
  Wall: { forYou: '약탈자가 먼저 이걸 넘어야 합니다' },
  '태양광 발전소': { model: 'Generator2', forYou: '그곳과 당신 모두에게 전력을 공급합니다' },
  Workshop: { model: 'Workshop2', forYou: '자재를 만듭니다' },
  Homes: { model: 'Habitat2', forYou: '침상 4개 추가' },
  '철도': {
    forYou: '연료 없이 빠르게 오갈 수 있습니다. 양쪽 끝의 경비가 서로 돕습니다',
  },
};
