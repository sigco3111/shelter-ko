// The diary of the colony: what happened, and what it changed.

const MOST_ENTRIES = 160;
/** Not worth a number on the button: it is simply there when somebody looks. */
const ROUTINE = /^(level|note|season|bandits)$|broke down and|broken down|running again/;
const BROKEN = '이(가) 고장 났습니다';
const MENDED = '이(가) 다시 돌아갑니다';

export class Journal {
  constructor(entries = []) {
    this.entries = entries;
    /** Written since the diary was last opened. */
    this.unreadCount = 0;
    /** Those of them worth a number on the button. */
    this.newsCount = 0;
    /** How many were new when it was opened. */
    this.newCount = 0;
  }

  add(entry) {
    if (this.#isMendedAlready(entry)) return;
    this.entries.unshift({ ...entry, fx: entry.fx?.length ? entry.fx : undefined });
    this.entries.length = Math.min(this.entries.length, MOST_ENTRIES);
    this.unreadCount += 1;
    if (!ROUTINE.test(entry.kind) && !ROUTINE.test(entry.text)) this.newsCount += 1;
  }

  /** Broken and mended on one sol is one line, not two. */
  #isMendedAlready({ sol, text }) {
    if (!text.endsWith(MENDED)) return false;
    const name = text.slice(0, -MENDED.length);
    const broken = this.entries.find((other) => other.sol === sol && other.text === name + BROKEN);
    if (broken) Object.assign(broken, { kind: 'good', text: `${name} broke down and was mended` });
    return Boolean(broken);
  }

  markRead() {
    this.newCount = this.unreadCount;
    this.unreadCount = 0;
    this.newsCount = 0;
  }
}
