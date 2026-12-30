// What people and robots are like. It shows in how often they stop to talk, and how they stand when they do.
// `sociable` runs from 0, keeps to themselves, to 1. `talks` and `listens` are poses, `waves` says goodbye.

const PEOPLE = [
  { name: '수다스러움', sociable: 1, talks: 'explain', listens: 'nod', waves: true },
  { name: '익살꾼', sociable: 0.8, talks: 'joke', listens: 'laugh', waves: true },
  { name: '호기심 많음', sociable: 0.6, talks: 'talk', listens: 'tilt', waves: false },
  { name: '진지함', sociable: 0.4, talks: 'talk', listens: 'armsCrossed', waves: false },
  { name: '외톨이', sociable: 0.1, talks: 'talk', listens: 'armsCrossed', waves: false },
];

const ROBOTS = [
  { name: '호기심 많음', sociable: 0.8, talks: 'talk', listens: 'tilt', waves: false },
  { name: '쾌활함', sociable: 1, talks: 'explain', listens: 'nod', waves: true },
  { name: '격식 있음', sociable: 0.45, talks: 'talk', listens: 'attention', waves: false },
];

const numberOf = (id) => [...String(id)].reduce((sum, letter) => sum + letter.charCodeAt(0), 0);

/** The same person is always the same. */
export function personalityOf({ id, humanoid }) {
  const kinds = humanoid ? ROBOTS : PEOPLE;
  return kinds[numberOf(id) % kinds.length];
}
