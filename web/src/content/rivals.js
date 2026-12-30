// Everything the screens say about the neighbours.

/** How their people feel about their leaders. */
export const TEMPERS = ['만족', '불만', '분노', '반란 직전'];

/** Work against a neighbour, by the number the rules give it. */
export const MISSION = {
  scout: 0,
  steal: 1,
  sabotage: 2,
  assassinate: 3,
  rescue: 4,
  attack: 5,
  help: 6,
  fight: 8,
  relief: 9,
  revolt: 10,
  rob: 11,
  talks: 12,
  hunt: 13,
  manhunt: 14,
};

/** What there is to sign next with a neighbour, and what it is good for. */
export const LADDER = {
  Trade: { title: '교역 협정 체결', note: '보급품을 교환하고, 약탈을 멈춥니다' },
  Peace: { title: '평화 맺기', note: '60솔 동안 아무도 공격하지 않습니다' },
  Alliance: { title: '동맹 맺기', note: '당신 편에서 함께 싸웁니다' },
  Union: { title: '합류 권하기', note: '그들의 기지와 사람, 보급품이 당신 것이 됩니다' },
};

/** What came over with a colony that lost. */
export const ABSORBED_TEXT =
  '이제 그들의 기지는 당신 것입니다. 남은 보급품도 함께. 그들 중 몇 명은 당신과 살고 싶어 합니다.';

/** What comes with a colony that joined in peace. */
export const JOINED_TEXT =
  '그들의 기지와 보급품, 사람이 이제 당신 콜로니의 것입니다. 그중 네 명이 당신과 살고 싶어 합니다.';

/** What a colony in trouble brings when it asks to join you. */
export const PLEA_TEXT = '기지와 사람 네 명을 얻겠지만, 그들이 남긴 것이 거의 없습니다.';

/** Everybody makes one offer for a colony that cannot go on. */
export const BIDDING_TEXT =
  '다른 이들도 입찰할 수 있습니다. 제안은 한 번뿐이고, 가장 좋은 제안이 이기며 신뢰도 반영됩니다. 지면 돌려받습니다.';

/** How trade works, before and after signing. */
export const TRADE_HINTS = {
  before:
    '교역 협정을 맺으면 여기서 보급품을 교환할 수 있습니다. 광산 약탈도 멈춥니다. 평화를 맺기 전까지는 습격해 올 수 있습니다.',
  after: '저절로 오가는 것은 없습니다. 교환을 눌러야 합니다. 그들의 다음 수송대는 6솔 뒤에 옵니다.',
};

/** Every colony there can be, for telling who a line of news is about. */
export const COLONY_NAMES = /Vostok|Tianlong|Aurora|Meridian|Baikal|Solace|Kestrel|Halcyon|Ironwood|Cassini/;

/** Not a mission: nobody is sent. But it is looked at and decided on in the same place. */
export const DECLARE_WAR = -1;

/** What each job is called, and what it gets you. */
export const MISSION_TEXT = {
  [MISSION.scout]: {
    name: '정찰',
    about: '언덕에서 지켜봅니다. 쉽고, 초보자에게 좋은 연습입니다. 다녀올수록 더 많이 알게 됩니다.',
  },
  [MISSION.steal]: {
    name: '절도',
    about: '그들의 저장고에 침입합니다. 잘 훈련된 사람일수록 쉽게 들어가고 더 많이 가져옵니다.',
  },
  [MISSION.sabotage]: {
    name: '사보타주',
    about: '무기를 망가뜨립니다. 다음 습격이 늦어지고 약해집니다.',
  },
  [MISSION.assassinate]: {
    name: '암살',
    about: '그들의 지휘관이 죽고, 사고처럼 보입니다. 병사 하나를 잃습니다.',
  },
  [MISSION.rescue]: {
    name: '구출',
    about: '빼내 옵니다. 한 사람은 몰래 들어갈 수 있고, 팀은 성공 확률이 더 높습니다.',
  },
  [MISSION.attack]: {
    name: '공격',
    about: '당신 팀이 그들의 기지에서 싸웁니다. 병사 둘과 자재 60을 잃습니다.',
  },
  [MISSION.help]: {
    name: '원군 보내기',
    about: '그들과 함께 싸웁니다. 당신을 훨씬 더 신뢰하게 됩니다.',
  },
  [DECLARE_WAR]: {
    name: '선전포고',
    about: '한쪽이 지치거나 조건에 합의할 때까지 약탈자를 보냅니다.',
  },
  [MISSION.revolt]: {
    name: '반란 선동',
    about: '그들의 사람들을 지도자에게서 떼어 놓습니다. 몇 번 다녀와야 합니다. 그러면 봉기합니다.',
  },
  [MISSION.rob]: {
    name: '광산 털기',
    about: '그들의 광산 하나에 쌓인 것을 가져옵니다. 본 저장고보다 쉽지만, 양은 적습니다.',
  },
};
