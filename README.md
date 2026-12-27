# RX-7 rotary engine

A two-rotor 13B rotary, modelled part by part in SOLIDWORKS 2026 as a tribute to the Mazda RX-7. This is the first half of a bigger project: the car around it comes next.

**[Build it, run it and pull it apart in your browser](https://vanshsuri.tech/rotary.html)**

![One full turn of the front rotor](images/motion.gif)

28 different parts, 118 pieces.

## How it works

The rotor is a triangle with curved sides, and the housing is a pinched oval shaped so that all three tips touch the wall at every moment. That makes three chambers that grow and shrink as the rotor turns, and each one goes through intake, compression, power and exhaust. There are no valves: the rotor covers and uncovers the ports itself.

The rotor sits on a lobe that is 15 mm off the shaft's centre, so pushing on the rotor turns the shaft. A 51-tooth gear in the rotor rolls around a fixed 34-tooth gear, which makes the rotor turn once for every three turns of the shaft.

## The numbers

| | This model | Source |
|---|---|---|
| Eccentricity | 15 mm | published 13B size |
| Rotor centre to tip | 105 mm | published 13B size |
| Rotor housing width | 80 mm | published 13B size |
| Chamber displacement | 654.5 cc | calculated from the modelled curves; Mazda says 654 cc |
| Compression ratio | 9.0:1 | 13B-REW figure; the rotor recess is sized to hit it |
| Gear module | 1.7647 mm | the only size that puts 34 and 51 teeth 15 mm apart |
| Counterweights | 23.5 mm thick | calculated from the rotor and shaft masses |

## Build log

Each part was made and saved on its own first. Pictures of all 28 are in [`images/parts`](images/parts).

### 1. The rotor

| Bare rotor | Bearing and gear | Apex seals | Corner and side seals | Oil seals |
|---|---|---|---|---|
| ![](images/assembly/rotor_1.png) | ![](images/assembly/rotor_2.png) | ![](images/assembly/rotor_3.png) | ![](images/assembly/rotor_4.png) | ![](images/assembly/rotor_5.png) |

### 2. The stack, front to back

| | | |
|---|---|---|
| ![](images/assembly/step_02.png) Front side housing, fixed gear, dowels | ![](images/assembly/step_03.png) First rotor housing | ![](images/assembly/step_04.png) First rotor |
| ![](images/assembly/step_05.png) Eccentric shaft | ![](images/assembly/step_06.png) Intermediate housing | ![](images/assembly/step_07.png) Second rotor housing |
| ![](images/assembly/step_08.png) Second rotor | ![](images/assembly/step_09.png) Rear side housing | ![](images/assembly/step_10.png) Tension bolts |
| ![](images/assembly/step_11.png) Flywheel, pulley, counterweights | ![](images/assembly/step_12.png) Spark plugs | ![](images/engine_front.png) Finished |

### Problems found along the way

- **Apex seal overlap.** The seal and its corner piece overlapped by 3 mm³ because their slopes were cut at slightly different angles. The clash check caught it.
- **Counterweights too thin.** The first guess was 19.6 mm. The finished rotor turned out to need 23.5 mm.
- **Rotors keeping the wrong time.** The first gear mates turned the rotors at 4/3 of shaft speed instead of 1/3, because SOLIDWORKS measures a gear mate against the moving centre line. Tying each rotor to its fixed gear, as in the real engine, fixed it.
- **A rotor in the wrong chamber.** A flipped distance mate put the front rotor in the rear housing. The build now checks where each rotor ends up.
- **Rotor too heavy.** The first one was 7.0 kg. Bigger cooling cavities brought it to 6.2 kg, which is still more than a real one.

## Checks

- **Nothing collides.** SOLIDWORKS found no clashes at 36 shaft angles, every 10 degrees around a full turn. Results are in [`cad/motion_and_clash_sweep.csv`](cad/motion_and_clash_sweep.csv).
- **The check works.** Mistiming the rotors by 3 degrees on purpose set off 26 clashes.
- **The timing is right.** Turning the shaft in the finished assembly moves both rotors by exactly one third as much.
- **It balances.** The counterweights cancel 99.8% of the end-to-end rocking from the rotors and shaft, using the masses SOLIDWORKS measured.
- **The size is right.** The modelled curves sweep 654.5 cc per chamber, against 654 cc published.

## Files

- `cad/`: the parts, `Rotor_Assembly.SLDASM` and `00_13B_Rotary_Engine.SLDASM`. Keep them in one folder and open the engine. Drag the flywheel to turn it.
- `source/`: the C# that calculates the geometry and builds the parts through the SOLIDWORKS API. `Geometry.cs` has the maths.
- `images/`: pictures of every part and every step.
- `web/`: the browser version.

## Limits

This is a design study, not a copy of Mazda's drawings, which aren't public. Plate thickness, port shapes, bolt positions and seal details are my own, and I could not confirm the gear tooth counts beyond their 3:2 ratio. It has no turbos, manifolds, oil pump, front cover or sump, threads aren't modelled, and nothing has been stress-tested.

Not connected to Mazda. RX-7 and 13B are used here only to say what inspired it.
