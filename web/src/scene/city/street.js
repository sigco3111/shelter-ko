// The street of the city at dusk. You stand in it: drag to look round, tap to walk, and go in anywhere that is open.
import * as THREE from 'three';
import { clamp } from '../maths.js';
import { makeTrain } from '../map/maglev.js';
import { Crowd } from './crowd.js';
import { Eyes } from './eyes.js';
import { buildStreet, STREET } from './facades.js';
import { glowOnFloor, neon, plane, wantedBoard } from './signs.js';

const EYE = 1.66, // metres
  PACE = 2.6,
  HURRY = 7, // when a door was tapped: nobody wants to wait for that
  FIELD_OF_VIEW = 58,
  CLEAR_AIR = 6.5, // metres
  STEAM = [0.7, 0.62, 0.56],
  TRAIN = { height: 6.2, z: STREET.to - 1.7, far: 70, pause: 9, speed: 17 };
/** Past this there are stalls, trees and house fronts, and you would look right into them. */
const REACHABLE = { side: 2.1, from: STREET.from - 1.4, to: STREET.to + 8 },
  TAPPED_GROUND = STREET.half - 1;

/** Where each door is, and where you stand to go through it. */
const SPOTS = {
  market: { side: -1, along: 3.4, sign: 'MARKET', colour: '#ffae4a' },
  yard: { side: -1, along: -11, sign: 'ROBOTS', colour: '#5fd4ff' },
  bar: { side: 1, along: 1.6, sign: 'BAR', colour: '#ff5a4a' },
  wanted: { side: 1, along: 12.4 },
};
const LABELS = { market: 'Market', yard: '고물 야드', bar: 'Bar', wanted: 'Wanted' };

const planFor = ({ hasMarket, hasBar }) => [
  { kind: 'Home', side: -1, span: [STREET.from, 9], floors: 2 },
  { kind: hasMarket ? 'Market' : 'Home', side: -1, span: [9, -2.4], floors: 1, accent: 'lamp' },
  { kind: 'Home', side: -1, span: [-2.4, -6.8], floors: 3 },
  { kind: hasMarket ? 'Yard' : 'Home', side: -1, span: [-6.8, -15.4], floors: 1 },
  { kind: 'Home', side: -1, span: [-15.4, STREET.to], floors: 2 },
  { kind: 'Home', side: 1, span: [STREET.from, 6.2], floors: 3 },
  { kind: hasBar ? 'Bar' : 'Home', side: 1, span: [6.2, -3], floors: 2, accent: hasBar ? 'heat' : 'blue' },
  { kind: 'Home', side: 1, span: [-3, -13], floors: 1 },
  { kind: 'Home', side: 1, span: [-13, STREET.to], floors: 3 },
];

export class Street extends Eyes {
  /** city: { hasMarket, hasBar, hasRail, people, robots, posters }. from: the door you just came out of. */
  constructor(world, at, city, { from, ...on }) {
    super(world, at, {
      look: { yaw: -Math.PI / 2, pitch: 0.03 },
      fov: FIELD_OF_VIEW,
      limits: { pitch: [-0.7, 0.9] },
    });
    Object.assign(this, { city, on });
    this.group.add(buildStreet(planFor(city)));
    this.addFloor();
    this.group.add(new THREE.HemisphereLight('#a9b9dc', '#7d5238', 1.5));
    this.doors = this.openDoors();
    for (const door of this.doors) this.dress(door);
    if (city.hasRail) this.addTrain();
    this.crowd = new Crowd(this.group, city.people, this.robotsForSale());
    this.eye.set(0, EYE, STREET.from - 3.4);
    /** What the keys ask for: ahead and to the right. */
    this.asked = { ahead: 0, right: 0 };
    this.stride = 0;
    this.untilSteam = 0;
    this.walk = null;
    const door = this.doors.find(({ part }) => part === from);
    if (door) this.standAt(door);
    this.poseCamera(0);
  }

  // ------------------------------------------------------------ the place ---
  addFloor() {
    const wet = new THREE.MeshStandardMaterial({ color: '#2a2422', roughness: 0.32, metalness: 0.35 }),
      floor = plane(90, 100, wet),
      strip = new THREE.MeshBasicMaterial({ color: new THREE.Color(0.5, 1.5, 2.1) });
    wet.userData.isOwn = strip.userData.isOwn = true;
    floor.rotation.x = -Math.PI / 2;
    floor.position.set(0, 0, -5);
    floor.receiveShadow = true;
    this.group.add(floor);
    for (const x of [-3.15, 3.15]) {
      const line = plane(0.05, STREET.from - STREET.to, strip);
      line.rotation.x = -Math.PI / 2;
      line.position.set(x, 0.015, (STREET.from + STREET.to) / 2);
      this.group.add(line);
    }
  }

  openDoors() {
    const { hasMarket, hasBar } = this.city,
      isOpen = { market: hasMarket, yard: hasMarket, bar: hasBar, wanted: true };
    return Object.keys(SPOTS)
      .filter((part) => isOpen[part])
      .map((part) => {
        const { side, along } = SPOTS[part],
          x = side * STREET.half;
        const high = part === 'wanted' ? 3.4 : STREET.shop + 2.5;
        return {
          ...SPOTS[part],
          part,
          label: LABELS[part],
          at: { x: x * 0.93, y: part === 'wanted' ? 0.6 : 2.3, z: along },
          stand: { x: x * 0.12, z: along + 1.6 },
          box: new THREE.Box3(
            new THREE.Vector3(Math.min(x - side * 0.95, x + side * 3), 0, along - 3.6),
            new THREE.Vector3(Math.max(x - side * 0.95, x + side * 3), high, along + 3.6),
          ),
        };
      });
  }

  /** A sign over it, its light on the floor, and light in the air. */
  dress({ part, side, along, sign, colour }) {
    const x = side * STREET.half;
    if (part === 'wanted') {
      const board = wantedBoard(this.city.posters, 4.2, 2.3);
      board.position.set(x - side * 0.62, 1.95, along);
      board.rotation.y = (-side * Math.PI) / 2;
      this.group.add(board, this.pool('#ff8a3c', x - side * 1.6, along, 3.4, 5));
      return;
    }
    const front = neon(sign, colour, 1.5),
      flag = neon(sign, colour, 0.8);
    front.position.set(x - side * 0.95, STREET.shop + 1.65, along);
    front.rotation.y = (-side * Math.PI) / 2;
    front.add(this.backing(front.geometry.parameters));
    flag.add(this.backing(flag.geometry.parameters));
    // and one across the street, to be read by whoever comes along it
    flag.position.set(x - side * 1.75, STREET.shop + 0.1, along + 3.4);
    const light = new THREE.PointLight(colour, 55, 15, 1.7);
    light.position.set(x - side * 0.9, 2.9, along);
    front.updateMatrixWorld();
    flag.updateMatrixWorld();
    this.doors.find((door) => door.part === part).signs = [front, flag].map((board) =>
      new THREE.Box3().setFromObject(board),
    );
    this.group.add(front, flag, light, this.pool(colour, x - side * 1.8, along, 6, 8.5));
  }

  /** A dark plate behind the tubes, or the windows would drown them. */
  backing({ width, height }) {
    const dark = new THREE.MeshStandardMaterial({ color: '#0e1114', roughness: 0.5, metalness: 0.4 }),
      board = new THREE.Mesh(new THREE.BoxGeometry(width * 0.96, height * 0.86, 0.08), dark);
    board.geometry.userData.isOwn = dark.userData.isOwn = true;
    board.position.z = -0.06;
    return board;
  }

  pool(colour, x, z, width, depth) {
    const patch = glowOnFloor(colour, width, depth, 0.24);
    patch.position.set(x, 0.012, z);
    return patch;
  }

  robotsForSale() {
    return this.city.hasMarket
      ? this.city.robots.map((clunker, i) => ({
          clunker,
          x: -STREET.half - 0.75 - (i % 2) * 0.35,
          z: -8.7 - i * 1.35,
          turn: (i - 1) * 0.16,
        }))
      : [];
  }

  addTrain() {
    const beam = new THREE.Mesh(
        new THREE.BoxGeometry(TRAIN.far * 2, 0.5, 0.7),
        new THREE.MeshStandardMaterial({ color: '#dedbd3', roughness: 0.5 }),
      ),
      line = new THREE.Group();
    beam.geometry.userData.isOwn = beam.material.userData.isOwn = true;
    beam.position.set(0, TRAIN.height - 0.4, TRAIN.z);
    beam.castShadow = true;
    const cars = makeTrain(4);
    cars.forEach((car, i) => {
      car.position.set(0, 0, (i - 1.5) * 6.7);
      line.add(car);
    });
    line.rotation.y = Math.PI / 2;
    line.position.set(-TRAIN.far, TRAIN.height + 0.35, TRAIN.z);
    this.train = { line, way: 1, wait: 2 };
    this.group.add(beam, line);
  }

  // ------------------------------------------------------------ walking ---
  /** What listens to the keyboard speaks to these. */
  get feet() {
    return this;
  }
  ask(ahead, right) {
    this.asked = { ahead, right };
    if (ahead || right) this.walk = null;
  }
  duck() {}
  reload() {}

  standAt({ side, stand, along }) {
    this.eye.set(stand.x, EYE, stand.z);
    this.look = { yaw: Math.atan2(along - stand.z, side * STREET.half - stand.x), pitch: 0.02 };
  }

  /** Walks over to a door and goes in. */
  goTo(part) {
    const door = this.doors.find((d) => d.part === part);
    if (!door) return;
    const { stand, side, along } = door;
    this.walk = { ...stand, pace: HURRY, then: () => this.on.enter(part) };
    this.lookTo = { yaw: Math.atan2(along - stand.z, side * STREET.half - stand.x), pitch: 0.02 };
  }

  /** A tap on the picture: into a door, or over to that spot. */
  tap(screenX, screenY) {
    const { position } = this.group,
      ray = this.world.pointing.rayThrough(screenX, screenY).clone();
    ray.origin.sub(position);
    const door = this.doorAlong(ray);
    const far = -ray.origin.y / ray.direction.y,
      isGround = ray.direction.y < -0.03,
      x = ray.origin.x + ray.direction.x * far,
      z = ray.origin.z + ray.direction.z * far;
    if (door?.isSign) this.goTo(door.part);
    else if (isGround && Math.abs(x) < TAPPED_GROUND) this.walk = { x: this.across(x), z: this.within(z) };
    else if (door) this.goTo(door.part);
  }

  /** The first door on the way of a finger: { part, isSign }. Its signs hang out over the street and count too. */
  doorAlong(ray) {
    const hit = new THREE.Vector3();
    let first = null,
      least = Infinity;
    for (const { part, box, signs = [] } of this.doors)
      for (const shape of [box, ...signs]) {
        if (!ray.intersectBox(shape, hit)) continue;
        const away = hit.distanceTo(ray.origin);
        if (away >= least) continue;
        least = away;
        first = { part, isSign: shape !== box };
      }
    return first;
  }

  within = (z) => clamp(z, REACHABLE.to, REACHABLE.from);
  across = (x) => clamp(x, -REACHABLE.side, REACHABLE.side);

  move(dt) {
    const { eye, asked, walk, look } = this;
    let [dx, dz] = [
      Math.cos(look.yaw) * asked.ahead - Math.sin(look.yaw) * asked.right,
      Math.sin(look.yaw) * asked.ahead + Math.cos(look.yaw) * asked.right,
    ];
    if (walk) {
      [dx, dz] = [walk.x - eye.x, walk.z - eye.z];
      if (Math.hypot(dx, dz) < 0.12) {
        this.walk = null;
        walk.then?.();
        return;
      }
    }
    const long = Math.hypot(dx, dz);
    if (long < 0.01) return;
    const step = Math.min(long, (walk?.pace ?? PACE) * dt) / long;
    eye.x = this.across(eye.x + dx * step);
    eye.z = this.within(eye.z + dz * step);
    this.stride += dt * 8;
    eye.y = EYE + Math.sin(this.stride) * 0.02;
  }

  // ------------------------------------------------------------ every frame ---
  step(dt) {
    this.time += dt;
    this.move(dt);
    this.poseCamera(dt);
    this.crowd.step(dt, this.eye);
    if (this.train) this.stepTrain(dt);
    this.steam(dt);
    this.on.tick(this);
  }

  stepTrain(dt) {
    const { train } = this;
    train.wait -= dt;
    if (train.wait > 0) return;
    const { position } = train.line;
    position.x += train.way * TRAIN.speed * dt;
    if (Math.abs(position.x) < TRAIN.far + 20) return;
    train.way *= -1;
    train.wait = TRAIN.pause;
  }

  /** From the grates in the floor. */
  steam(dt) {
    this.untilSteam -= dt;
    if (this.untilSteam > 0) return;
    this.untilSteam = 0.22;
    const { x, y, z } = this.group.position;
    const { eye } = this;
    for (const [gx, gz] of [
      [-3.5, 10.6],
      [3.5, -5],
      [-3.4, -17],
    ]) {
      // right in front of you it would be a wall of mist
      if (Math.hypot(gx - eye.x, gz - eye.z) < CLEAR_AIR) continue;
      this.world.puffs.add(x + gx, y + 0.1, z + gz, (Math.random() - 0.3) * 0.3, 0.7, 0, {
        life: 4,
        from: 0.25,
        to: 1.4,
        a: 0.11,
        c: STEAM,
      });
    }
  }
}
