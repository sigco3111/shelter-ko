// The C# simulation, running as WebAssembly. Every rule of the game lives behind this file.
let bridge;

export async function loadSim() {
  const { dotnet } = await import(/* @vite-ignore */ new URL('sim/dotnet.js', document.baseURI).href);
  const { getAssemblyExports, getConfig } = await dotnet.create();
  bridge = (await getAssemblyExports(getConfig().mainAssemblyName)).Bridge;
}

// Everyday names, the same on every screen.
const PLAIN_NAMES = {
  'Solar Array': '태양광 패널',
  'Water Reclaimer': '물 재순환기',
  'Hydroponics Bay': '온실',
  'Agricultural Dome': '정원 돔',
  'Inflatable Shelter': '주거구',
  'Habitat Ring': '큰 돔',
  'Sabatier Reactor': '연료 공장',
  'Deep Space Array': '대형 안테나',
  'Comms Array': '안테나',
  'Shielded Quarters': '벙커',
  'Storage Depot': '저장고',
  'Vehicle Bay': '차량고',
  'Pressurised Rover': '로버',
  'Suborbital Hopper': '호퍼',
  'Sentry Turret': '포탑',
  'Drone Pad': '드론 패드',
  'Sensor Mast': '센서 기둥',
  'Radar Array': '레이더',
  'Robot Bay': '로봇 격납고',
  'Fusion Reactor': '핵융합로',
  'Heat Well': '지열정',
};
const FULL_NAMES = new RegExp(Object.keys(PLAIN_NAMES).join('|'), 'g');

/** Puts everyday names in a text, and the verb that goes with them. */
const inPlainWords = (text) =>
  text
    .replace(FULL_NAMES, (name) => PLAIN_NAMES[name])
    .replace(/(Solar panels(?: II)?) has/g, '$1 have')
    .replace(/(Solar panels(?: II)?) is/g, '$1 are');

const call =
  (name) =>
  (...args) =>
    bridge[name](...args);
/** Answers a sentence for the screen. */
const say =
  (name) =>
  (...args) =>
    inPlainWords(bridge[name](...args));
/** Answers data. */
const json =
  (name) =>
  (...args) =>
    JSON.parse(inPlainWords(bridge[name](...args)));

export const sim = {
  sites: json('Sites'),
  state: json('State'),
  tick: json('Tick'),
  start: call('New'),
  save: call('Save'),
  load: call('Load'),
  // commands answer '' or the reason they were refused
  build: say('Build'),
  upgrade: say('Upgrade'),
  outpost: say('Outpost'),
  upgradeVehicle: say('UpgradeVehicle'),
  order: say('Order'),
  guardOutpost: say('GuardOutpost'),
  sendGuard: say('SendGuard'),
  callGuardHome: say('CallGuardHome'),
  buildHumanoid: say('BuildHumanoid'),
  rush: say('Rush'),
  launch: say('Launch'),
  teamWorth: json('TeamWorth'),
  planTrip: json('PlanTrip'),
  lastTrips: json('LastTrips'),
  recallTrip: say('RecallTrip'),
  sendHelp: say('SendHelp'),
  huntGang: say('HuntGang'),
  huntOdds: call('HuntOdds'),
  finishShootout: json('FinishShootout'),
  payGang: say('PayGang'),
  payGangInGold: say('PayGangInGold'),
  startManhunt: say('StartManhunt'),
  addToHunt: say('AddToHunt'),
  callHunterHome: say('CallHunterHome'),
  endManhunt: say('EndManhunt'),
  buildAt: say('BuildAt'),
  giveGun: say('GiveGun'),
  takeGun: say('TakeGun'),
  postBounty: say('PostBounty'),
  offerHome: say('OfferHome'),
  post: say('Post'),
  workAt: say('WorkAt'),
  fillEveryPlace: say('FillEveryPlace'),
  sendDiplomat: say('SendDiplomat'),
  acceptTerms: say('AcceptTerms'),
  sendNeed: say('SendNeed'),
  standDown: say('StandDown'),
  bringHome: say('BringHome'),
  askForHelp: say('AskForHelp'),
  kit: say('Kit'),
  setTesting: call('SetTesting'),
  cheat: say('Cheat'),
  forecast: (rivalId, kind, crew, building = '') => json('Forecast')(rivalId, kind, crew, building),
  sendMission: (rivalId, kind, crew, building = '') => say('SendMission')(rivalId, kind, crew, building),
  ransom: say('Ransom'),
  trade: say('Trade'),
  gift: say('Gift'),
  buyLuxury: say('BuyLuxury'),
  swapLuxury: say('SwapLuxury'),
  sendLuxury: say('SendLuxury'),
  shareDiscovery: say('ShareDiscovery'),
  sendPerson: say('SendPerson'),
  engrave: say('Engrave'),
  sellLuxury: say('SellLuxury'),
  shareWithPeople: say('ShareWithPeople'),
  makeKeepsake: say('MakeKeepsake'),
  propose: say('Propose'),
  letThemJoin: say('LetThemJoin'),
  bid: say('Bid'),
  askToSell: say('AskToSell'),
  buy: say('Buy'),
  inviteColony: say('InviteColony'),
  declareWar: say('DeclareWar'),
  foundCity: say('FoundCity'),
  buildInCity: say('BuildInCity'),
  buyInCity: say('BuyInCity'),
  sellInCity: say('SellInCity'),
  sellLoad: say('SellLoad'),
  hireInCity: say('HireInCity'),
  buyRumour: say('BuyRumour'),
  buyClunker: say('BuyClunker'),
  fixClunker: say('FixClunker'),
  breakUpClunker: say('BreakUpClunker'),
  sitDown: say('SitDown'),
  dealCards: say('DealCards'),
  playCards: say('PlayCards'),
  table: json('Table'),
  sendDrone: say('SendDrone'),
  prisoner: say('Prisoner'),
  takeOff: say('TakeOff'),
  below: json('Below'),
  fly: json('Fly'),
  strike: json('Strike'),
  tag: call('Tag'),
  land: call('Land'),
  raidBegin: json('RaidBegin'),
  raidJoin: call('RaidJoin'),
  raidStep: json('RaidStep'),
  raidEnd: json('RaidEnd'),
};
