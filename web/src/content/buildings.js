// Everything the screens say about buildings.
/** What it does, then why anybody would want one. */
export const BUILDING_TEXT = {
  Generator: ['햇빛으로 전력을 만듭니다.', '전력이 마이너스로 표시되면 더 지으세요.'],
  LifeSupport: ['물을 재순환해 손실을 줄입니다.', '물이 마이너스로 표시되면 짓거나 업그레이드하세요.'],
  Habitat: ['네 명이 잘 침상입니다.', '합류하려는 사람에게는 침상이 필요합니다. 로봇은 아닙니다.'],
  Greenhouse: ['사람이 안에서 일하는 동안 식량을 기릅니다.', '농사꾼이 능숙할수록 더 많이 자랍니다.'],
  Workshop: ['모든 것을 짓고 고칩니다.', '비어 있으면 아무것도 지어지지 않습니다.'],
  Laboratory: ['팀이 가져온 것을 연구합니다.', '돌파구를 열 때마다 새로운 것이 생깁니다.'],
  FuelPlant: ['연료를 만듭니다.', '모든 이동과 임무에 연료가 듭니다.'],
  CommsArray: ['지구와 교신합니다.', '없으면 아무도 당신이 살아 있는지 모릅니다.'],
  Infirmary: ['부상을 두 배 빠르게 치료합니다.', '있으면 전투에서 입은 부상으로 죽지 않습니다.'],
  RadiationShelter: [
    '바위 밑을 파서 만든 방입니다.',
    '폭발과 대부분의 방사선에서 안전합니다. 전투원이 더 튼튼해지고, 약탈자가 시설을 부수는 데 시간이 더 걸립니다.',
  ],
  StorageDepot: ['자재와 식량을 더 많이 보관합니다.', '저장고가 가득 찼다고 표시되면 지으세요.'],
  VehicleBay: ['더 큰 차량을 위한 차고입니다.', '날아다니는 호퍼를 만들려면 필요합니다.'],
  Tunnels: [
    '기지 아래로 판 통로입니다.',
    '바위가 방사선과 폭발을 막아 주고, 약탈자가 시설을 부수는 데 시간이 더 걸립니다.',
  ],
  Reactor: ['밤낮으로 전력을 냅니다.', '모래 폭풍의 영향을 받지 않습니다.'],
  HeatWell: ['뜨거운 암반에서 꾸준히 전력을 냅니다.', '기지 전체를 데워 주므로 추운 솔에도 추가 비용이 없습니다.'],
  Shield: ['대원을 향한 사격의 절반이 빗나갑니다.', '운석이 여기서 타 버립니다.'],
  Turret: ['약탈자를 스스로 쏘는 포입니다.', '전력이 필요합니다. 위치는 당신이 정합니다.'],
  Barracks: ['경비병이 두 배 빠르게 배웁니다.', '더 좋은 소총과 슈트도 여기서 만듭니다.'],
  Barricade: ['뒤에 숨어 싸울 수 있는 돌벽입니다.', '근처의 경비병이 맞는 횟수가 절반으로 줄어듭니다.'],
  Watchtower: [
    '언덕을 스스로 감시합니다. 사람이 앉아 있을 필요가 없습니다.',
    '습격을 8솔 먼저 보게 되고, 방해꾼이 더 자주 잡히며, 사정권 안의 포는 더 멀리 쏩니다.',
  ],
  Quarry: [
    '매 솔 기지에서 자재와 석재를 캡니다.',
    '여러 개 지을 수 있습니다. 성벽과 포탑 같은 중량물에는 석재가 듭니다.',
  ],
  Wall: [
    '기지를 빙 둘러치는 돌벽입니다.',
    '로버는 울타리를 뚫고 지나가지만 이 벽은 못 뚫습니다. 약탈자는 멈춰서 구멍을 내야 합니다. 공간이 더 필요하면 스스로 밖으로 밀려납니다.',
  ],
  RobotBay: [
    '로봇을 만들고 보관하고 충전합니다. 충전 자리가 네 개 늘어납니다.',
    '사람처럼 일하고 배우고 싸우며, 전력만 있으면 됩니다.',
  ],
  DronePad: [
    '직접 조종할 수 있는 드론입니다.',
    '새로운 곳을 찾고 먼 기지를 확인합니다. 누군가 무기를 가지면 기관포와 미사일 네 발을 답니다.',
  ],
};

/** What a better one does that the numbers do not say. Keyed by kind and tier. */
export const UPGRADE_TEXT = {
  Habitat2: '착륙 포드 대신 진짜 집입니다.',
  Habitat3: '두 층짜리 주거동이고, 꼭대기에는 유리 아래 정원이 있습니다.',
  Greenhouse2: '나무가 있는 유리 돔입니다.',
  Greenhouse3: '유리 아래 고리가 겹겹이 쌓인 작물입니다. 벌이 작물을 도와주고, 네 명이 안에서 살 수 있습니다.',
  LifeSupport2: '물 손실이 절반으로 줄어듭니다.',
  Workshop2: '거의 두 배 빠르게 짓고, 화성 암석으로 자재를 만듭니다.',
  Laboratory2: '연구 속도가 1.5배가 됩니다.',
  Turret3: '레일 두 개와 번개 한 줄기. 화성에서 이보다 세고 멀리 쏘는 것은 없습니다.',
  FuelPlant2: '연료가 두 배, 탱크도 더 커집니다.',
  Infirmary2: '부상이 훨씬 빨리 낫습니다.',
  RadiationShelter2: '방사선이 4분의 3 줄고, 전투원이 더 튼튼해집니다.',
  StorageDepot2: '두 배 넘게 보관합니다.',
  StorageDepot3: '처음 것의 다섯 배를 보관합니다.',
  VehicleBay2: '이동 후 차량이 더 빨리 준비됩니다.',
  Generator2: '전력이 늘고 밤을 위한 배터리가 생깁니다.',
  CommsArray2: '더 멀리 듣습니다.',
  Turret2: '암반에 고정했습니다. 더 멀리 쏘고 훨씬 세게 맞힙니다.',
  Barracks2: '경비병 학습 속도가 다시 60% 빨라집니다.',
  Barricade2: '경비병 두 명이 들어갑니다.',
  Watchtower2: '레이더가 습격을 12솔 먼저 보고 훨씬 넓은 지역을 살핍니다.',
  Quarry2: '자재는 거의 두 배, 석재는 두 배.',
  Wall2: '장갑판이 두 배로 두꺼워집니다. 뚫는 데 두 배 걸립니다.',
  RobotBay2: '두 층에 충전 열 자리, 수리도 더 빨라집니다.',
  Tunnels2: '사람도 그 아래에서 삽니다. 침상 여덟 개가 늘어납니다.',
  DronePad2: '더 오래 날고 드론 두 대를 쓰며, 격추될 확률이 절반으로 줄어듭니다.',
};

/** The build list, sorted by what you need. */
export const BUILD_GROUPS = [
  ['자원 확보', 'Quarry', 'Generator', 'Greenhouse', 'FuelPlant', 'LifeSupport', 'Reactor', 'HeatWell'],
  ['사람과 로봇', 'RobotBay', 'Habitat', 'Infirmary', 'RadiationShelter', 'Laboratory'],
  ['작업과 이동', 'Workshop', 'StorageDepot', 'CommsArray', 'VehicleBay', 'DronePad'],
  ['방어', 'Turret', 'Watchtower', 'Wall', 'Barracks', 'Shield'],
];

/** The reason for each one, in two or three words. */
export const BUILDING_PURPOSE = {
  Generator: '전력 생산',
  LifeSupport: '물 절약',
  Greenhouse: '식량 생산',
  Reactor: '대량 전력',
  HeatWell: '꾸준한 전력',
  Habitat: '침상 4개',
  Infirmary: '부상 치료',
  RadiationShelter: '폭발 대피',
  Laboratory: '발견',
  Workshop: '건설 가속',
  Quarry: '자재 채굴',
  StorageDepot: '공간 확장',
  FuelPlant: '이동용 연료',
  CommsArray: '지구 교신',
  VehicleBay: '호퍼 건조',
  DronePad: '정찰',
  Turret: '약탈자 제압',
  Watchtower: '조기 경보',
  Wall: '약탈자 지연',
  Barracks: '전투 훈련',
  RobotBay: '로봇 생산',
  Shield: '탄환 방어',
};

/** What these are built for. Their tile says how much of it they make. */
export const MAIN_OUTPUT = {
  Quarry: '자재',
  Generator: '전력',
  Greenhouse: '식량',
  FuelPlant: '연료',
  Reactor: '전력',
  HeatWell: '전력',
};

/** One is enough of these: once it stands it gets better, not more. */
export const ONE_IS_ENOUGH = new Set([
  'CommsArray',
  'Laboratory',
  'Infirmary',
  'RadiationShelter',
  'VehicleBay',
  'Barracks',
  'RobotBay',
  'DronePad',
  'Wall',
  'Tunnels',
  'HeatWell',
  'Shield',
]);

/** These go round the edge, towards whoever may attack. */
export const DEFENCES = new Set(['Turret', 'Barricade', 'Watchtower']);

/** The player picks the spot for everything but the wall, which goes all the way round. */
export const isPlacedByHand = (kind) => kind !== 'Wall';

/** Names short enough for a tile. Keyed by kind, or by kind and tier. */
export const SHORT_NAMES = {
  Generator: '태양광 패널',
  LifeSupport: '물 재순환기',
  Habitat: '주거구',
  Greenhouse: '온실',
  Workshop: '작업장',
  Laboratory: '연구소',
  FuelPlant: '연료 공장',
  CommsArray: '안테나',
  Infirmary: '의무실',
  RadiationShelter: '벙커',
  StorageDepot: '저장고',
  VehicleBay: '차량고',
  Turret: '포탑',
  Turret2: '50mm 기관포',
  Turret3: '레일건',
  Reactor: '핵융합로',
  HeatWell: '지열정',
  Shield: '방어막',
  Barracks: '병영',
  Barricade: '돌벽',
  Watchtower: '센서 기둥',
  Quarry: '채석장',
  Quarry2: '석재 공장',
  Wall: '돌벽',
  Wall2: '요새벽',
  RobotBay: '로봇 격납고',
  RobotBay2: '로봇 홀',
  DronePad: '드론 패드',
  Greenhouse2: '정원 돔',
  LifeSupport2: '개량 재순환기',
  Generator2: '개량 패널',
  CommsArray2: '대형 안테나',
  Habitat2: '주택',
  Habitat3: '공동주택',
  Greenhouse3: '바이오스피어',
  Workshop2: '공장',
  Laboratory2: '연구원',
  FuelPlant2: '정유 공장',
  Infirmary2: '병원',
  RadiationShelter2: '심층 벙커',
  StorageDepot2: '창고',
  StorageDepot3: '대형 창고',
  VehicleBay2: '격납고',
  Barracks2: '주둔지',
  Barricade2: '거점',
  Watchtower2: '레이더',
  DronePad2: '드론 격납고',
  Tunnels: '터널',
  Tunnels2: '지하 도시',
};
