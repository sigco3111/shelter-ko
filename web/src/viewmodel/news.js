// Which of the things that happened deserve a window, and where a line in the log leads.
import { ABSORBED_TEXT, BIDDING_TEXT, JOINED_TEXT, PLEA_TEXT } from '../content/rivals.js';
import { BREAKTHROUGHS } from '../content/science.js';
import { leaderName } from './leaders.js';
import { isGun, itemInNews, storyOf } from './luxuries.js';
import { inText } from './outposts.js';
import { attackerFacts } from './siege.js';
import { asLabel, listOf, sols } from './format.js';
import { termsOutcome, termsText } from './talks.js';

const MOST_SHOWN = 6;

const WHERE_KINDS_LEAD = {
  treasure: 'open|luxuries',
  haul: 'open|guns',
  join: 'open|crew',
  level: 'open|crew',
  drone: 'open|map',
  scan: 'open|map',
  drop: 'open|map',
  city: 'open|city',
  prisoner: 'open|prisoner',
};

const outpostNamedIn = (text, { outposts }) =>
  outposts.find((o) => text.toLowerCase().includes(o.name.toLowerCase()));

/** Where tapping a line in the log leads. `tripSite` is where the team was. */
export function linkFor(event, state, tripSite) {
  if (event.kind === 'quiet') return `open|map|${state.outposts.find((o) => o.silent)?.site}`;
  if (event.kind === 'home') return `open|map|${tripSite}`;
  if (WHERE_KINDS_LEAD[event.kind]) return WHERE_KINDS_LEAD[event.kind];
  if (event.kind === 'outpost') return `open|map|${outpostNamedIn(event.text, state)?.site ?? ''}`;
  const gang = state.gangs.find((g) => event.text.includes(g.name) || event.text.includes(g.leader));
  if (gang) return `open|map|${gang.id}`;
  const rival = state.rivals.find(
    (r) => event.text.includes(r.name) && (!r.beaten || event.kind === 'absorb'),
  );
  if (rival) return `open|map|${rival.id}`;
  return event.kind === 'built' ? 'open|build' : '';
}

export function revoltAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.includes(r.name));
  const text = event.text.replace(/^The revolt at \w+ failed\. /, '실패했습니다. ');
  return {
    title: `${rival.name}의 반란`,
    lines: [`${text}.`],
    buttons: { action: { label: '보기', go: `look|${rival.id}` } },
  };
}

export function deathAlert(events) {
  if (/killed/.test(events[0].text))
    return {
      title: `${listOf(events.map((e) => e.text.split(' — ')[0]))} died`,
      lines: ['전투 중 사망.'],
    };
  const wasWater = /life support/.test(events[0].text);
  return {
    title: `${listOf(events.map((e) => e.text.split(' — ')[0]))} died`,
    lines: [wasWater ? '물이 너무 줄었습니다.' : '식량이 부족했습니다.'],
    buttons: { action: { label: '이유 보기', go: `see|stock|${wasWater ? 'Water' : 'Food'}` } },
  };
}

/** Somebody out there found the colony. They say why they are pleased, or not. */
const FIRST_STEPS = {
  true: '외교관을 보내 무엇을 거래할지 들어보세요.',
  false: '지켜보세요.',
};

export function helloAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.includes(r.name));
  const [title, ...rest] = event.text.split('. ');
  const [greeting, gift] = title.split(', and sent ');
  const isFriend = rival.relation >= 0;
  return {
    title: greeting,
    lines: [
      gift ? `보낸 것: ${gift}.` : rest.map((line) => `${line}.`).join(' '),
      rival.grudge ? '곧 공격해 올 것입니다. 보안 인력을 배치하세요.' : FIRST_STEPS[isFriend],
    ],
    buttons: { action: { label: '보기', go: `look|${rival.id}` } },
  };
}

/** Somebody who wanted nothing from you until now, except your ground. */
export function turnedAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.startsWith(r.name));
  const [title, rest] = event.text.split('. ');
  return {
    title,
    lines: [`${rest}. 곧 공격해 올 것입니다. 보안 인력을 배치하세요.`],
    buttons: { action: { label: '보기', go: `look|${rival.id}` } },
  };
}

/** The first dome of your city stands. Everything else that happens there can wait in the log. */
export function cityAlert(event, state) {
  if (!/ is open, and the first people/.test(event.text)) return null;
  return {
    title: `${state.city.name}이(가) 문을 열었습니다`,
    lines: ['처음 사람들이 들어왔습니다. 그곳에서 크레딧으로 값을 치릅니다.'],
    buttons: { action: { label: '보기', go: 'see|city' }, dismiss: { label: '나중에' } },
  };
}

/** A colony lost its war with you, and is part of yours now. */
export function absorbedAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.startsWith(r.name));
  return {
    title: event.text,
    lines: [ABSORBED_TEXT],
    buttons: { action: { label: '보기', go: `look|${rival.id}` } },
  };
}

/** Bought, or talked into it. */
export const joinedAlert = (name, id) => ({
  title: `${name}은(는) 이제 당신 것입니다`,
  lines: [JOINED_TEXT],
  buttons: { action: { label: '보기', go: `look|${id}` } },
});

/** A colony in trouble wants to become part of yours. The offer stands for a while. */
export function pleaAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.includes(r.name));
  if (!rival?.plea) return null;
  return {
    title: `${rival.name}이(가) 함께하고 싶어 합니다`,
    lines: [PLEA_TEXT],
    buttons: { action: { label: '들여보내기', go: `letThemJoin|${rival.id}` }, dismiss: { label: '나중에' } },
  };
}

/** A friend is under attack: by whom, and how strong they are. */
export function helpAlert(event, state) {
  const friend = state.rivals.find((r) => r.distress != null && event.text.includes(`도움을 청`));
  if (!friend) return null;
  const { name, soldiers } = attackerFacts(state, friend);
  return {
    title: `${friend.name}이(가) 도움을 청합니다`,
    lines: [`${name}이(가) 그들을 공격하고 있습니다. ${soldiers}`, `${sols(friend.distress)} 안에 도와주세요.`],
    buttons: { action: { label: '보기', go: `see|map|${friend.id}` }, dismiss: { label: '지금은 안 함' } },
  };
}

/** The team lies on a ridge above the camp. The player can go in with them. */
export function campAlert(event, state) {
  const hunt = state.missions.find((m) => m.atCamp);
  const gang = hunt && state.gangs.find((g) => g.id === hunt.rival);
  if (!gang) return null;
  return {
    title: '소굴을 찾았습니다',
    lines: [`${event.text}. Nobody has seen them yet.`],
    buttons: {
      action: { label: '직접 쏘기', go: `shootout|${gang.id}` },
      dismiss: { label: '팀에게 맡기기' },
    },
  };
}

const gangInNews = ({ text }, state) =>
  state.gangs.find((g) => g.hunt && (text.includes(g.leader) || text.includes(g.name)));

/** A hunter has somebody in sight. It is up to you how it ends, but not for ever. */
export function foundAlert(event, state) {
  const gang = gangInNews(event, state);
  if (!gang?.hunt.watching) return null;
  return {
    title: event.text,
    lines: [`${sols(gang.hunt.watching)} 동안 지켜본 뒤 체포를 시도합니다.`],
    buttons: {
      action: { label: '결정하기', go: `see|map|${gang.id}` },
      dismiss: { label: '그들에게 맡기기' },
    },
  };
}

export function brokeAlert(event, state) {
  const gang = gangInNews(event, state);
  if (!gang) return null;
  const [more] = state.huntBudgets;
  return {
    title: '추적자에게 자금이 필요합니다',
    lines: [
      `${event.text}. Without it they go on slowly.`,
      `지금까지 입은 피해 ${gang.costYou}, 추적 비용 ${gang.huntCost}.`,
    ],
    buttons: {
      action: { label: `자재 ${more} 보내기`, go: `addToHunt|${gang.id}|${more}` },
      dismiss: { label: '나중에' },
    },
  };
}

/** What an outlaw left behind, on show. */
export function haulAlert(event, state) {
  const [how, had = ''] = event.text.split(' 가지고 있던 것: ');
  const [title, ...rest] = how.split('. ');
  const names = had.split(', ');
  const items = state.luxuries.owned.filter((item) => names.includes(item.name)).slice(-MOST_SHOWN);
  const others = names.filter((name) => name && !items.some((item) => item.name === name));
  const hasGun = items.some(isGun);
  return {
    title: title.replace(/\.$/, ''),
    lines: [rest.join('. '), others.length ? `그 밖에: ${others.join(', ')}.` : ''],
    buttons: {
      items,
      ...(hasGun && { action: { label: '총 보기', go: 'see|guns' } }),
      dismiss: { label: '좋습니다' },
    },
  };
}

/** Somebody was taken, and what can be done about it. */
export function kidnapAlert(event, state) {
  const gang = state.gangs.find((g) => g.holds.some((name) => event.text.includes(name)));
  if (!gang) return null;
  const [victim] = gang.holds;
  return {
    title: `${victim}이(가) 끌려갔습니다`,
    lines: [
      `${event.text}.`,
      `자재 ${state.ransom}을(를) 요구합니다. ${sols(gang.joinsIn)} 뒤에는 ${victim}이(가) 그들과 합류합니다.`,
    ],
    buttons: { action: { label: '소굴 보기', go: `see|map|${gang.id}` }, dismiss: { label: '지금은 안 함' } },
  };
}

/** Our people could not drive them off: who was hurt, and a way to send more. */
export function moreHelpAlert(event, state) {
  const friend = state.rivals.find((r) => event.text.includes(`${r.name}이(가) 도움을 더 청합니다`));
  if (friend?.distress == null) return null;
  const [failed, ...rest] = event.text.split('. ');
  return {
    title: `${friend.name}에게 도움이 더 필요합니다`,
    lines: [
      `${failed}.`,
      ...rest.slice(0, -1).map((line) => `${line}.`),
      `${sols(friend.distress)} 동안 버팁니다.`,
    ],
    buttons: { action: { label: '더 보내기', go: `see|map|${friend.id}` }, dismiss: { label: '지금은 안 함' } },
  };
}

/** The attackers are gone, and what it cost us. */
export function reliefAlert(event) {
  const [saved, ...losses] = event.text.split('. ');
  return {
    title: saved,
    lines: [
      losses.length ? `${losses.join('. ')}.` : '다친 사람은 없습니다.',
      '그들은 어떻게든 감사할 방법을 찾을 것입니다.',
    ],
  };
}

/** Somebody you helped sends something back. */
export function thanksAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.startsWith(r.name));
  const item = itemInNews(event, state);
  return {
    title: `${leaderName(rival)}이(가) 고맙다고 합니다`,
    lines: [`${event.text}.`, item && storyOf(item)],
    buttons: { item },
  };
}

/** A team picked up something too pretty for the lab. */
export function treasureAlert(event, state) {
  const item = itemInNews(event, state);
  if (!item) return null;
  return {
    title: item.name,
    lines: ['팀이 이것을 가져왔습니다.', storyOf(item)],
    buttons: { item, dismiss: { label: '가지기' } },
  };
}

const FAILED = /got nowhere with|caught | drove off /,
  REFUSED = /will not sell|will not talk/;

function titleOf({ kind, text }, name) {
  if (kind !== 'fail') return `${name} 보고`;
  return REFUSED.test(text) ? `${name}: 거절` : `${name}에서 일이 틀어졌습니다`;
}

/** Somebody you sent, or a drone, is back from another colony: what came of it, and what is known there now. */
export function spyAlert(event, state) {
  const rival = state.rivals.find((r) => !r.beaten && event.text.includes(r.name));
  if (!rival || (event.kind === 'fail' && !FAILED.test(event.text) && !REFUSED.test(event.text))) return null;
  const known = [
    rival.people && `${rival.people}명`,
    rival.strength != null && `병력 ${rival.strength}`,
  ].filter(Boolean);
  return {
    title: titleOf(event, rival.name),
    lines: [`${event.text}.`, known.length > 0 && `보유: ${listOf(known)}.`].filter(Boolean),
    buttons: {
      action: { label: '알려진 것 전부', go: `see|map|${rival.id}|about` },
      dismiss: { label: '좋습니다' },
    },
  };
}

/** Your diplomat asked, and they named a price for the whole colony. */
export function priceAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.includes(r.name));
  if (!rival?.sale?.price) return null;
  const { price, last, sols: left } = rival.sale;
  const canPay = state.resources.find((r) => r.name === 'Materials').amount >= price;
  return {
    title: `${rival.name}이(가) 팔려고 합니다`,
    lines: [
      `콜로니 전체 값은 자재 ${price}: 건물, 사람, 그들이 가진 것 전부입니다.`,
      last ? `마지막 가격입니다. ${sols(left)} 남았습니다.` : '값을 치르거나, 깎아 달라고 할 수 있습니다.',
    ],
    buttons: {
      action:
        canPay && last
          ? { label: '사기', go: `buy|${rival.id}` }
          : { label: '제안 보기', go: `see|map|${rival.id}|talk` },
      dismiss: { label: '나중에' },
    },
  };
}

/** A colony that cannot go on, and everybody may bid for it. */
export function biddingAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.startsWith(r.name));
  if (!rival?.bidding) return null;
  return {
    title: `${rival.name}이(가) 새 보금자리를 찾습니다`,
    lines: ['혼자서는 버틸 수 없습니다.', BIDDING_TEXT],
    buttons: {
      action: { label: '제안하기', go: `see|map|${rival.id}|talk` },
      dismiss: { label: '그냥 두기' },
    },
  };
}

/** Your diplomat is back with what they want. It can wait: the offer stands for a while. */
export function termsAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.includes(r.name));
  if (!rival?.terms) return null;
  const { terms } = rival;
  return {
    title: `${rival.name}이(가) 조건을 내겁니다`,
    lines: [`${termsText(terms)}.`, terms.why ? `${asLabel(terms.why)}.` : `${termsOutcome(rival)}.`],
    buttons: {
      action: terms.why
        ? { label: '보기', go: `see|map|${rival.id}|talk` }
        : { label: '동의', go: `acceptTerms|${rival.id}` },
      dismiss: { label: '나중에' },
    },
  };
}

/** The thing that would fix it is being built already: finish it sooner. */
function rushAlert(stock, { name, sols: solsLeft, offer }) {
  return {
    title: `${stock.name}이(가) 바닥나고 있습니다`,
    lines: [
      `${sols(stock.sols)} 남았습니다.`,
      `${name}: ${solsLeft == null ? '건설 중 아님' : `${sols(solsLeft)} 뒤 완공`}`,
    ],
    buttons: {
      action: { label: `서두르기, 자재 ${offer.cost}`, go: offer.go },
      dismiss: { label: '기다리기' },
    },
  };
}

/** `remedy` is a hint that would help, or nothing. `underWay` is what is being built against it. */
export function shortageAlert(stock, remedy, underWay) {
  if (underWay) return rushAlert(stock, underWay);
  const canOpenRemedy = remedy && /^open/.test(remedy.do);
  return {
    title: `${stock.name} is running out`,
    lines: [`${sols(stock.sols)} left.`, remedy ? `${remedy.text}.` : ''],
    buttons: canOpenRemedy
      ? { action: { label: '실행', go: remedy.do.replace(/^open/, 'see') }, dismiss: { label: '나중에' } }
      : { action: { label: '이유 보기', go: `see|stock|${stock.name}` } },
  };
}

/** What happened at a base of ours that had stopped answering, whoever went to look. */
export function outpostAlert({ text }, state) {
  const said = text.toLowerCase();
  const isLost = /took over|driven off/.test(said);
  const outpost = state.outposts.find((o) => said.includes(o.name.toLowerCase()) && (!isLost || o.heldBy));
  const name = outpost ? `${inText(outpost)}` : '당신의 기지';
  const lines = [`${text}.`];
  if (isLost && outpost) {
    lines.push('되찾을 때까지 그들이 만든 것을 가집니다.');
    const action = { label: '지원 보내기', go: `see|map|${outpost.site}` };
    return { title: `${name}을(를) 잃었습니다`, lines, buttons: { action, dismiss: { label: '나중에' } } };
  }
  if (/caught one/.test(said)) {
    const action = { label: '포로 보기', go: 'see|prisoner' };
    return { title: `${name}을(를) 되찾았습니다`, lines, buttons: { action, dismiss: { label: '나중에' } } };
  }
  return { title: /took back|yours again/.test(said) ? `${name}을(를) 되찾았습니다` : `${name} 소식`, lines };
}

/** Who moved in, where they came from and what they can do. */
export function newcomersAlert(people) {
  const [first] = people;
  return {
    title: people.length > 1 ? `${people.length}명이 이사 왔습니다` : `${first.name}이(가) 이사 왔습니다`,
    lines: ['사람을 눌러 자세히 보세요.'],
    buttons: { people },
  };
}

export function breakthroughAlert(id, state) {
  const [text, link] = BREAKTHROUGHS[id];
  return {
    title: `돌파구: ${state.science.names[id]}`,
    lines: [`${text}.`],
    buttons: link && { action: { label: link[0], go: link[1] }, dismiss: { label: '나중에' } },
  };
}

export const flareAlert = (state) => ({
  title: `${sols(state.weather.flareIn)} 뒤 태양 플레어가 닥칩니다`,
  lines: ['바깥에 있으면 방사선을 크게 받습니다. 바위가 막아줍니다.'],
  buttons: {
    action: { label: '모두 안으로', go: 'comeIn' },
    dismiss: { label: '위험 감수' },
  },
});

export const CONTACT_ALERT = {
  title: '지구가 듣고 있습니다',
  lines: [
    '당신이 죽은 줄 알았습니다. 이제 가끔 보급 포드를 보내며, 매번 로봇 하나 분의 부품을 함께 보냅니다.',
  ],
  buttons: { action: { label: '다음 할 일', go: 'see|goals' } },
};

/** The end of the struggle with the neighbours. */
export function settledAlert({ rivals, outposts }) {
  const friends = rivals.filter((r) => !r.beaten).map((r) => r.name);
  const gone = rivals.filter((r) => outposts.some((o) => o.site === r.id)).map((r) => r.name);
  const standing = `${listOf(friends)}이(가) 당신 편입니다. 이제 두려울 사람이 없습니다.`;
  return {
    title: '화성은 당신 것입니다',
    lines: [
      friends.length && gone.length
        ? `${listOf(gone)}도 당신 콜로니의 일부입니다.`
        : '',
      friends.length ? standing : '다른 콜로니는 남아 있지 않습니다.',
      '계속 지을 수 있습니다.',
    ],
  };
}

export const someoneIsOutside = (state) =>
  state.crew.some((c) => /Outpost/.test(c.doing)) || state.trips.some((trip) => trip.phase === 'Outbound');
