# Digitia Reality Lab — Experiment 001: Physics Laboratory

Unity 6 (6000.0+) · Universal Render Pipeline · built-in PhysX. No third-party packages.

## Open it

1. Unity Hub → **Add → Add project from disk** → select this `DigitiaRealityLab` folder → open with any Unity 6 editor.
2. Wait for the first import. The project then sets itself up automatically:
   - creates and assigns a URP pipeline asset (`Assets/DigitiaLab/Settings/`),
   - builds and saves `Assets/DigitiaLab/Scenes/Experiment001_PhysicsLab.unity`, adds it to Build Settings and opens it.
3. Press **Play**.

To rebuild the scene at any time, use **Digitia Lab → Build Experiment 001 Scene**. It overwrites the scene, so make your manual scene edits in the factory code or in a copy.

## Controls

| Action | Input |
|---|---|
| Look | hold **Right mouse** |
| Move / sprint / jump | **WASD** / **Shift** / **Space** |
| Walk ↔ fly (fly: **E/Space** up, **Q/Ctrl** down) | **Tab** |
| Select / grab (hold) / drop | **Left mouse** |
| Pull closer / push away while holding | **Mouse wheel** |
| Throw held object | **F** or **Middle mouse** |
| Pause · single step · reset | **P** · **.** · **R** |
| Slower / faster | **[** / **]** |
| Spawn cube / sphere / capsule / cylinder | **1 2 3 4** (**G** = current spawner settings) |
| Delete selected spawned object | **Delete** |
| Hide / show interface | **H** |

The left panel holds simulation controls (pause, step, reset, speed 0.05–4×, gravity presets, physics rate) and the spawner (shape, material, size). The right panel shows the inspector for the selected object (mass, size, damping, friction, bounciness, combine modes, gravity, kinematic) plus live telemetry with a graph and CSV recording.

How the physics behaves:

- **Grabbing is physical.** A critically damped spring pulls the object, with a force limit you can set in the UI. Heavy objects lag or can't be lifted, held objects still collide, and when you let go they keep their momentum, so you can flick them to throw. While the simulation is paused, a grabbed object is placed directly, so you can set up a shot one frame at a time.
- **Throw speed depends on mass:** Δv = min(launch speed, max impulse ÷ mass).
- **Reset** puts objects back in their starting positions and removes spawned ones. Parameter changes you made stay, so you can re-run the same experiment with new values.
- **Physics doesn't depend on any camera.** Bodies simulate, and telemetry samples them, every physics step whether or not a camera can see them. A test covers this.
- **CSV output** goes to `<persistentDataPath>/Telemetry/` (menu: **Digitia Lab → Show Telemetry Folder**). It writes one row per object per physics step: position, velocity, acceleration, energies, contacts and impulse.

## The laboratory

Experiment 001 contains:

- a 40 × 40 m floor with a 1 m grid and walls,
- an 18° ramp up to a launch platform holding rubber, steel, ice and foam test objects,
- stairs up to an observation deck,
- pillars and a low barrier,
- a seesaw (hinge joint),
- a pendulum released from 50°,
- a 10-block pyramid,
- a 14-piece domino line.

## Tests

**Window → General → Test Runner**

- **EditMode:** physics maths, ring buffer, presets, object factory, property changes.
- **PlayMode:** stepping, pause, speed, reset, gravity, world bounds, physics without a camera, bounciness, friction, free-fall energy conservation, impacts, wall collisions, grab/lift/force-limit/throw/paused-drag, selection, spawner, and integration tests on the full laboratory (stability, pendulum, dominoes, reset).

## Code map (`Assets/DigitiaLab/Runtime`)

| Folder | Responsibility |
|---|---|
| `Core/` | `SimulationController` (clock, pause/step/speed/gravity/reset, `BeforeStep`/`AfterStep` hooks), `LabObject` (rigid body + configurable properties + initial state), `LabObjectFactory`, `ObjectSpawner`, `MaterialPreset`, `PhysicalProperties`, `WorldBounds` |
| `Interaction/` | `GrabController`, `SelectionManager`, `LabCameraController` (walk/fly observer), `MousePointerSource`, `LabShortcuts`, `LabInput` (works with the legacy Input Manager or the Input System package) |
| `Telemetry/` | `PhysicsTelemetry` (per-step sampling), `ObjectTelemetry`, `PhysicsMath`, `TelemetryRecorder` (CSV) |
| `Visualization/` | `SelectionVisualizer` (bounds, velocity vector, trajectory, grab spring) |
| `UI/` | `LabHUD` (immediate-mode GUI; it only uses the public APIs above, so it can be replaced) |
| `Scene/` | `LabSceneFactory` (builds the whole lab from code; used by the editor menu and the tests), `LabMaterials` |
| `Integration/` | Extension points for physical-world input (below) |

### Where future sensors plug in

- **Hand tracking / tracked controllers:** implement `IPointerSource` (ray, pinch/press, release, throw) and assign it to `GrabController.pointerSource`. Selection, grabbing and throwing work unchanged. `Tests/PlayMode/LabTestUtility.cs › FakePointer` is a working example.
- **Camera pose tracking** (webcam visual odometry, AR, mocap): implement `ITrackedPoseSource` and assign it to `LabCameraController.trackedPoseSource`. The virtual camera then follows the real one.
- **Room reconstruction:** add reconstructed meshes as static `MeshCollider`s under the `Environment` root. Everything in the lab collides with them automatically.
- **Webcam / computer vision:** a new `Sensors/` module can feed detections in through `ObjectSpawner.Spawn(...)`, `LabObject` properties, or the `SimulationController` step hooks.

## Troubleshooting

- **Keyboard/mouse do nothing:** set **Project Settings → Player → Active Input Handling** to **Both**. The Console names this problem if it happens.
- **Pink materials:** run **Digitia Lab → Configure URP**, then **Digitia Lab → Build Experiment 001 Scene**.
- **Package Manager complains about the URP version:** install **Universal RP** from **Window → Package Manager**. It picks the version that matches your editor.
