import { percent, sols } from '../../viewmodel/format.js';
import { amounts, each, esc, icon, primary, progressRow, rushButton, secondary, tag, when } from '../html.js';
import { infoCard } from './cards.js';

function jobView({ solsLeft, share, rush }) {
  const heading = solsLeft == null ? '작업장에 사람이 없습니다' : `${sols(solsLeft)} 남음`;
  return `<div class="jobs">${progressRow(heading, percent(share), share, rush ? rushButton(rush) : '')}</div>`;
}

function introView({ job, building, text, repair }) {
  if (job) return jobView(job);
  if (!building.ok) return `<p class="warn">고장. ${esc(repair)}</p>`;
  return `<p><b>${text[0]}</b> ${text[1]}</p>`;
}

function postsView({ posts, building, staffing }) {
  const post = (name) => `<span class="${name ? '' : 'empty'}">${esc(name || '비어 있음')}</span>`;
  const bonus = `<p class="good">숙련된 사람: +${percent(building.bonus)}</p>`;
  return `<div class="posts">${each(posts, post)}</div><p>${staffing}</p>${when(building.bonus > 0, bonus)}`;
}

function candidatesView({ candidates, building }) {
  // whoever has a job can still be moved, but it says what they would leave
  const row = ({ id, name, level, icon: iconName, job }) =>
    `<button class="jobrow${job ? ' taken' : ''}" data-do="post|${id}|${building.id}"><b>${esc(name)}</b><em>${icon(iconName)}${level}</em><small>${esc(job || '미배치')}</small></button>`;
  return `<div class="jobs-list">${each(candidates, row)}</div>`;
}

function shortcutView({ building, study }) {
  if (!building.ok) return '';
  if (building.kind === 'Laboratory')
    return secondary(study ? `${esc(study)} 연구 중` : '발견', 'open|science');
  return building.kind === 'Barracks' ? secondary('보안팀', 'open|crew|guard') : '';
}

function actionsView({ building, canSendStaff, canMove, upgrade, vehicle }) {
  return [
    when(canSendStaff, secondary('사람 들여보내기', 'pickTeam')),
    when(canMove, secondary('이동', `moveBuilding|${building.id}`)),
    upgrade ? primary(upgrade.label, `upgrade|${building.id}`, upgrade.disabled) : '',
    vehicle ? primary(esc(vehicle.label), 'upgradeVehicle', vehicle.disabled) : '',
  ].join('');
}

export function buildingView(screen) {
  if (!screen) return { title: '없어짐', body: '' };
  const { building, name, job, posts, candidates, humanoids, makes } = screen;
  if (!building) return { title: esc(name), body: jobView(job) };
  // picking somebody takes the whole screen: the list is long enough
  if (candidates)
    return {
      title: `${esc(name)}<small>누구를 보낼까요?</small>`,
      body: postsView(screen) + candidatesView(screen),
      foot: secondary('완료', 'pickTeam'),
    };
  const bunks = tag('crew', building.bunks, { label: 'bunks' });
  return {
    title: esc(name),
    body: [
      introView(screen),
      `<div class="line big">${amounts(makes, '+')}${amounts(building.uses, '−')}${when(building.bunks, bunks)}</div>`,
      when(posts.length, postsView(screen)),
      shortcutView(screen),
      humanoids ? infoCard(humanoids) : '',
    ].join(''),
    foot: actionsView(screen),
  };
}
