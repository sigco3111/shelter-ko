import { sols } from '../../viewmodel/format.js';
import {
  amounts,
  each,
  esc,
  icon,
  primary,
  progressRow,
  rushButton,
  secondary,
  tabBar,
  tag,
  when,
} from '../html.js';

const price = (cost, stone) =>
  `<span class="Materials">${icon('Materials')}${cost}${when(stone, ` ${icon('Stone')}${stone}`)}</span>`;

const tileView = (pictureOf) => (tile) => {
  const classes = [tile.isTooDear && 'poor', tile.isSuggested && 'tip'].filter(Boolean).join(' ');
  return `<button data-do="${tile.go}" aria-pressed="${Boolean(tile.isSelected)}" class="${classes}" ${tile.disabled ? 'disabled' : ''}><img src="${pictureOf(tile.picture)}" alt=""><b>${esc(tile.name)}</b>${price(tile.cost, tile.stone)}${when(tile.note, `<small class="${tile.isGain ? 'gain' : ''}">${tile.note}</small>`)}${when(tile.owned, `<small class="${tile.count ? 'owned' : 'none'}">${tile.owned}</small>`)}</button>`;
};

const bunksTag = (text) => tag('bed', text, { label: 'bunks' });

function upgradeDetailsView({ id, name, text, changes, bunks, label, disabled }) {
  const change = ({ kind, from, to }) => tag(kind, `${from} → ${to}`, { kind, label: kind });
  return `<p><b>${esc(name)}.</b> ${text}</p>
    <div class="line">${each(changes, change)}${bunks ? bunksTag(`${bunks.from} → ${bunks.to}`) : ''}</div>
    <p class="sub">새것이 완성될 때까지 옛것은 계속 작동합니다.</p>
    ${primary(label, `upgrade|${id}`, disabled)}`;
}

function blueprintDetailsView(item) {
  const [what, why] = item.text;
  const staff = tag('crew', item.slots, { label: item.slots > 1 ? 'people' : 'person' });
  return `<p><b>${what}</b> ${why}</p>
    <p class="sub">${item.owned}</p>
    <div class="line">${amounts(item.makes, '+')}${amounts(item.uses, '−')}${when(item.bunks, bunksTag(item.bunks))}${when(item.slots, staff)}</div>
    ${when(item.needsQuarry, secondary('석재는 채석장에서 나옵니다', 'pickBuilding|Quarry1'))}
    ${primary(item.label, `build|${item.type}|${item.tier}|${item.kind}`, item.disabled)}`;
}

function detailsView(details) {
  if (!details) return '';
  return details.isUpgrade ? upgradeDetailsView(details) : blueprintDetailsView(details);
}

const jobRow = ({ name, solsLeft, share, rush }) =>
  progressRow(esc(name), solsLeft == null ? '대기 중' : sols(solsLeft), share, rush ? rushButton(rush) : '');

export function buildView(screen, pictureOf) {
  const { jobs, problem, upgradeCount, isUpgradeTab, groups, hasMoreLater, vehicle, upgrades } = screen;
  const drawTile = tileView(pictureOf);
  const tabs = [
    ['', '신규'],
    ['up', `업그레이드 <em>${upgradeCount}</em>`],
  ];
  const group = ({ title, tiles }) => `<h3>${title}</h3><div class="tiles">${each(tiles, drawTile)}</div>`;
  const upgradeList = `<div class="tiles">${vehicle ? drawTile(vehicle) : ''}${each(upgrades, drawTile)}</div>`;
  const newList = `${each(groups, group)}${when(hasMoreLater, '<p class="hint">마을이 자라면 더 지을 수 있습니다.</p>')}`;
  return {
    title: '건설',
    body: [
      when(jobs.length, `<div class="jobs">${each(jobs, jobRow)}</div>`),
      when(problem, `<p class="warn">${problem}</p>`),
      when(upgradeCount, tabBar('buildTab', tabs, isUpgradeTab ? 'up' : '')),
      isUpgradeTab ? upgradeList : newList,
    ].join(''),
    foot: detailsView(screen.details),
  };
}
