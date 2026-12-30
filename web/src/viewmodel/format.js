// Numbers and lists, the way the screens say them.

export const sols = (count) => `${count}솔`;

export const capitalize = (text) => text[0].toUpperCase() + text.slice(1);

export const wholeNumber = (value) => Math.round(value).toLocaleString();

const TOO_WIDE = 1000;
/** Short enough for the top bar: 1265 is 1.2k. */
export const shortNumber = (value) =>
  value < TOO_WIDE ? wholeNumber(value) : `${Math.floor(value / 100) / 10}k`;

export const percent = (share) => `${Math.round(share * 100)}%`;

/** ['a', 'b', 'c'] becomes "a, b and c". */
export const listOf = (names) => names.join(' 그리고 ').replace(/ 그리고 (?=.* 그리고 )/g, ', ');

/** A change per sol: "+2.4", "−12" or "0". */
export function signed(value) {
  const size = Math.abs(value);
  if (size < 0.05) return '0';
  return `${value > 0 ? '+' : '−'}${size < 9.95 ? Number(size.toFixed(1)) : Math.round(size)}`;
}

/** A reason from the rules, as a label: no full stop at the end. */
export const asLabel = (sentence) => (sentence || '').replace(/\.$/, '');

/** "유토피아 평원 — 북쪽 평원" becomes "Utopia Planitia". */
export const siteName = (fullName) => fullName.split(' — ')[0];

/** In test mode stores never run out. */
const UNLIMITED = 90000;

export const shownAmount = (amount) => (amount > UNLIMITED ? '∞' : shortNumber(amount));
