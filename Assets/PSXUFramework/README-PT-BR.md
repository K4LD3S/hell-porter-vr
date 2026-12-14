# 🎮 PSX Ultimate Framework 1.0 | URP Edition

![PSX Ultimate Framework](Editor/PSXInspectorBanner.png)

[English](README.md) | [Português](README-PT-BR.md)

Kit audiovisual gratuito e modular para criar jogos com estética retrô na Unity. Escolha só os recursos de que precisa. Sem player controller ou inventário: seu jogo, suas regras.

## ✨ O que vem no pacote

| Módulo | Recursos |
|---|---|
| 🎨 | Materiais retrô, vidro, Terrain, camadas e lava |
| 📺 | Pixelização, cores, dithering, mosaico, ondulação, overlay de dano, Fog, Bloom, Vignette, RGB Split, Bleach, Grain, CRT e VHS |
| 🌊 | Água, espuma, absorção, flutuação, rastros, reflexos, respingos e chuva |
| 🌿 | Vento, partículas, Boids, vegetação interativa e umidade |
| 💡 | Luzes falsas, halos, cones, sombras binárias pretas e flicker |
| ⛈️ | Céu procedural, dia/noite, neblina local e clima |
| 📼 | Filmadora, FPS visual/real e áudio retrô |
| 🛠️ | Presets JSON, downscale de texturas, utilitário de rotação de objetos, conversão, qualidade, diagnóstico e demos |

## 🚀 Comece aqui

1. Crie um projeto Universal 3D na Unity 6.5 (6000.5), com URP e Render Graph. Faça backup se já tem um projeto.
2. Feche a Unity, extraia o ZIP e copie `PSXUFramework` e `PSXUFramework.meta` para a pasta `Assets` do projeto. Preserve todos os `.meta`. O caminho final deve ser `Assets/PSXUFramework`.
3. Abra a Unity e confira o Console. Em `Tools > PSX Ultimate Framework > Welcome & Tools`, abra o Setup opcional ou configure manualmente o Universal Renderer Data ativo: adicione **PSX Retro Renderer Feature** uma única vez e atribua `Shaders/RetroScreen.shader` se necessário.
4. Para efeitos de tela, use câmera Base com Post Processing ligado. Crie um Global Volume com Profile e adicione `Add Override > PSX Ultimate Framework > 01 - Retro Screen`. Marque as caixas de override e ajuste intensidade/pixelização.
5. Para água e neblina use Depth Texture, After Opaques quando disponível, MSAA Off e Water Depth Capture ativo. Comece com Render Scale 1.
6. Em `Quality > Create Demo Scene`, gere uma cena nova, salve e abra somente ela antes de Play. As demos não reinstalam a feature. Para atualizar, basta mesclar os arquivos; não rode Setup novamente.

## 📚 Documentação

- [Manual completo em português](Documentation/MANUAL-PT-BR.md)
- [Complete English manual](Documentation/MANUAL-EN.md)
- [Changelog](CHANGELOG.md)
- [Avisos de terceiros](THIRD-PARTY-NOTICES-PT-BR.txt)

## 🧪 Compatibilidade

Unity 6.5 / URP / Render Graph, câmera Base. Built-in exige a edição Legacy separada; HDRP não suportado; XR, stacking e outras plataformas não certificados. Use MSAA desligado para água e FPS visual. Testado durante o desenvolvimento na Unity 6.5; Unity 6.0–6.4 não foram testadas oficialmente. Não é necessário instalar o pacote Post Processing separado.

## 📜 Licença

Gratuito para projetos pessoais e comerciais, créditos opcionais. Você pode modificar para uso próprio e vender jogos finais. Não redistribua nem revenda o asset, nem reivindique autoria. Código-fonte disponível sob licença própria, **não open source**. Leia [a licença](LICENSE-PT-BR.txt).

Desenvolvimento assistido por IA, com direção e testes do desenvolvedor. Projeto independente, sem afiliação com Sony, PlayStation ou Unity.

> Já possui a mesma edição em `Assets/PSXFramework`? Veja a instrução de atualização no manual antes de copiar. Não mantenha duas instalações.
