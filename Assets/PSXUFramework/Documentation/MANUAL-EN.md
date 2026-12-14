# 📘 PSX Ultimate Framework 1.0 | URP Edition | Complete user guide

English labels match the Unity interface. All tool paths begin at `Tools > PSX Ultimate Framework` unless otherwise noted. You do not need every module: pick the ones your game needs.

## 1. Installation and first steps

1. Create a Universal 3D project in Unity 6.5 (6000.5), using URP and Render Graph. Back up existing projects.
2. Close Unity, extract the ZIP, and copy `PSXUFramework` and `PSXUFramework.meta` into your project’s `Assets` folder. The final path must be `Assets/PSXUFramework`. Keep all `.meta` files. Do not rename the folder or install both editions together.
3. Open Unity and check the Console. Under `Tools > PSX Ultimate Framework > Welcome & Tools`, open optional Setup or configure your active Universal Renderer Data manually: add **PSX Retro Renderer Feature** once and assign `Shaders/RetroScreen.shader` if needed.
4. For screen effects, use a Base camera with Post Processing enabled. Create a Global Volume with a Profile, then `Add Override > PSX Ultimate Framework > 01 - Retro Screen`. Enable the override checkboxes and adjust intensity/pixelation.
5. For water and fog, enable Depth Texture, After Opaques when available, disable MSAA and enable Water Depth Capture. Start with Render Scale 1.
6. Use `Quality > Create Demo Scene` to generate a new scene, save it and open it alone before Play. Demos do not reinstall the feature. For updates, merge files; do not run Setup again.

> **Updating an older installation?** Back up your project. If `Assets/PSXFramework` exists, move/rename it to `PSXUFramework` in Unity’s Project window (preserving the folder GUID), close Unity, then merge files from the same edition. Never keep both folders. Do not rerun Setup if already configured. Remove only the old test and publishing documents supplied with the framework if they remain in Documentation; keep your own files.

## 2. Basic materials and screen effects

Under `Create Material`, choose Retro Surface or Vegetation and assign it to a MeshRenderer. Base Texture/Color set appearance; Point Sampling keeps pixels sharp; Vertex Snapping moves vertices onto a grid; Affine Distortion approximates old texture interpolation. Lighting Mode selects Unlit, Vertex Lit, Pixel Lit or Flat Lit. Use Alpha Clipping for cutouts and Face Culling for visible faces. Subdivide meshes when deformation needs more vertices.

| Override | Purpose |
|---|---|
| Retro Screen | Resolution or scale pixelation, fractional color quantization and dithering. |
| Distance Fog | Distance, height, noise and local fog. |
| Retro Bloom | Stylized glow, Full/Economy. |
| Vignette | Darkens screen edges. |
| RGB Split | Separates channels: Classic, Red Cyan and Magenta Green. |
| Bleach Bypass | Contrast and desaturation. |
| Film Grain | Film noise, including fine finishing grain. |
| CRT | Simulates a tube display. |
| VHS | Simulates tape signal and analog distortion. |

Create ready-made profiles in Create Profile: Authentic PSX, Modern Retro, Low Color, Analog Horror, CRT Arcade, Silent Fog, Clean VHS and Soft Film. Adjust overrides independently; each effect is optional. The camera Volume Mask must include the Volume layer.

## 3. Water and lava

Create Opaque Water or Transparent Water on a horizontal Plane. Wave Height, Frequency and Speed define waves; use a subdivided mesh. Ripple Intensity adds small variations; Crest Intensity controls wave foam; Contact Intensity/Width/Softness/Breakup control object outlines. Depth Range and Absorption Strength/Density control depth color and absorption. Surface Opacity controls transparency. Rain Ripples responds to global rain or Local Rain Preview without real droplet collisions. Lava has flow, crust, glow and waves, without automatic damage.

Foam test: place an opaque cube through water, temporarily disable Fog and other effects, set Contact Intensity 1, Width .45, Softness .25, Breakup 0, Crest 0. Use red Foam Color. Water Preview: Capture green = geometry detected, cyan = no geometry, magenta = unavailable capture. Contact shows the mask; Depth and Absorption show other stages. Check Water Depth Capture and MSAA Off. Return to Normal for final appearance.

Limits: screen-space depth, no physical refraction or reflections; other transparent objects may not provide depth. Fog uses the depth of the composited water surface.

## 4. Liquid physics

1. Remove the solid surface collider; create a separate floor below. In Water, use Add Liquid Volume to Selected Surface, Depth 4 and Density 1 (lava 2.5).
2. Create cubes with a Collider and non-kinematic Rigidbody for buoyancy; use Add Buoyancy to Selected Objects. Body Density .5 floats and 1.6 sinks in water. Immersion Band and sample points tune stability; Current moves bodies and Drag resists motion. Kinematic bodies can still emit visual wakes when moved, but they do not receive buoyancy forces.
3. On water, Add Ripples and Splashes; on the body, enable Emit Effects. Set speed thresholds, interval and radius. On the camera, Add Underwater View to Selected Camera for tint and vignette when submerged. Use separate Volume masks for multiple cameras.
4. Create Liquid Physics Demo Scene provides an example. Waves are sampled approximately; horizontal liquids only, no full fluid simulation or gameplay rules.

## 5. Particles and wind

In Environment, create Rain, Snow, Ash, Dust or Leaves. Atmospheric Emitter uses a dedicated Particle System; Follow Main Camera or Follow Target sets coverage, Intensity/Particles Per Second/Max Particles/Lifetime control density and Fall Speed, Turbulence, Wind Influence tune motion. Apply selected preset resets settings. Use Shape and an optional texture for variation.

Create Global Wind controls XZ Direction, Strength, Gust Strength/Frequency and Priority. On Vegetation, Global Wind Influence 1 and local Wind Strength 0 isolate global wind. Set local root Y=0 and a suitable Bend Height. Rain does not detect roofs and snow does not accumulate; transparent particles may conflict with depth fog. Use Create Environment Demo Scene to test.

## 6. Retro lighting

In Lighting, use Presets > Warm Street Lamp, Cold Street Lamp or Flickering Fluorescent. Light Beam is a hollow transparent cone; Halo is camera-facing glow; Ground Light projects a flat patch onto a collider. Fake Point Light adds artificial lighting to compatible materials: Fake Light Influence 1 and a Lighting Mode other than Unlit. Up to eight global lights by priority. Fake lights do not calculate occlusion.

Select an object and use Add Blob Shadow to Selected Objects; the floor needs a Collider, and the shadow follows height and ground normal. Add Flicker to Selected Light controls PSX or Unity lights (Smooth, Fluorescent, Pulse, Broken). Set color, intensity and range; reduce the Directional Light for comparison. Create Lighting Demo Scene combines the effects. Flat projections are not decals or physical volumetric lighting.

## 7. Advanced materials and Terrain

Layered Surface combines a base and two Overlay layers, with texture, tint, tiling, offset, strength and Multiply/Color Blend/Add. RGB mask: red for layer 1, green for 2. Dirty Surface and Wet Surface are presets. Local Wetness/Global Wetness Influence control stylized darkening and highlights; Materials > Create Global Wetness gives shared control.

Retro Glass/Frosted Glass: adjust Face Opacity, Edge Opacity/Sharpness, Dirt Strength and Procedural Frost; test a Quad in front of an opaque object. No real refraction or blur. PSX Terrain: create Terrain and up to four Terrain Layers, select it and use Materials > Prepare Selected Terrain. Draw Instanced is disabled; native distant basemap fallback, no normal maps or dedicated ShadowCaster/Meta passes. Native Terrain/Lit remains an option. Create Advanced Materials Demo Scene for comparison.

**Terrain lighting check:** In the Terrain material asset, set Lighting Mode to Pixel Lit for diagnosis, Environment Light Influence to 1, and Minimum Ambient to 0 temporarily. Disable Draw Instanced and keep Base Map Distance above the test distance. In Play Mode, assign a Realtime Directional Light to PSX Sky Time, enable Drive Sun Light, and compare Hour 12 and 0 with Environment Influence and Lit Material Influence enabled. Changing the sky material Hour alone does not drive lighting; PSX Sky Time runs in Play Mode. In Scene view, enable scene lighting. If the issue persists, compare the active renderer Forward and Forward+ paths and test native Terrain/Lit with the same light. The URP Terrain shader includes the clustered-lighting variant required by Forward+ and Deferred+ on URP versions that use clustered lighting; runtime validation is still required.

## 8. Boids and living vegetation

In Living Environment, Create Fish School, Bird Flock or Insect Swarm. Agent Prefab replaces the model; use a visual prefab without gameplay or dynamic Rigidbody. Count, Area Size, Speed, Neighbor Radius, Separation, Alignment, Cohesion, Boundary Strength, Wander, Simulation Hz control flocking. Rebuild flock applies population/model changes in Play. No obstacle avoidance; default procedural models are not animated.

Add Vegetation Interactor to Selected Objects creates a visual deformation point; set Radius and Strength. On the material, set Interaction Influence 1, a suitable Bend Height and a subdivided mesh. Up to eight interactors by priority; colliders do not deform. Rain Influence, Local Wetness, Global Wetness Influence, Wet Darkening, Wet Highlight and Rain Flutter tune rain response. On water, Global Rain Influence 1 and Local Rain Preview 0 receive procedural rain rings. Create Living Environment Demo Scene tests modules together.

## 9. Fog and sky

In Distance Fog, set Intensity 1, Start 3, End 25, Sky Fog 1 and Horizon Match 1. Ground edges must lie beyond End. Ground Fog Density .35, Top 1.5, Thickness 2 produce ground fog; Noise Strength/Scale/Speed animate it; Exponential Blend/Density shape falloff. Enable overrides. To isolate a zone, use Atmosphere and Sky > Create Local Fog Zone, Radius 3, Density .8, red color and Local Fog Influence 1; the sphere is a gizmo, not a mesh. Up to eight zones per camera.

Create Day/Sunset/Night Sky Material and assign in Lighting > Environment > Skybox Material; set camera background to Skybox. Time of Day, Azimuth, exposure, colors and Retro Finish shape sky; Sun/Moon/Stars control discs, phases and stars. Cloud Shape offers Cumulus, Stratus, Cirrus and Pixel Blocks; Coverage, Scale, Stretch, Rotation, Seed, Detail, Edge Softness, Horizon Fade and speed refine them. For horizon diagnosis, reduce Cloud Minimum Elevation, increase Horizon Fade, disable Sky Angular Grid/Color Steps. Create Atmosphere Demo Scene includes examples. Clouds are not physical volumes.

## 10. Day/night and weather

Create Sky Time Controller: assign Sky Material, set Hour 12/0 to compare day/night, Animate Time and Day Length Seconds for a cycle. Drive Sun Light controls an optional Directional Light; Environment Influence, Lit Material Influence and Fog Color Influence affect PSX materials and water; per-material Environment Light Influence opts out. Drive Unity Ambient is optional for native materials. No baked GI recalculation.

Weather > Create or Connect Weather Manager binds/creates Rain, Snow, Wind, Wetness and Lightning. Presets Clear, Overcast, Rain, Storm, Snow, Custom; Transition Seconds smooths changes; Auto Cycle defines a sequence. Drive Sky and Material Lighting Influence darken the scene; Drive Fog is opt-in on existing scenes (separate Volume). Lightning adjusts distance, width, segments, interval and flash; Test lightning / thunder in Play. Use your own sounds or procedural thunder; disable flashes for accessibility. Global weather, no roofs or snow accumulation. Create Dynamic Weather Demo Scene to test.

## 11. Camcorder, FPS and audio

Retro Media > Create Camcorder Overlay creates a Canvas in the Editor. Text Backend Auto/TMP/Legacy Text, optional fonts, color, size, margins, Recording/Playback/Security/Custom, REC dot, battery, real/fictional clock, tape counter and guides. For TMP, install the package, create a TMP Font Asset from your font and assign it; Build / Rebuild Camcorder Canvas applies changes. Home Video is optional: obtain it separately from an authorized source, import it into Unity and assign it in the Inspector (or create a TMP Font Asset). No font binaries included. Canvas does not block clicks; overlay does not record video or automatically receive VHS distortion.

Add Visual Framerate to Selected Camera: Base, Post Processing, MSAA Off, FPS 15. Holds the image, not a GPU saving; UI and simulation continue. XR, stacking and dynamic resolution are not certified. Create Application Framerate Controller limits actual FPS; optional Override VSync, no fixedDeltaTime changes.

Add Retro Audio to Selected Source or Listener: Clean, PSX, EightBit, Radio, Tape, Underwater, Custom presets. Apply selected preset sets values; Mix 0 bypasses; Bit Depth/Sample Rate degrade signal, High/Low Pass filter, Drive saturates, Noise follows signal, Output Gain adjusts output. Start at Noise 0; avoid unintended filter stacking. Underwater is manual; not exact PS1 hardware emulation. Create Retro Media Demo Scene tests all three modules.

## 12. Developer Toolkit

Open Tools > PSX Ultimate Framework > Developer Toolkit in Edit Mode.

| Tab | How to use |
|---|---|
| Presets | Select material/component/profile; Use selected asset / component; Save custom preset in project or Export settings JSON. Apply saved preset or Import and apply JSON restores values to a compatible target. Create new material / profile makes a new asset; Duplicate full asset preserves local references. |
| Materials | Select opaque URP Lit/Simple Lit/Unlit; Convert to PSX Surface copies creates copies without reassigning. Batch retro geometry edits compatible PSX material properties; Undo restores values. |
| Quality | Select Volume Profile; Full 17 Bloom samples, Economy 9, Minimal disables Bloom; creates a copy. Does not change URP Asset, resolution or VSync. |
| Diagnostics | Scan loaded scenes and active pipeline; Copy report/Save report; Run preset smoke test checks value and override round-tripping. |

JSON does not store textures, object references, lists, scripts, keywords or render queues. Existing profiles update only existing effects. Not a full backup. Conversion does not reproduce full PBR, normal maps, emission or transparent materials. Reports may contain local names; review before sharing.

## 13. Troubleshooting, integration and performance

| Symptom | Check |
|---|---|
| Pink material | Console, active URP and shader; Quality > Reimport PSX Shaders. |
| Missing screen effect | Renderer Feature, Screen Shader, Base camera/Post Processing, Volume Mask/weight/overrides. |
| Missing foam | Capture/Contact, Depth Texture, After Opaques, MSAA Off, opaque geometry and Frame Debugger. |
| Fog horizon seam | Intensity/Sky Fog/Horizon Match 1, End before edge, disable noise initially. |
| Objects do not darken | Sky Time and Environment Influence, material Environment Light Influence, Drive Sun Light/Ambient if needed. |
| Missing camcorder | Canvas and backend/font asset, Rebuild in Edit Mode. |
| Noisy audio | Noise 0, Mix 0 for comparison, stacked filters, Drive/Gain. |

Use only needed modules; disable Water Depth Capture on renderers that do not need depth-based water. Limit particles and boids, use Economy Bloom and measure GPU/CPU/Memory in Profiler. Global limits are cost controls, not FPS guarantees. Run Editor Validation, Preset Smoke Test and a standalone build. XR, HDRP, stacking and other platforms are not certified. For Built-in, download the separate edition. This is an audiovisual toolkit, not player, inventory or crafting gameplay.

C# integration: namespace `EB.PSXFramework`; Editor `EB.PSXFramework.Editor`. Keep GUIDs and fields; scripts importing the former namespace must update using directives. See Inspector tooltips. The framework was tested by the developer in Unity 6.5; validate import and builds in your own project.

## License

See [License](../LICENSE.txt) and [third-party notices](../THIRD-PARTY-NOTICES.txt). Free personal/commercial use, optional credit, no redistribution of the asset.

## Water movement wakes and planar reflections

- Select the water surface with `PSX Liquid Volume`, then choose **Tools > PSX Ultimate Framework > Water > Add Planar Reflections to Selected Water**. The tool adds `PSX Water Reflection` to the same GameObject as the Renderer and enables **Enable Reflections** on compatible PSX Water materials. Enabling the material toggle alone does not create the reflection camera.
- Adjust Reflection Strength, Distortion and Fresnel Power in the material. Start with resolution 256 or 512. Exclude the Water layer from Reflection Mask if your scene uses a dedicated water layer.
- In the `PSX Water Reflection` component, leave **Reflection Renderer Index** at `-1` to use the URP Asset default renderer. If the main camera uses a custom renderer, enter its matching index from the URP Asset Renderer List.
- The surface queues an update when it becomes visible; the reflection camera is submitted in `LateUpdate`, outside the active render loop. The texture is refreshed for the next frame. Main-camera fog is applied over the water and reflection. Planar reflections use an additional camera and have a performance cost.
- Add `PSX Liquid Effects` to the water surface (Tools > PSX Ultimate Framework > Water > Add Ripples and Splashes) and `PSX Buoyant Body` to objects with a Rigidbody. Wakes use horizontal object displacement, so they also work with kinematic bodies and Transform-driven motion. Vertical bobbing and rotation around the object origin do not create continuous wakes. Waves are elongated along the travel direction and clipped to the surface-local bounds.
- The separate ripple mesh works on a regular Plane. **Deform Surface Vertices** is off by default to avoid spiky deformation on low-subdivision meshes. Enable it only on dense meshes; it is a visual approximation, not a full fluid simulation. Water Opaque and Transparent also include **Binary Black Shadows**, which thresholds real Directional Light shadow attenuation.

## Texture Downscale tool

Select one or more textures in the Project window, then choose **Tools > PSX Ultimate Framework > Texture Tools > Downscale Selected Textures**. Set the maximum imported size and apply. The source image files are not overwritten; Unity changes the importer settings. Existing platform overrides can optionally be lowered too.

## Scene View underwater preview

Enable **Preview In Scene View** on `PSX Underwater View`, then move the Scene View camera below the liquid surface. The dedicated underwater volume weight updates in edit mode. In URP, make sure Scene View post-processing is enabled. In Built-in, the package adds a temporary Scene View camera effect only while a preview volume is active.

## Sky and weather update

The procedural sky now has a smoother night gradient, a subtle horizon glow, larger layered pixel stars and a brighter night-cloud palette. Global wind steers clouds without reversing their base travel direction. Rain and snow presets use gentler wind influence and automatically expand/shift their spawn volume upwind to keep the camera coverage more even.
## Final screen effects, item motion and binary shadows

### PSX Screen Effects

Add `Add Override > PSX Ultimate Framework > 03 - Post Processing > Screen Effects` to the Global Volume Profile. Enable overrides individually:

- **Mosaic Intensity:** pixelates the image into tiles. `Mosaic Shape = Square` creates square blocks; `Circular` creates round dots. `Cell Size` controls tile size and `Gap` controls the spacing between circles.
- **Wobble Intensity:** distorts the image with animated waves for a dizzy/drunken look. `Speed` controls animation speed and `Frequency` controls the number of waves.
- **Damage Intensity:** applies a red, pixelated damage mask. `Loop` makes it pulse continuously; `Pulse Speed` controls the rate. If `Damage Texture` is empty, the built-in pixelated pattern is used. A grayscale texture can replace or blend with that pattern; white areas receive more damage tint. Enable the texture override when assigning one.

These effects are visual only: they do not implement health, damage, healing or gameplay. Trigger them from your own code by keeping the override in the Profile and changing the component parameters:

```csharp
using UnityEngine;
using UnityEngine.Rendering;
using EB.PSXFramework;

public class ExampleDamageFeedback : MonoBehaviour
{
    public Volume targetVolume;

    public void ShowDamage()
    {
        if (targetVolume == null || targetVolume.profile == null) return;
        if (targetVolume.profile.TryGet<PSXScreenEffectsVolume>(out var fx))
        {
            fx.damageIntensity.overrideState = true;
            fx.damageIntensity.value = 1f;
            fx.damageLoop.overrideState = true;
            fx.damageLoop.value = false;
        }
    }
}
```

Set `damageLoop.value = true` for a continuous pulse. For a custom one-shot animation, keep Loop disabled and animate `damageIntensity.value` in your own code. `Volume.profile` is the Profile instance used by the camera; avoid changing `sharedProfile` if you do not want to modify the shared asset.

### PSX Rotating Object

Add `PSX Rotating Object` from `Add Component > PSX Ultimate Framework > Utilities > Rotating Object` to an item you want to highlight or present as collectible. `Rotation Degrees Per Second` controls rotation on X/Y/Z (set an axis to zero to disable it). `Bob` enables smooth vertical motion; `Bob Axis`, `Bob Amplitude` and `Bob Frequency` define direction, distance and cycles per second. Animation is calculated from the initial position and rotation, so it does not accumulate transform drift. This component does not implement pickup or interaction logic.

### Binary black shadows

The **PSX Surface**, **Layered Surface**, **Terrain**, **Vegetation** and **Lava** shaders include a `ShadowCaster` pass, allowing them to cast real shadows into URP's shadow map. On the first four materials, enable `Binary Black Shadows` in Lighting to turn received shadows into a fully black mask. `Shadow Threshold` sets the boundary between lit and shadowed. The water shaders also expose this control for shadows they receive.

For real shadows, check all of the following:
- In the active URP Asset, open **Lighting > Main Light**, select **Pixel Lighting**, and enable **Cast Shadows**. URP strips shader variants when Main Light shadow support is disabled.
- On the Directional Light, use **Mode = Realtime** or **Mixed**, **Shadows = Hard** or **Soft**, and **Strength = 1**. Baked-only lights do not produce real-time shadows.
- Keep **Cast Shadows = On** and **Receive Shadows = On** on Mesh Renderers.
- Use `Vertex Lit`, `Pixel Lit` or `Flat Lit`; `Unlit` ignores lighting and shadows.
- For a day/night cycle with dynamic shadows, prefer **Light Mode = Realtime**. Baked lights and static parts of Mixed lights depend on the lightmap; their baked shadows do not update when the sun moves.

Fake Point Lights are added after the main shadow mask and can still illuminate a shadowed area. `Binary Black Shadows` changes shadow reception; the `ShadowCaster` pass lets the object cast its own shadow. These are two separate steps.
