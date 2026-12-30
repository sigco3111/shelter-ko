import { esc, primary, when } from '../html.js';

/** Who is attacking, how strong they are, and a way to go and look at them. */
export const attackerView = ({ id, name, soldiers }) =>
  `<p><b>${esc(name)}</b>이(가) 그들을 공격합니다. ${soldiers}</p>${when(id, `<button data-do="open|map|${id}">${esc(name)} 보기</button>`)}`;

/** A friend under attack, seen from a drone. */
export const siegeView = ({ id, name, attacker, left, isHelpThere }) => ({
  title: `${esc(name)} 공격받는 중`,
  body: `<p><b class="bad">${esc(attacker.name)}</b> in red. ${attacker.soldiers} ${isHelpThere ? '당신 경비병이 함께 있습니다.' : `${left} 안에 지원해야 합니다.`}</p>`,
  foot: `${when(!isHelpThere, primary('돕기', `open|map|${id}`))}<div class="under"><button data-do="recentre">기지로</button></div>`,
});
