// The work there is to do outside.

/** Jobs at each building, in its own frame: where to stand (x, z), what to face (x, z), how it looks. */
export const JOBS = {
  Generator: [
    [-1.95, 3.0, -1.95, 1, 'wipe'],
    [1.95, 3.0, 1.95, 1, 'wipe'],
    [0, 3.0, 0, 0, 'check'],
    [-4.2, 1.4, -2, 1.4, 'reach'],
  ],
  FuelPlant: [
    [2, 2.35, 2, 1.2, 'reach'],
    [-1, 2.4, -1, 0.7, 'check'],
    [2.9, -0.4, 1.9, -0.5, 'reach'],
  ],
  LifeSupport: [
    [0.1, 2.75, 0.1, 0, 'reach'],
    [-2.7, 0.4, 0, 0.4, 'check'],
    [2.7, 0.6, 0, 0.6, 'weld'],
  ],
  CommsArray: [
    [1.2, 1.5, 1.2, 0.5, 'check'],
    [0, -1.7, 0, 0, 'reach'],
  ],
  StorageDepot: [
    [-1, 2.35, -1, 0, 'check'],
    [1.2, 2.35, 1.2, 0, 'reach'],
  ],
  Workshop: [
    [1.7, 3.4, 1.7, 2.4, 'check'],
    [3, 0.5, 0, 0.5, 'reach'],
  ],
  Habitat: [
    [4.6, 1, 0, 0, 'reach'],
    [-4.6, 1, 0, 0, 'weld'],
  ],
  Greenhouse: [
    [0, 3.5, 0, 0, 'check'],
    [-3.3, 1, 0, 1, 'wipe'],
  ],
  VehicleBay: [[2.8, 0.6, 0, 0.6, 'weld']],
  Reactor: [
    [0, 3.7, 0, 2, 'check'],
    [-3.7, 0.4, -2, 0.4, 'reach'],
    [3.7, 0, 2, 0, 'weld'],
  ],
  HeatWell: [
    [-1, 2.7, -1, 1, 'check'],
    [2.9, 0.3, 1, 0.3, 'reach'],
  ],
  Shield: [
    [0, 2.8, 0, 0, 'check'],
    [-2.8, 0.3, 0, 0, 'check'],
  ],
  Laboratory: [[3.1, 0.8, 0, 0, 'reach']],
  Infirmary: [[2.8, 0, 0, 0, 'check']],
  RadiationShelter: [[3.4, 0.6, 0, 0, 'dig']],
  Barracks: [
    [2.9, 0.4, 0, 0.4, 'check'],
    [-2.9, 0.4, 0, 0.4, 'reach'],
  ],
  Turret: [[-1.9, 0, 0, 0, 'weld']],
  Barricade: [[-1.5, 0, 0, 0, 'check']],
  Watchtower: [[-1.9, 0, 0, 0, 'check']],
  Tunnels: [
    [3.1, 0.4, 0, 0.4, 'dig'],
    [-3.1, 0.6, 0, 0.6, 'check'],
  ],
  DronePad: [
    [0, 2.3, 0, 0, 'check'],
    [2.2, 0, 0, 0, 'weld'],
  ],
  Quarry: [
    [3, 1.4, 0, 0, 'dig'],
    [-3, 1, 0, 0, 'check'],
    [0, 3.2, 0, 0, 'dig'],
  ],
  RobotBay: [
    [0, 2.6, 0, 0, 'weld'],
    [3.4, 0.4, 0, 0.4, 'check'],
  ],
};

/** People posted to these do their work out of doors. */
export const OUTDOORS = new Set(['Generator', 'FuelPlant', 'LifeSupport', 'CommsArray', 'StorageDepot']);

/** What somebody is up to, in words. */
export const DOING = {
  weld: '수리 중',
  wipe: '패널 청소',
  reach: '정비',
  check: '점검',
  carry: '보급품 운반',
  dig: '채굴',
  walk: '이동',
  wave: '인사',
  point: '언덕 보기',
  watch: '경계',
  aim: '교전',
  charge: '충전',
  repair: '수리받는 중',
};
