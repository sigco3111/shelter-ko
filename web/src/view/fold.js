// Putting the bars at the top and the side away, for a clear view of the base.
import { preferences } from '../data/preferences.js';
import { $ } from './html.js';

const KEY = 'folded';
let urgent = '';

const isFolded = () => preferences.read(KEY) === true;

/** While they are away the button that brings them back says what is wrong, if anything is. */
function draw() {
  const button = $('#foldbtn');
  if (!button) return;
  $('#ui').classList.toggle('folded', isFolded());
  const isAlarm = isFolded() && Boolean(urgent);
  button.textContent = isFolded() ? urgent || '보기' : '숨기기';
  button.classList.toggle('bad', isAlarm);
  button.setAttribute('aria-expanded', !isFolded());
}

export function drawFold({ bad, text }) {
  urgent = bad ? text : '';
  draw();
}

export function toggleFold() {
  preferences.write(KEY, !isFolded());
  draw();
}
