// A sol goes by: the rules move on, the colony looks after itself, and the player hears what matters.
import { ORDER } from '../content/people.js';
import { sim } from '../data/sim.js';
import { showSignalFound, showHomecoming } from '../view/overlays.js';
import { choreFor, remedyFor, rushableHelp } from '../viewmodel/advice/index.js';
import { relationChanges } from '../viewmodel/changes.js';
import { tripTo } from '../viewmodel/colony.js';
import { placeById } from '../viewmodel/place.js';
import * as news from '../viewmodel/news.js';

const ENOUGH_HANDS = 4;

/** The jobs nobody should have to ask for. */
function lookAfterItself(game, commands, outpostsBefore) {
  const chore = choreFor(game.state);
  if (chore != null) commands.staff(chore, true);
  // a new mine starts with somebody in it: nobody builds one to leave it empty
  const { outposts, weather, crew } = game.state;
  const hasNewMine = outposts.some((o) => !outpostsBefore.has(o.id) && o.slots > o.staff.length && !o.silent);
  const isSafe = !weather.flare && !weather.flareIn;
  const available = crew.filter((c) => c.free && !c.infirm);
  if (hasNewMine && isSafe && available.length > ENOUGH_HANDS) commands.staff(ORDER.outpost);
}

function showInTheSky(world, { kind, text }) {
  if (/drop|meteor/.test(kind)) world.meteor();
  if (kind === 'hello' && / has landed/.test(text)) world.newcomer();
}

function report(game, events, before) {
  const { ui, world } = game;
  const alreadyTold = new Set();
  const homeFrom = sim.lastTrips().map((trip) => trip.site);
  for (const event of events) {
    if (game.state.testing && /did not fit/.test(event.text)) continue;
    const rival = game.state.rivals.find((r) => event.text.includes(r.name));
    const isFirstNews = rival && !alreadyTold.has(rival.id);
    if (rival) alreadyTold.add(rival.id);
    ui.say(event.kind, event.text, {
      go: news.linkFor(event, game.state, event.kind === 'home' ? homeFrom.shift() : null),
      fx: isFirstNews ? relationChanges(before, game.state, rival.id) : [],
      isReport: true,
      isQuiet: event.kind === 'death' || (event.kind === 'level' && game.speed > 1),
    });
    showInTheSky(world, event);
  }
}

function nextShortage({ state, ui, warnings }) {
  const stock = warnings.next(state);
  if (!stock) return null;
  warnings.markWarned(stock);
  if (stock.name !== 'Materials')
    return news.shortageAlert(stock, remedyFor(state, stock.name), rushableHelp(state, stock.name));
  ui.say('short', '자재가 거의 떨어졌습니다');
  return null;
}

/** A trip that just ended with somebody hurt. */
const tripWithInjuries = () => sim.lastTrips().find((trip) => trip.hurt.length);

const NEIGHBOUR_ALERTS = {
  absorb: news.absorbedAlert,
  turned: news.turnedAlert,
  plea: news.pleaAlert,
  bids: news.biddingAlert,
  price: news.priceAlert,
  hello: news.helloAlert,
  camp: news.campAlert,
  haul: news.haulAlert,
  sighted: news.foundAlert,
  broke: news.brokeAlert,
  kidnap: news.kidnapAlert,
  help: news.helpAlert,
  morehelp: news.moreHelpAlert,
  relief: news.reliefAlert,
  thanks: news.thanksAlert,
  treasure: news.treasureAlert,
  revolt: news.revoltAlert,
  terms: news.termsAlert,
  outpost: news.outpostAlert,
  city: news.cityAlert,
  spy: news.spyAlert,
  fail: news.spyAlert,
};
const ALERT_KINDS = Object.keys(NEIGHBOUR_ALERTS);

/** One window at a time: the most pressing thing that has something to say. The rest is in the log. */
function neighbourAlert(events, state) {
  const told = events
    .filter((e) => NEIGHBOUR_ALERTS[e.kind])
    .sort((a, b) => ALERT_KINDS.indexOf(a.kind) - ALERT_KINDS.indexOf(b.kind));
  for (const event of told) {
    const alert = NEIGHBOUR_ALERTS[event.kind](event, state);
    if (alert) return alert;
  }
  return null;
}

/** Good news that waits for a sol without anything more urgent: who moved in, and what was discovered. */
function savedNews({ state, newcomers, breakthroughs }) {
  const people = newcomers.splice(0).flatMap((id) => state.crew.filter((c) => c.id === id));
  if (people.length) return news.newcomersAlert(people);
  return breakthroughs.length ? news.breakthroughAlert(breakthroughs.shift(), state) : null;
}

/** Anything that costs a life, or soon will, stops the clock and says why. The first one wins. */
function mostImportantAlert(game, events) {
  const { state } = game;
  const find = (kind) => events.find((e) => e.kind === kind);
  const deaths = events.filter((e) => e.kind === 'death');
  const stillNeeded = find('morehelp'); // says who was killed as well
  if (stillNeeded) return news.moreHelpAlert(stillNeeded, state);
  if (deaths.length) return news.deathAlert(deaths);
  const fromNeighbour = neighbourAlert(events, state);
  if (fromNeighbour) return fromNeighbour;
  const shortage = nextShortage(game);
  if (shortage) return shortage;
  const saved = savedNews(game);
  if (saved) return saved;
  if (find('flare') && state.weather.flareIn && news.someoneIsOutside(state)) return news.flareAlert(state);
  return /listening/.test(find('contact')?.text) ? news.CONTACT_ALERT : null;
}

function showHurtTeam(game, trip, team) {
  game.ui.close();
  game.isPaused = true;
  showHomecoming(trip, team, placeById(game.state, trip.site), game.ui.queries.pictureOf);
}

/** The two great moments, once each. Answers whether there was one. */
function celebrate(game) {
  const { state, meta } = game;
  if (state.won && !meta.won) {
    meta.won = true;
    game.save();
    game.isPaused = true;
    showSignalFound();
    return true;
  }
  if (!state.settled || meta.settled) return false;
  meta.settled = true;
  game.save();
  const { title, lines } = news.settledAlert(state);
  game.stop(title, lines);
  return true;
}

function tellPlayer(game, events, before) {
  const alert = mostImportantAlert(game, events);
  const hurtTrip = tripWithInjuries();
  if (alert) game.stop(alert.title, alert.lines, alert.buttons);
  else if (hurtTrip) showHurtTeam(game, hurtTrip, tripTo(before, hurtTrip.site)?.team || []);
}

const welcomeHome = (world, { ids, way }) => world.travel(false, way, () => world.crew.returned(ids));

function passSol(game, commands) {
  const before = game.state;
  const events = sim.tick();
  game.refresh();
  const isNew = (id) => !before.science.known.includes(id);
  game.breakthroughs.push(...game.state.science.known.filter(isNew));
  const lived = new Set(before.crew.map((c) => c.id));
  const movedIn = game.state.crew.filter((c) => !c.humanoid && !lived.has(c.id));
  game.newcomers.push(...movedIn.map((c) => c.id));
  lookAfterItself(game, commands, new Set(before.outposts.map((o) => o.id)));
  report(game, events, before);
  if (before.missions.some((m) => m.hopper) && !game.state.missions.some((m) => m.hopper))
    game.world.travel(false, 'Hopper');
  for (const trip of before.trips) if (!tripTo(game.state, trip.site)) welcomeHome(game.world, trip);
  game.save();
  if (game.state.over) return;
  if (game.state.raid) {
    game.untold.push(...events);
    commands.alarm();
  } else if (!celebrate(game)) tellPlayer(game, [...game.untold.splice(0), ...events], before);
}

export const solCommands = (game, commands) => ({
  passSol: () => passSol(game, commands),
  celebrate: () => celebrate(game),
});
