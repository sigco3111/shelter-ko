// Who goes to another colony, or what is told there. The best choice is picked already, and any other is one tap away.
import { asLabel, sols } from './format.js';
import { whereabouts } from './people.js';

const PURPOSES = {
  talks: { title: '누가 그들과 이야기할까요?', about: '경험이 많을수록 더 좋은 조건을 얻습니다.', go: 'sendDiplomat' },
  sale: { title: '누가 값을 물어볼까요?', about: '경험이 많을수록 값이 내려갑니다.', go: 'askToSell' },
  move: { title: '누가 그곳으로 옮길까요?', about: '영구히 떠납니다.', go: 'sendPerson' },
};
const IN_SECURITY = 7;

const personCard = (state, person, chosenId) => ({
  id: person.id,
  name: person.name,
  level: person.experience,
  isChosen: person.id === chosenId,
  notes: [person.order === IN_SECURITY ? '보안 근무' : whereabouts(state, person)],
});

const lessonScreen = (rival) => ({
  title: '무엇을 알려줄까요?',
  about: '당신이 간직하고, 그들도 그것을 압니다.',
  choices: rival.lessons.map(({ id, name }) => ({
    go: `shareDiscovery|${rival.id}|${id}`,
    title: name,
    note: '',
  })),
  refusal: rival.giftIn ? `${sols(rival.giftIn)} 뒤 다시` : '',
});

export function envoyScreen(state, rival, { who, person }) {
  if (who === 'lesson') return lessonScreen(rival);
  const { title, about, go } = PURPOSES[who];
  const isMove = who === 'move';
  const able = state.crew.filter((c) => (isMove ? c.canMove : c.canTalk));
  const usual = isMove ? state.luxuries.spareId : rival.diplomatId;
  const chosen = able.find((c) => c.id === person) || able.find((c) => c.id === usual) || able[0];
  const refusal = { talks: rival.noTalks, sale: rival.sale?.why }[who];
  return {
    title,
    about,
    people: able.sort((a, b) => b.experience - a.experience).map((c) => personCard(state, c, chosen?.id)),
    send: {
      label: asLabel(refusal) || (chosen ? `${chosen.name} 보내기` : '지금은 아무도 시간이 없습니다'),
      go: `${go}|${rival.id}|${chosen?.id}`,
      disabled: Boolean(refusal) || !chosen,
    },
  };
}
