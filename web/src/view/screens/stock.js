import { sols, wholeNumber } from '../../viewmodel/format.js';
import { choices, each, esc, when } from '../html.js';

/** Always one decimal, so the column lines up. */
function ledgerNumber(value) {
  const sign = value > 0 ? '+' : value < 0 ? '−' : '';
  return `${sign}${Math.abs(value).toFixed(1)}`;
}

const ledgerRow = ({ label, note, perSol }) =>
  `<tr class="${perSol < 0 ? 'out' : 'in'}"><th>${esc(label)}${when(note, `<small>${esc(note)}</small>`)}</th><td>${ledgerNumber(perSol)}</td></tr>`;

const ledgerTable = ({ ledger, change }) =>
  `<table class="ledger"><tbody>${each(ledger, ledgerRow)}</tbody><tfoot><tr><th>매 솔</th><td class="${change < -0.05 ? 'bad' : 'good'}">${ledgerNumber(change)}</td></tr></tfoot></table>`;

function outlook({ name, solsLeft, isUrgent }) {
  if (solsLeft == null) return '';
  const text = name === 'Water' ? '사람이 죽기 시작합니다' : '없어짐';
  return `<p class="${isUrgent ? 'warn' : ''}">${text} in ${sols(solsLeft)}.</p>`;
}

export function stockView(stock) {
  const { name, about, amount, cap, ledger, isFull, ways, alongside } = stock;
  const nothing = '<p class="hint">아직 들여오는 것이 없습니다.</p>';
  return {
    title: `${name}<small>${amount} of ${wholeNumber(cap)}</small>`,
    body: `<p>${about}</p>${ledger.length ? ledgerTable(stock) : nothing}${outlook(stock)}${when(isFull, '<p class="hint">가득 참.</p>')}${choices(alongside)}<h3>더 얻기</h3>${choices(ways)}`,
  };
}
