import { choices, secondary, tabBar, when } from '../html.js';

const option = (go, title, note) => ({ go, title, note });

const testTools = ({ crew }) => `
  <h3>시간</h3>${choices([
    option('skipSols|1', '1솔 건너뛰기', '무슨 일이 일어나는지 보기'),
    option('skipSols|10', '10솔 건너뛰기', '사건이 생기면 멈춤'),
  ])}
  <h3>사람</h3>${choices([
    option('cheat|people', '사람 10명 추가', `현재 ${crew.length}명`),
    option('cheat|skills', '모두 훈련', '한 단계 상승'),
    option('cheat|earth', '지구와 교신', '안테나 건너뛰기'),
    option('cheat|robots', '로봇 3대 추가', '비무장'),
  ])}
  <h3>상황 만들기</h3>${choices([
    option('cheat|raid', '습격', '지금 바로'),
    option('cheat|prisoner', '포로', '한 명 잡음'),
    option('cheat|war', '전쟁', '호퍼와 함께'),
    option('cheat|caught', '누가 잡힘', '구하러 가기'),
    option('cheat|robbed', '털림', '최악의 이웃에게'),
    option('cheat|bids', '입찰 대상', '최악의 이웃'),
    option('cheat|plea', '합류 희망', '최악의 이웃'),
    option('cheat|ally', '가까운 동맹', '최악의 이웃'),
    option('cheat|revolt', '반란', '최악의 이웃에서'),
    option('cheat|science', '돌파구', '다음 것'),
    option('cheat|map', '지도 열기', '모두 보기'),
    option('cheat|flare', '태양 폭발', '몇 솔 뒤'),
    option('cheat|meteor', '운석', '다음 솔'),
    option('cheat|quake', '화성 지진', '다음 솔'),
    option('cheat|landing', '콜로니 착륙', '다음 솔'),
    option('cheat|city', '완성된 도시', '크레딧 1000과 함께'),
    option('cheat|quiet', '교신 두절', '두 번째 기지와'),
  ])}`;

/** Somewhere to try things, away from the player's own game. */
function readyMadeView({ isReadyMade, hasReadyMade }) {
  const open = hasReadyMade
    ? option('openReadyMade', '돌아가기', '떠날 때 그대로. 당신 게임은 보관됩니다')
    : option('openReadyMade', '열기', '도시와 거의 모든 건물이 지어진 상태. 당신 게임은 보관됩니다');
  const options = isReadyMade
    ? [
        option('backToOwn', '내 게임으로', '떠날 때 그대로'),
        option('renewReadyMade', '처음부터 시작', '여기서 한 일은 사라집니다'),
      ]
    : [open];
  return `<h3>준비된 콜로니</h3>${choices(options)}`;
}

/** More neighbours for a game that is under way. */
function neighboursView({ neighbours, mostNeighbours }) {
  const isFull = neighbours >= mostNeighbours;
  const note = isFull ? '더 들어갈 자리가 없습니다' : '2솔 뒤 착륙합니다';
  return `<h3>주변 콜로니: ${neighbours}</h3>${choices([
    { go: 'addColony', title: '콜로니 추가', note, disabled: isFull },
  ])}`;
}

export function settingsView(state) {
  const hidden = state.muted?.length || 0;
  const hintTabs = [
    ['all', '전체'],
    ['few', '긴급만'],
  ];
  const testTabs = [
    [0, '끔'],
    [1, '켬'],
  ];
  const restore = secondary(`숨긴 힌트 ${hidden}개 복원`, 'unmute');
  return {
    title: '설정',
    body: `<h3>상단 힌트</h3>${tabBar('hints', hintTabs, state.hints === 'few' ? 'few' : 'all')}
      ${when(hidden, restore)}
      ${neighboursView(state)}
      <h3>테스트 모드</h3><p>이것저것 해 보기 위한 모드. 모든 것이 무료이고 즉시 되며, 아무도 죽지 않습니다.</p>
      ${tabBar('testing', testTabs, state.testing ? 1 : 0)}${readyMadeView(state)}${state.testing ? testTools(state) : ''}`,
  };
}
