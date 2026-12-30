# Shelter

Build a colony on Mars.

**[Playable here](https://ronaldrpruitt.github.io/shelter/)**

![The colony](docs/images/colony.jpg)

You land on Mars with seven people and one robot. The radio is dead and Earth thinks the mission is over.

First you need water, food and power. Then you fix the antenna and let Earth know you made it. After that the colony is yours to grow: build more robots, mine the hills, send the drone out, and work out what to do about the other settlements on the map, anywhere from three to eight of them. Some of them like you. Some don't. And then there are the outlaws, who don't like anybody.

There is also something at the far edge of the map that has been calling since before you landed. Go and find out what it is.

## What it looks like

| | |
|---|---|
| ![The map, with the city's menu open](docs/images/map.jpg) | ![Flying the drone towards another colony](docs/images/drone.jpg) |
| The land around you, and the city you founded | Flying the drone out to a neighbour |
| ![A shootout with outlaws](docs/images/shootout.jpg) | ![Blackjack against a robot dealer](docs/images/cards.jpg) |
| An outlaw camp, through your own eyes | The card table in the city |
| ![A person's card](docs/images/person.jpg) | |
| Tap anyone to see what they can do | |

There is a longer [playbook](docs/playbook/README.md) if you want the details.

## Running it yourself

You need [Node 22](https://nodejs.org) and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
cd web
npm install
npm run sim
npm run dev
```

`npm run sim` compiles the game rules for the browser. You only need it again when the rules change.

To run the tests:

```bash
dotnet test sim/Shelter.Logic.Tests
```

## What's in here

| Folder | What it is |
|---|---|
| `sim/Shelter.Logic` | The rules of the game, in C#. No graphics, so thousands of games can be tested in a minute |
| `sim/Shelter.Web` | The thin layer that lets the browser talk to the rules |
| `web/src/scene` | The 3D world, in three.js |
| `web/src/viewmodel` | Works out what each screen should say |
| `web/src/view` | Draws those screens |
| `web/src/app` | Connects taps to the rules |
| `art` | Python scripts that make the 3D models (in Blender), the ground textures and the maps |

## How it was made

Shelter started as a Unity project in September 2026, built together with Claude Opus 5. It has since moved to the browser, and the newer work was done with Claude Opus 5.6. The plan, the wrong turns and the reasons behind most decisions are in [GAME-PLAN.md](GAME-PLAN.md).

The 3D models, ground textures and maps were all made for this game. The font is [Saira Semi Condensed](https://fonts.google.com/specimen/Saira+Semi+Condensed).
