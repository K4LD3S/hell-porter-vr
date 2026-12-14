# 🎮 PSX Ultimate Framework 1.0 | URP Edition

![PSX Ultimate Framework](Editor/PSXInspectorBanner.png)

[English](README.md) | [Português](README-PT-BR.md)

A free, modular audiovisual toolkit for retro-style Unity games. Pick only the features you need. No player controller or inventory: your game, your rules.

## ✨ What is inside

| Module | Features |
|---|---|
| 🎨 | Retro materials, glass, terrain, layers and lava |
| 📺 | Pixelation, color reduction, dithering, mosaic, wobble, damage overlay, fog, bloom, vignette, RGB split, bleach, grain, CRT and VHS |
| 🌊 | Water, foam, absorption, buoyancy, movement wakes, reflections, splashes and rain |
| 🌿 | Wind, particles, boids, interactive vegetation and wetness |
| 💡 | Fake lights, halos, beams, binary black shadows and flicker |
| ⛈️ | Procedural sky, day/night, local fog and weather |
| 📼 | Camcorder, visual/real FPS and retro audio |
| 🛠️ | JSON presets, texture downscaling, rotating-object utility, conversion, quality, diagnostics and demos |

## 🚀 Get started

1. Create a Universal 3D project in Unity 6.5 (6000.5), using URP and Render Graph. Back up existing projects.
2. Close Unity, extract the ZIP and copy `PSXUFramework` and `PSXUFramework.meta` into your project’s `Assets` folder. Keep all `.meta` files. The final path must be `Assets/PSXUFramework`.
3. Open Unity and check the Console. Under `Tools > PSX Ultimate Framework > Welcome & Tools`, open optional Setup or configure your active Universal Renderer Data manually: add **PSX Retro Renderer Feature** once and assign `Shaders/RetroScreen.shader` if needed.
4. For screen effects, use a Base camera with Post Processing enabled. Create a Global Volume with a Profile, then `Add Override > PSX Ultimate Framework > 01 - Retro Screen`. Enable the override checkboxes and adjust intensity/pixelation.
5. For water and fog, enable Depth Texture, After Opaques when available, disable MSAA and enable Water Depth Capture. Start with Render Scale 1.
6. Use `Quality > Create Demo Scene` to generate a new scene, save it and open it alone before Play. Demos do not reinstall the feature. For updates, merge files; do not run Setup again.

## 📚 Documentation

- [Manual completo em português](Documentation/MANUAL-PT-BR.md)
- [Complete English manual](Documentation/MANUAL-EN.md)
- [Changelog](CHANGELOG.md)
- [Third-party notices](THIRD-PARTY-NOTICES.txt)

## 🧪 Compatibility

Unity 6.5 / URP / Render Graph, Base camera. Built-in requires its separate Legacy Edition; HDRP unsupported; XR, stacking and other platforms not certified. Disable MSAA for water and visual frame hold. Tested during development in Unity 6.5; Unity 6.0–6.4 are not officially tested. No separate Post Processing package is required.

## 📜 License

Free for personal and commercial projects, optional credit. Modify for your own projects and sell finished games. Do not redistribute or resell the asset or claim authorship. Source available under a custom license, **not open source**. Read [the license](LICENSE.txt).

AI-assisted development, with developer direction and testing. Independent project, not affiliated with Sony, PlayStation or Unity.

> Already have the same edition at `Assets/PSXFramework`? Read the update instructions in the manual before copying. Do not keep two installations.
