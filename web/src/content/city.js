// Everything the screens say about the city.

/** What can stand there, and why you would want it. */
export const CITY_PLACES = {
  Market: '크레딧으로 사고팝니다. 고물 로봇 마당도 함께 있습니다',
  Bar: '소문, 일자리를 찾는 사람들, 그리고 카드 테이블',
  Rail: '기지에서 오는 기차. 손님이 늘어 크레딧도 늘어납니다',
};

/** What the parts you can take are called. */
export const SHARE_WORDS = [
  [0.25, '4분의 1'],
  [0.33, '3분의 1'],
  [0.5, '절반'],
  [0.67, '3분의 2'],
  [0.75, '4분의 3'],
  [1, '전부'],
];

/** Old robots, by the number of their job: what they are called, and what they do. */
export const CLUNKER_JOBS = [
  ['청소봇', '태양광 패널의 먼지를 닦아 냅니다'],
  ['운반봇', '광산과 채석장 수확이 조금 늘어납니다'],
  ['수확봇', '온실에서 식량을 조금 더 거둡니다'],
  ['용접봇', '수리를 돕습니다'],
  ['감시봇', '성벽에 서서 조금 더 일찍 알려 줍니다'],
];

/** The stories they tell about themselves. */
export const CLUNKER_PASTS = [
  '같은 격납고를 11년 동안 쓸었습니다. 격납고가 문을 닫았다는 말은 아무도 해 주지 않았습니다.',
  '어디서 왔는지 말하지 않습니다. 경찰 배지를 보면 숨습니다.',
  '광산이 무너질 때까지 광석을 날랐습니다. 스스로 파고 나왔는데, 시간이 좀 걸렸습니다.',
  '화물선에서 수프를 날랐습니다. 지금도 어떻게 드시는지 묻습니다.',
  '카드 게임에서 땄다가 그날 밤에 다시 잃었습니다. 지금까지 주인이 여섯 명입니다.',
  '극지에서 걸어서 여기까지 왔습니다. 발 하나는 자기 것이 아닙니다.',
  '아무것도 없는 창고를 지켰습니다. 아주 잘 지켰습니다.',
  '화성 최초의 돔을 자기가 지었다고 합니다. 다른 로봇들도 다 그럽니다.',
  '누군가 웃는 얼굴을 칠해 놓았습니다. 그 이야기는 꺼내기 싫어합니다.',
  '첫 착륙 때 남겨졌습니다. 오래 기다렸고, 그러다 기다리기를 그만두었습니다.',
];

/** How good one is, once somebody who knows machines has had a look. */
export const CLUNKER_QUALITY = [
  '',
  '고물입니다. 계속 고장 날 겁니다',
  '보통입니다. 가끔 고장 납니다',
  '튼튼합니다. 오래 갈 겁니다',
  '녹 아래에 뭔가 특별한 것이 있습니다. 둘 몫을 합니다',
];

/** What people at the card table say, by who they are. */
export const TABLE_TALK = {
  miner: [
    '먼지가 다 들어갑니다. 카드에도.',
    '이걸 위해 지하에서 열두 솔을 보냈습니다.',
    '내 곡괭이가 나보다 운이 좋았습니다.',
    '한 판만 더. 그리고 집에 갈 겁니다. 아마도.',
  ],
  hunter: [
    '사람을 찾아주고 먹고삽니다. 좋은 패는 잘 못 받습니다.',
    '문에 등을 대고 앉지 마세요.',
    '밖에 게시판 봤나? 그게 내 월세야.',
    '조용한 쪽이 값이 가장 나갑니다.',
  ],
  leader: [
    '집에서는 내가 여기 있는 걸 몰라요.',
    '콜로니 하나 돌리는 게 이 패보다 쉽습니다.',
    '언제 한번 철도 이야기 좀 합시다.',
    '거래하는 방식대로 치시네요.',
  ],
  outlaw: [
    '여기서 날 본 적 없죠.',
    '나는 지지 않아요. 빌려줄 뿐이죠.',
    '좋은 곳이군. 경비는 별로 없네.',
    '내 친구가 이 부츠 값을 냈어. 아직 모르지만.',
  ],
};
export const TABLE_WINS = ['하! 이제야.', '그거면 되겠네.', '봤어?'];
export const TABLE_LOSSES = ['내 저녁이 날아갔네.', '저 로봇 손버릇이 아주 좋아.', '맨날 이래.'];
