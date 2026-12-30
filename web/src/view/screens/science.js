import { sols } from '../../viewmodel/format.js';
import { each, esc, primary, progressRow, when } from '../html.js';

const row = (className) => (find) =>
  `<div class="place ${className}"><span><b>${esc(find.name)}</b><small>${esc(find.note)}</small></span></div>`;

function benchView({ current, hasLab, known }) {
  if (!current) {
    const idle = known.length
      ? '지금은 연구소가 연구할 것이 없습니다.'
      : '팀이 탐사에서 가져온 것을 연구소가 스스로 연구합니다.';
    return `<p>${idle}</p>`;
  }
  const name = esc(current.name);
  if (!hasLab)
    return `<h3>연구소를 기다리는 중</h3><p>${name}</p>${primary('연구소 건설', 'open|build|Laboratory1')}`;
  const status = current.solsLeft > 0 ? sols(current.solsLeft) : '전력 없음';
  return `<h3>연구소에서</h3><div class="jobs">${progressRow(name, status, current.share)}</div>`;
}

export function scienceView(science) {
  const { queued, known, unknown } = science;
  return {
    title: '발견',
    body: [
      benchView(science),
      when(queued, `<p class="sub">다음: ${esc(queued)}</p>`),
      when(known.length, `<h3>돌파구</h3>${each(known, row('알려짐'))}`),
      when(unknown.length, `<h3>아직 미지</h3>${each(unknown, row('잃어버림'))}`),
    ].join(''),
  };
}
