## 1.0 | URP lighting and water hotfix

- Added binary black shadow reception to opaque and transparent water materials.
- Water Vertex Lit mode now samples the Main Light shadow map per pixel instead of using an unshadowed vertex-only light value.
- Planar reflection requests are queued and submitted from LateUpdate, outside the active camera render loop.
- Added an explicit hidden reflection texture property so the renderer property block can bind the planar reflection target.
- Movement wakes now use horizontal Transform displacement, support kinematic/Transform-driven objects, and ignore vertical bobbing and root rotation.
- Added immersion hysteresis and wake spacing limits to reduce repeated splashes and jitter-driven wake lines.
- Directional water wakes now deform the surface as elongated ripples and are clipped in the water surface's local bounds.
- Expanded the URP manual with real-time shadow setup and reflection requirements.

## 1.0 | URP shadow, reflection and water-interaction hotfix

- Added URP `ShadowCaster` passes to PSX Surface, Layered Surface, Terrain, Vegetation and Lava so these materials can cast real-time shadows.
- Fixed Vertex Lit shadow reception: the direct-light term now uses the actual main-light shadow attenuation, while ambient and fake-light contributions remain independently controlled.
- Kept Binary Black Shadows as a receiver-side option; fake lights can still illuminate shadowed regions.
- Moved planar reflection render requests out of `OnWillRenderObject` and schedules them after the camera render context, following the URP render-request lifecycle.
- Added a reflection setup hint to the Liquid Volume Inspector. The reflection menu tool now adds the component and enables the water material toggle together.
- Added a dedicated, bounds-clipped PSX Water Ripple shader/material for surface rings.
- Changed movement wakes to use Rigidbody linear velocity relative to the liquid current, removed periodic idle ripples, and stretched wake rings along the travel direction.
- Disabled water-mesh vertex deformation by default to prevent jagged displacement on low-subdivision Planes. It can be enabled explicitly for dense meshes.
- Updated English and Brazilian Portuguese manuals with shadow requirements, reflection setup and water interaction notes.

## 1.0 | URP water reflection renderer hotfix

- Fixed Unity 6.5 compilation: removed access to the unavailable `UniversalAdditionalCameraData.rendererIndex` property.
- Added an optional `Reflection Renderer Index` setting. `-1` uses the URP Asset default renderer; custom renderer indices can be assigned explicitly through the public `SetRenderer(int)` API.
- Updated the English and Brazilian Portuguese manuals with the renderer selection instructions.

# Changelog / Histórico

## 1.0 | Unity 6.5 compatibility hotfix

- Fixed water reflection camera-context identifiers: Unity 6.5+ now uses `EntityId`, while earlier Unity 6 releases retain the compatible legacy path. / Corrigidos os identificadores de contexto da câmera de reflexo da água: Unity 6.5+ usa `EntityId`, enquanto versões anteriores do Unity 6 mantêm o caminho legado compatível.

## 1.0 | URP Edition

- Initial public release: retro materials, post-processing, water and liquids, lighting, weather, living environments, media and Developer Toolkit. / Primeira edição pública: materiais retrô, pós-processamento, água e líquidos, iluminação, clima, ambientes vivos, mídia e Developer Toolkit.
- Added the clustered-lighting shader variant to PSX Terrain for Forward+ and Deferred+ on URP versions that use clustered lighting. / Adicionada a variante de iluminação agrupada à PSX Terrain para Forward+ e Deferred+ nas versões da URP que usam esse sistema.
- Terrain setup defaults to Pixel Lit with a lower ambient floor for better directional-light response. / A preparação do Terrain usa Pixel Lit e um limite mínimo de iluminação menor para responder melhor à luz direcional.
- Bilingual manuals, simplified installation and public package layout. / Manuais bilíngues, instalação simplificada e organização do pacote público.

## 1.0 | Pre-publication update package

### Added
- Water movement wakes and per-surface vertex ripple displacement driven by buoyant rigidbodies.
- Optional planar water reflections with configurable resolution, layer mask, strength, distortion and Fresnel.
- Project texture downscale editor utility.
- Scene View underwater preview for dedicated underwater volumes.

### Improved
- Procedural sky night gradient, horizon glow, pixel stars and night cloud readability.
- Cloud wind steering no longer reverses the base cloud direction.
- Rain and snow defaults use gentler global wind influence and adaptive upwind spawn coverage.
- Terrain material setup now defaults to per-pixel lighting and a lower ambient floor.

### Notes
- Water wakes are a visual approximation of displaced water, not a full fluid simulation.
- Planar reflections use an additional camera and may affect performance.
- The Built-in edition remains a legacy edition; this update includes requested compatibility fixes, but URP remains the actively developed pipeline.

## 1.0 | Final pre-publication additions

### Added
- PSX Screen Effects volume: square/circular mosaic, animated wobble and a visual-only pulsing damage overlay with optional grayscale texture mask.
- PSX Rotating Object utility for configurable multi-axis rotation and smooth sinusoidal bobbing.
- Per-material binary black shadow controls on PSX Surface, Layered Surface, Terrain and Vegetation, with a configurable threshold. Fake Point Lights remain additive after the main shadow mask.
- Built-in PSX Surface, Layered Surface, Terrain and Vegetation now receive the main directional light shadow map for the binary style; additional real lights remain unsupported.
- Runtime documentation examples for triggering the visual damage overlay without imposing a health or damage system.

### Notes
- Screen effects are optional and disabled by default.
- Binary black shadows require a material that receives main-light shadows and the corresponding pipeline shadow settings.
- The rotating utility does not implement pickup logic.
