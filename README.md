# Escherscape

Seamless portals for Unity (URP), on desktop and in VR. Link two portals and you can see and walk
through from one place to the other, which lets you build spaces that could not exist physically:
rooms that overlap, corridors longer than the building they are in, a large virtual house inside a small play area.

This is the portal system from my master's thesis,
*Overcoming Spatial Constraints: Non-Euclidean Geometry in VR for Seamless Real-World Integration*
(see [Thesis](#thesis)).

## Requirements

- Unity **6000.3.5f1** (Unity 6.3). The packages are installed automatically when the project opens:
  URP 17.3, XR Interaction Toolkit 3.3.1, OpenXR and Meta OpenXR.
- For VR: an OpenXR headset. The project is set up for Meta Quest (needs the Android Build Support module) and for desktop OpenXR.
- No headset is needed for the desktop scene.

## Quick start

1. Clone the repository and open the folder as a project in Unity Hub.
2. Open one of the two scenes in `Assets/Dev/Scenes` and press Play.

| Scene | What it is |
| --- | --- |
| `PortalPrototyping` | Desktop, first person. Move with WASD, look with the mouse, jump with Space. Left click throws a cube, so you can watch objects go through a portal. |
| `VR go brrrr` | The same room in VR. Play in the editor with an OpenXR runtime running (Quest Link, SteamVR), or build it for Quest with the `Meta Quest` build profile in `File > Build Profiles`. |

## Adding portals to a scene

1. Drag two portal prefabs from `Assets/Portals/Prefabs` into the scene:
   - `Portal` — the bare portal.
   - `Portal with frame` — a portal with a frame around it.
   - `Portal Wall` — a wall with one portal in it.
   - `Dual Portal Wall` — a wall with two portals in it.
2. Select one portal and set **Linked Portal** to the other. The link back is filled in for you.
3. Adjust the portal if needed:
   - **Free Standing** — tick it if the portal can be seen and entered from both sides. Leave it off for a portal mounted on a wall.
   - **Ignored Objects** — objects that would block the way through, typically the wall behind the portal. Their colliders are switched off while something is crossing, and they are hidden while the player is crossing.
4. Make things able to travel:
   - Any object: add `PortalTraveller`. The object needs a Collider and a Rigidbody (or a CharacterController), otherwise the portal's trigger does not notice it. A Rigidbody keeps its velocity through the portal. Tick **Enable Clone** to show the object on both sides while it is halfway through.
   - Desktop player: use `Assets/Dev/Prefabs/Player.prefab`, or add `PortalTraveller` to your own and tag it `Player`.
   - VR player: use `Assets/Dev/Prefabs/Simple XR Origin.prefab` (the XR Interaction Toolkit starter rig with `XRPortalTraveller` added), or add `XRPortalTraveller` to your own XR Origin and tag it `Player`.
5. Wrap each room in a `PortalArea`: an object with a trigger collider covering the room and the `PortalArea` component, with the room's portals anywhere below it in the hierarchy. The `Environment` object in `PortalPrototyping` is an example. The area enables its portals while the player is inside and disables them when the player leaves.

Why the area matters: a portal only shows its view and teleports while its `Portal` component is enabled, and when a traveller backs away from a portal without going through, the portal at the other end is disabled. The area switches the portals of the player's current room back on, and keeps portals in other rooms from costing rendering time.

Put objects that must not show up in the view through a portal on the `Portal Exclude` layer.
The wall prefabs use it for the wall the portal sits in.

## Using it in your own project

The easiest route is to start from this project. To move the system into another URP project, copy `Assets/Portals` and reproduce the setup it relies on:

- **Layers and tags** — user layer 7 named `Portal`, user layer 8 named `Portal Exclude`, and a tag named `PortalCamera`. The prefabs and renderer assets refer to the layers by number.
- **Renderers** — in your URP asset's renderer list:
  - index 0, your main renderer: remove the `Portal` layer from its opaque layer mask and add a Render Objects feature that draws the `Portal` layer before the opaques. `Assets/Settings/PC_Renderer.asset` is a working example (the feature is called `RenderPortals`).
  - index 1: `Assets/Portals/Rendering/Portal_Renderer.asset`. The portal cameras use this one.
- **Cameras** — the player's camera must be tagged `MainCamera`. Portal cameras add themselves to its camera stack.

## How it works

Each enabled portal gets an ID. Its surface is drawn with no colour, only writing that ID into the stencil buffer (`Portal.shader`).
Every portal also owns a camera stacked on the main camera. Before rendering, that camera is placed where the main camera would be if it stood at the linked portal.
It clears the depth buffer and redraws the scene only on the pixels carrying its ID (`RenderPortalView`), cutting away everything behind the exit portal (`PortalClip`).
No render textures are involved, so the view through a portal is drawn at full screen resolution.

Travelling works on its own: an object touching a portal is tracked, and the moment it crosses the portal plane it is moved to the linked portal with its position, rotation and velocity carried over.

## Limitations

- A portal does not show other portals inside its view (no recursion).
- At most 254 portals can be enabled at the same time. `PortalArea` keeps the number down.
- Seen through a portal, opaque objects are drawn with the `PortalClip` shader, which reads the usual URP Lit properties (base map and colour, normal map, metallic, smoothness). Materials with custom shaders will look different there.
- Travellers are not rescaled, so both portals of a pair should be the same size.
- The system follows a single main camera (`Camera.main`).

## Project layout

| Folder | Contents |
| --- | --- |
| `Assets/Portals` | The portal system: scripts, renderer feature, shaders, prefabs. |
| `Assets/Dev` | Sample scenes, player rigs, test materials, debug shaders, and the editor tooling that produced the thesis figures. |
| `Assets/Settings` | URP assets and renderers, input actions, build profile. |
| `Assets/Samples`, `Assets/TextMesh Pro` | Unity's XR Interaction Toolkit starter assets and TextMesh Pro resources. |

## Thesis

**Overcoming Spatial Constraints: Non-Euclidean Geometry in VR for Seamless Real-World Integration**<br>
Alkinoos Alyssandrakis — Master's thesis, Electrical and Computer Engineering, University of Patras

If you use this work in research, please cite the thesis.

The house environment used in the thesis study is not part of this repository, because it is built from third-party asset packs.

## License

The portal system and everything else written for this project is released under the [MIT License](LICENSE).

`Assets/Samples/XR Interaction Toolkit` and `Assets/TextMesh Pro` come from Unity packages and stay under the
[Unity Companion License](https://unity3d.com/legal/licenses/unity_companion_license).
The fonts and sprites in `Assets/TextMesh Pro` carry their own notices next to the files.
