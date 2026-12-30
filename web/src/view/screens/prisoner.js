import { esc, when } from '../html.js';

/** What to do with somebody you caught. The numbers are the fates the rules know. */
const FATE = { interrogate: 0, trade: 1, imprison: 2, recruit: 3 };

function chanceToJoin({ prisoner, struggling, bunks, waiting }) {
  if (bunks <= waiting) return '빈 침상 없음';
  return struggling ? `${esc(prisoner)}에서는 삶이 고단합니다. 받아들일지도 모릅니다` : '집에 가고 싶어 합니다';
}

export function prisonerView(state) {
  const { prisoner, crew, prisonerWork, prisonersDig, prisonRoom, talked, refused, tradeFor, outlaw } = state;
  if (!prisoner) return { title: '포로', body: '<p>아무도 기다리지 않습니다.</p>' };
  const captive = crew.find((c) => c.doing === 'Captive' && /^gang/.test(c.heldBy) === Boolean(outlaw));
  const earns = `+${prisonerWork} ${prisonersDig} 매 솔`;
  const button = (className, fate, label, note, disabled = false) =>
    `<button class="${className}" data-do="prisoner|${fate}" ${disabled ? 'disabled' : ''}>${label}<small>${note}</small></button>`;
  const interrogate = button(
    'quiet',
    FATE.interrogate,
    '심문',
    outlaw ? '야영지 위치 알아내기' : '병력과 다음 습격 알아내기',
  );
  const recruit = button(
    'quiet',
    FATE.recruit,
    '합류 권하기',
    chanceToJoin(state),
    state.bunks <= state.waiting,
  );
  const swap = captive
    ? button('quiet', FATE.trade, `${esc(captive.name)}과 교환`, '당신 사람을 돌려받습니다')
    : button('quiet', FATE.trade, ...(outlaw ? ['풀어주기', ''] : ['교환', `자재 +${tradeFor}`]));
  return {
    title: `${esc(prisoner)} 출신 포로`,
    body:
      when(talked, '<p>아는 것을 말했습니다.</p>') +
      when(refused, '<p>합류하고 싶어 하지 않습니다.</p>'),
    foot: [
      button('go', FATE.imprison, '수감', prisonRoom ? earns : '자리 없음', !prisonRoom),
      when(!refused, recruit),
      when(!talked, interrogate),
      swap,
    ].join(''),
  };
}
