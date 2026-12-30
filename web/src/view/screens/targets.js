import { each, esc } from '../html.js';

const pin = (spots) => (target) => {
  const { name, note, mood, disabled } = target;
  const { x, y } = spots[name];
  return `<button data-do="aimAt|${name}" style="left:${x}%;top:${y}%" ${disabled ? 'disabled' : ''}>
    <b>${name}</b><small class="${mood}">${note}</small></button>`;
};

/** A picture of their base. Tapping a building picks it. */
export function targetsView({ name, base, targets, id }, basePictureOf) {
  const { url, spots } = basePictureOf(id, base);
  return {
    title: '',
    body: `<h2>사보타주<small>${esc(name)}</small></h2><p>정찰병이 찍은 사진입니다. 부술 것을 탭하세요.</p>
      <div class="their-base"><img src="${url}" alt="">${each(targets, pin(spots))}</div>`,
    foot: '<div class="under"><button data-do="work|">뒤로</button></div>',
  };
}
