# 📘 PSX Ultimate Framework 1.0 | URP Edition | Manual completo

Os nomes em inglês correspondem à interface da Unity. Todos os caminhos de menu começam em `Tools > PSX Ultimate Framework`, salvo indicação contrária. Não precisa ativar tudo: escolha os módulos do seu jogo.

## 1. Instalação e primeiros passos

1. Crie um projeto Universal 3D na Unity 6.5 (6000.5), com URP e Render Graph. Faça backup se já tem um projeto.
2. Feche a Unity, extraia o ZIP e copie `PSXUFramework` e `PSXUFramework.meta` para a pasta `Assets` do projeto. O caminho final deve ser `Assets/PSXUFramework`. Preserve todos os `.meta`. Não renomeie a pasta nem instale as duas edições juntas.
3. Abra a Unity e confira o Console. Em `Tools > PSX Ultimate Framework > Welcome & Tools`, abra o Setup opcional ou configure manualmente o Universal Renderer Data ativo: adicione **PSX Retro Renderer Feature** uma única vez e atribua `Shaders/RetroScreen.shader` se necessário.
4. Para efeitos de tela, use câmera Base com Post Processing ligado. Crie um Global Volume com Profile e adicione `Add Override > PSX Ultimate Framework > 01 - Retro Screen`. Marque as caixas de override e ajuste intensidade/pixelização.
5. Para água e neblina use Depth Texture, After Opaques quando disponível, MSAA Off e Water Depth Capture ativo. Comece com Render Scale 1.
6. Em `Quality > Create Demo Scene`, gere uma cena nova, salve e abra somente ela antes de Play. As demos não reinstalam a feature. Para atualizar, basta mesclar os arquivos; não rode Setup novamente.

> **Atualizando uma instalação antiga?** Faça backup. Se já existir `Assets/PSXFramework`, mova/renomeie essa pasta para `PSXUFramework` pela janela Project da Unity (preserva o GUID da pasta), feche a Unity e então mescle os arquivos da mesma edição. Nunca deixe as duas pastas no projeto. Não execute Setup novamente se já estiver configurado. Remova apenas os antigos documentos de teste e publicação fornecidos pelo framework, caso ainda estejam na pasta Documentation; mantenha seus próprios arquivos.

## 2. Materiais básicos e efeitos de tela

Em `Create Material`, escolha Retro Surface ou Vegetation e aplique a um MeshRenderer. Base Texture/Color definem a aparência; Point Sampling deixa pixels nítidos; Vertex Snapping movimenta os vértices em uma grade; Affine Distortion aproxima a interpolação de textura antiga. Lighting Mode alterna Unlit, Vertex Lit, Pixel Lit e Flat Lit. Ajuste Alpha Clipping para recortes e Face Culling para faces visíveis. Use malhas subdivididas quando precisar de deformações.

| Override | Para que serve |
|---|---|
| Retro Screen | Pixelização por resolução ou escala, quantização de cores inclusive fracionária e dithering. |
| Screen Effects | Mosaico quadrado/circular, ondulação animada e overlay de dano pulsante. |
| Distance Fog | Neblina por distância, altura, ruído e zonas locais. |
| Retro Bloom | Brilho estilizado, Full/Economy. |
| Vignette | Escurece bordas da imagem. |
| RGB Split | Separa canais; modos Classic, Red Cyan e Magenta Green. |
| Bleach Bypass | Contraste e dessaturação. |
| Film Grain | Grão de filme, incluindo acabamento fino. |
| CRT | Simula monitor de tubo. |
| VHS | Simula sinal de fita e distorções analógicas. |

Crie perfis prontos pelo menu Create Profile: Authentic PSX, Modern Retro, Low Color, Analog Horror, CRT Arcade, Silent Fog, Clean VHS e Soft Film. Ajuste overrides individualmente; cada efeito é opcional. O Volume Mask da câmera precisa incluir a camada do Volume.

## 3. Água e lava

Crie Opaque Water ou Transparent Water em um Plane horizontal. Wave Height, Frequency e Speed definem ondas; use malha subdividida. Ripple Intensity cria pequenas variações; Crest Intensity controla espuma nas cristas; Contact Intensity/Width/Softness/Breakup controlam o contorno dos objetos. Depth Range e Absorption Strength/Density definem cor e absorção conforme profundidade. Surface Opacity controla a transparência. Rain Ripples recebe chuva global ou Local Rain Preview; não depende de colisões reais. Lava possui fluxo, crostas, brilho e ondas, sem dano automático.

Para testar espuma: coloque um cubo opaco atravessando a água, desative temporariamente Fog e outros efeitos, Contact Intensity 1, Width .45, Softness .25, Breakup 0, Crest 0. Use Foam Color vermelha. Water Preview: Capture verde = geometria detectada, ciano = sem geometria, magenta = captura indisponível. Contact mostra a máscara; Depth e Absorption mostram as outras etapas. Confira Water Depth Capture e MSAA Off. Em Normal volte à aparência final.

Limites: profundidade de tela, não refração ou reflexos físicos; outros transparentes podem não fornecer profundidade. A neblina usa a profundidade da superfície composta da água.

## 4. Física dos líquidos

1. Remova o collider sólido da superfície de água; crie chão separado abaixo. Em Water, use Add Liquid Volume to Selected Surface, Depth 4 e Density 1 (lava 2.5).
2. Crie cubos com Collider e Rigidbody não kinematic para receber forças de flutuação; use Add Buoyancy to Selected Objects. Corpos cinemáticos também podem gerar rastros visuais quando movidos, mas não recebem forças de buoyancy.
3. Na água, Add Ripples and Splashes; no corpo, Emit Effects. Configure velocidade mínima, intervalo e raio. Na câmera, Add Underwater View to Selected Camera para cor e vinheta quando submersa. Use máscaras de Volume distintas se houver múltiplas câmeras.
4. Create Liquid Physics Demo Scene oferece exemplo pronto. As ondas são amostradas aproximadamente; líquidos horizontais, sem simulação completa de fluidos ou regras de gameplay.

## 5. Partículas e vento

Em Environment, crie Rain, Snow, Ash, Dust ou Leaves. O Atmospheric Emitter usa Particle System dedicado; Follow Main Camera ou Follow Target define a área seguida, Intensity/Particles Per Second/Max Particles/Lifetime controlam densidade e Fall Speed, Turbulence, Wind Influence ajustam movimento. Apply selected preset repõe os parâmetros. Use Shape e textura opcional para variar o visual.

Create Global Wind controla Direction XZ, Strength, Gust Strength/Frequency e Priority. Em Vegetation, Global Wind Influence 1 e Wind Strength local 0 isolam o vento global. Raiz local Y=0 e Bend Height adequada. A chuva não detecta telhados, neve não acumula; as partículas transparentes podem conflitar com fog de profundidade. Create Environment Demo Scene para testar.

## 6. Iluminação retrô

Em Lighting, use Presets > Warm Street Lamp, Cold Street Lamp ou Flickering Fluorescent. Light Beam é um cone oco transparente; Halo é brilho orientado à câmera; Ground Light projeta uma mancha plana em collider. Fake Point Light adiciona luz artificial nos materiais compatíveis: Fake Light Influence 1 e Lighting Mode diferente de Unlit. Até oito luzes globais por prioridade. Luzes falsas não calculam oclusão.

Selecione um objeto e use Add Blob Shadow to Selected Objects; o chão precisa de Collider, e a sombra segue a altura e a normal do chão. Add Flicker to Selected Light controla luz PSX ou Unity (Smooth, Fluorescent, Pulse, Broken). Configure cor, intensidade e alcance; para comparar, reduza a Directional Light. Create Lighting Demo Scene reúne os efeitos. Projeções planas não são decals ou iluminação volumétrica física.

## 7. Materiais avançados e Terrain

Layered Surface combina base e duas camadas Overlay, com textura, cor, tiling, offset, intensidade e Multiply/Color Blend/Add. Máscara RGB: vermelho para camada 1, verde para 2. Dirty Surface e Wet Surface são presets. Local Wetness/Global Wetness Influence controlam escurecimento e brilho estilizado; Materials > Create Global Wetness oferece controle compartilhado.

Retro Glass/Frosted Glass: ajuste Face Opacity, Edge Opacity/Sharpness, Dirt Strength e Procedural Frost; teste com Quad diante de objeto opaco. Não há refração nem blur real. PSX Terrain: crie Terrain e até quatro Terrain Layers, selecione o terreno e use Materials > Prepare Selected Terrain. Draw Instanced fica desligado; fallback de basemap nativo distante, sem normal maps ou passes próprios de ShadowCaster/Meta. Terrain/Lit nativo continua opção. Create Advanced Materials Demo Scene para comparação.

**Teste de iluminação do Terrain:** No asset de material do Terrain, use Lighting Mode = Pixel Lit para diagnóstico, Environment Light Influence = 1 e Minimum Ambient = 0 temporariamente. Desative Draw Instanced e mantenha Base Map Distance acima da distância do teste. Em Play Mode, atribua uma Directional Light Realtime ao PSX Sky Time, ative Drive Sun Light e compare Hour 12 e 0 com Environment Influence e Lit Material Influence ativos. Alterar apenas Hour no material do céu não controla a iluminação; PSX Sky Time funciona em Play Mode. Na Scene view, ative a iluminação da cena. Se persistir, compare Forward e Forward+ no Renderer ativo e teste Terrain/Lit nativo com a mesma luz. A shader Terrain da URP inclui a variante de iluminação agrupada exigida por Forward+ e Deferred+ nas versões que utilizam iluminação agrupada; ainda requer validação em execução.

## 8. Boids e vegetação viva

Em Living Environment, Create Fish School, Bird Flock ou Insect Swarm. Agent Prefab troca o modelo; use prefab visual sem gameplay/Rigidbody dinâmico. Count, Area Size, Speed, Neighbor Radius, Separation, Alignment, Cohesion, Boundary Strength, Wander, Simulation Hz controlam o grupo. Rebuild flock aplica mudanças de população/modelo em Play. Não há desvio de obstáculos; modelos procedurais padrão não são animados.

Add Vegetation Interactor to Selected Objects cria ponto de deformação visual; ajuste Radius e Strength. No material, Interaction Influence 1, Bend Height apropriada e malha subdividida. Até oito interatores por prioridade; colliders não se deformam. Rain Influence, Local Wetness, Global Wetness Influence, Wet Darkening, Wet Highlight e Rain Flutter controlam reação às gotas. Na água, Global Rain Influence 1 e Local Rain Preview 0 recebem anéis procedurais da chuva. Create Living Environment Demo Scene testa os módulos juntos.

## 9. Neblina e céu

No Distance Fog, configure Intensity 1, Start 3, End 25, Sky Fog 1 e Horizon Match 1. A borda do chão precisa estar além do End. Ground Fog Density .35, Top 1.5, Thickness 2 criam neblina rasteira; Noise Strength/Scale/Speed animam; Exponential Blend/Density mudam distribuição. Ative overrides. Para isolar uma zona, use Atmosphere and Sky > Create Local Fog Zone, Radius 3, Density .8, cor vermelha e Local Fog Influence 1; a esfera é gizmo, não malha. Até oito zonas por câmera.

Crie Day/Sunset/Night Sky Material e atribua em Lighting > Environment > Skybox Material; câmera com fundo Skybox. Time of Day, Azimuth, exposição, cores e Retro Finish ajustam céu; Sol/Lua/Stars controlam discos, fases e estrelas. Cloud Shape oferece Cumulus, Stratus, Cirrus e Pixel Blocks; Coverage, Scale, Stretch, Rotation, Seed, Detail, Edge Softness, Horizon Fade e velocidade refinam. Para diagnosticar horizonte, reduza Cloud Minimum Elevation, aumente Horizon Fade, desligue Sky Angular Grid/Color Steps. Create Atmosphere Demo Scene inclui tudo. Nuvens não são volumes físicos.

## 10. Dia/noite e clima

Create Sky Time Controller: atribua Sky Material, ajuste Hour 12/0 para testar dia/noite, Animate Time e Day Length Seconds para ciclo. Drive Sun Light controla Directional Light opcional; Environment Influence, Lit Material Influence e Fog Color Influence afetam materiais PSX e água; Environment Light Influence por material permite ignorar. Drive Unity Ambient opcional para materiais nativos. Não recalcula GI baked.

Weather > Create or Connect Weather Manager conecta/cria Rain, Snow, Wind, Wetness e Lightning. Presets Clear, Overcast, Rain, Storm, Snow, Custom; Transition Seconds suaviza mudanças; Auto Cycle define sequência. Drive Sky e Material Lighting Influence escurecem cenário; Drive Fog é opt-in em cenas existentes (Volume separado). Lightning ajusta distância, largura, segmentos, intervalo e clarão; Test lightning / thunder em Play. Use sons próprios ou trovão procedural; desative clarões para acessibilidade. Clima global, sem telhados ou acúmulo de neve. Create Dynamic Weather Demo Scene para testar.

## 11. Filmadora, FPS e áudio

Retro Media > Create Camcorder Overlay cria Canvas no Editor. Text Backend Auto/TMP/Legacy Text, fontes opcionais, cor, tamanho, margens, Recording/Playback/Security/Custom, bolinha REC, bateria, relógio real/fictício, contador e guias. Para TMP, instale o pacote, crie um TMP Font Asset de sua fonte e atribua; Build / Rebuild Camcorder Canvas aplica mudanças. Home Video é opcional: obtenha a fonte separadamente de uma fonte autorizada, importe-a na Unity e atribua-a no Inspector (ou crie um TMP Font Asset). Sem binários de fonte incluídos. Canvas não bloqueia cliques; overlay não grava vídeo nem recebe VHS automaticamente.

Add Visual Framerate to Selected Camera: Base, Post Processing, MSAA Off, FPS 15. Retém a imagem, não economiza GPU; UI e simulação continuam. Sem XR, stacking ou dynamic resolution certificados. Create Application Framerate Controller limita FPS real; Override VSync opcional, não altera fixedDeltaTime.

Add Retro Audio to Selected Source or Listener: presets Clean, PSX, EightBit, Radio, Tape, Underwater, Custom. Apply selected preset aplica valores; Mix 0 é bypass; Bit Depth/Sample Rate degradam sinal, High/Low Pass filtram, Drive satura, Noise é proporcional ao sinal, Output Gain ajusta saída. Comece Noise 0; não empilhe filtros sem intenção. Underwater é manual; não emula o hardware PS1 exatamente. Create Retro Media Demo Scene testa os três módulos.

## 12. Developer Toolkit

Abra Tools > PSX Ultimate Framework > Developer Toolkit em Edit Mode.

| Aba | Como utilizar |
|---|---|
| Presets | Selecione material/componente/profile; Use selected asset / component; Save custom preset in project ou Export settings JSON. Apply saved preset ou Import and apply JSON restaura valores em alvo compatível. Create new material / profile cria asset novo; Duplicate full asset preserva referências locais. |
| Materials | Selecione URP Lit/Simple Lit/Unlit opacos; Convert to PSX Surface copies cria cópias, sem reatribuir. Batch retro geometry aplica propriedades compatíveis em materiais PSX; Undo restaura. |
| Quality | Selecione Volume Profile; Full 17 amostras Bloom, Economy 9, Minimal sem Bloom; cria cópia. Não modifica URP Asset, resolução ou VSync. |
| Diagnostics | Scan loaded scenes and active pipeline; Copy report/Save report; Run preset smoke test verifica ida e volta de valores e overrides. |

JSON não guarda texturas, referências de objetos, listas, scripts, keywords ou fila de renderização. Perfis existentes atualizam apenas efeitos presentes. Não é backup completo. Conversão não reproduz PBR completo, normal maps, emissão ou materiais transparentes. Relatórios podem conter nomes locais, revise antes de compartilhar.

## 13. Diagnóstico, integração e desempenho

| Sintoma | Verificação |
|---|---|
| Material rosa | Console, URP ativo e shader; Quality > Reimport PSX Shaders. |
| Efeito de tela ausente | Renderer Feature, Screen Shader, câmera Base/Post Processing, Volume Mask/peso/overrides. |
| Espuma ausente | Capture/Contact, Depth Texture, After Opaques, MSAA Off, geometria opaca e Frame Debugger. |
| Fog corta horizonte | Intensity/Sky Fog/Horizon Match 1, End antes da borda, desative ruído inicialmente. |
| Objetos não escurecem | Sky Time e Environment Influence, material Environment Light Influence, Drive Sun Light/Ambient se necessário. |
| Filmadora invisível | Canvas e backend/font asset, Rebuild em Edit Mode. |
| Áudio ruidoso | Noise 0, Mix 0 para comparar, filtros simultâneos, Drive/Gain. |

Use os módulos que precisar; desative Water Depth Capture nos renderers que não usam água dependente de profundidade. Limite partículas e boids, use Economy Bloom e teste GPU/CPU/Memory no Profiler. Os limites globais são escolhas de custo, não garantias de FPS. Execute Editor Validation, Preset Smoke Test e um build standalone. XR, HDRP, stacking e outras plataformas não certificados; para Built-in, baixe a edição separada. Ferramentas são audiovisuais, não player, inventário ou crafting.

Integração C#: namespace `EB.PSXFramework`; Editor `EB.PSXFramework.Editor`. Preserve GUIDs e campos; código antigo que importa namespace anterior precisa mudar o using. Veja os tooltips dos Inspectors. O framework foi testado pelo desenvolvedor na Unity 6.5; valide a importação e o build no seu projeto.

## Licença

Consulte [Licença](../LICENSE-PT-BR.txt) e [avisos de terceiros](../THIRD-PARTY-NOTICES-PT-BR.txt). Uso pessoal/comercial gratuito, créditos opcionais, sem redistribuição do asset.

## Rastros na água e reflexos planares

- Selecione a superfície com `PSX Liquid Volume` e use **Tools > PSX Ultimate Framework > Water > Add Planar Reflections to Selected Water**. A ferramenta adiciona `PSX Water Reflection` ao mesmo GameObject do Renderer e ativa **Enable Reflections** nos materiais PSX Water compatíveis. Marcar apenas a opção no material não cria a câmera de reflexão.
- Ajuste Reflection Strength, Distortion e Fresnel Power no material. Comece com resolução 256 ou 512. Se usar uma layer própria para água, exclua-a da Reflection Mask.
- No componente `PSX Water Reflection`, deixe **Reflection Renderer Index** em `-1` para usar o Renderer padrão do URP Asset. Se a câmera principal usar um Renderer personalizado, informe o índice correspondente na Renderer List do URP Asset.
- A superfície solicita a atualização quando fica visível; a câmera de reflexão é renderizada em `LateUpdate`, fora do ciclo ativo de renderização. A textura é atualizada para o próximo frame. A fog da câmera principal é aplicada por cima da água e do reflexo. Reflexos planares usam uma câmera adicional e têm custo de desempenho.
- Adicione `PSX Liquid Effects` à superfície da água (Tools > PSX Ultimate Framework > Water > Add Ripples and Splashes) e `PSX Buoyant Body` aos objetos com Rigidbody. Os rastros usam o deslocamento horizontal do objeto, então também funcionam com corpos cinemáticos e objetos movidos pelo Transform. Oscilações verticais e rotação no próprio eixo não geram rastros contínuos. As ondas são alongadas na direção do movimento e recortadas aos limites locais da superfície.
- A malha de ondas separada funciona mesmo em um Plane comum. **Deform Surface Vertices** vem desativado para evitar deformações pontiagudas em malhas pouco subdivididas. Ative-o somente em uma malha densa; ele é uma aproximação visual, não uma simulação completa de fluidos. Os materiais Water Opaque e Transparent também possuem **Binary Black Shadows**, que quantiza a sombra real recebida da Directional Light.

## Ferramenta Downscale de Texturas

Selecione uma ou mais texturas na janela Project e acesse **Tools > PSX Ultimate Framework > Texture Tools > Downscale Selected Textures**. Escolha o tamanho máximo importado e aplique. Os arquivos de imagem originais não são sobrescritos; apenas as configurações de importação da Unity são alteradas. Também é possível reduzir overrides de plataformas existentes.

## Pré-visualização subaquática na Scene View

Ative **Preview In Scene View** no componente `PSX Underwater View` e mova a câmera da Scene View para baixo da superfície do líquido. O peso do volume subaquático dedicado será atualizado durante a edição. No URP, habilite o pós-processamento da Scene View. No Built-in, o pacote adiciona temporariamente o efeito de câmera à Scene View somente enquanto houver um volume de pré-visualização ativo.

## Atualização de céu e clima

O céu procedural agora possui degradê noturno mais suave, brilho sutil no horizonte, estrelas pixelizadas em camadas e nuvens noturnas mais claras. O vento global direciona as nuvens sem inverter o sentido base do movimento. Os presets de chuva e neve usam uma influência de vento mais suave e ampliam/deslocam automaticamente a área de emissão contra o vento para manter a cobertura da câmera mais uniforme.
## Efeitos finais de tela, movimento de itens e sombras binárias

### PSX Screen Effects

Adicione `Add Override > PSX Ultimate Framework > 03 - Post Processing > Screen Effects` ao Profile do Global Volume. Ative os overrides individualmente:

- **Mosaic Intensity:** pixeliza a imagem em blocos. `Mosaic Shape = Square` cria blocos quadrados; `Circular` cria pontos circulares. `Cell Size` controla o tamanho e `Gap` controla o espaço entre círculos.
- **Wobble Intensity:** distorce a imagem com ondas animadas, criando um efeito de tontura/embriaguez. `Speed` controla a velocidade e `Frequency` a quantidade de ondas.
- **Damage Intensity:** aplica uma máscara de dano avermelhada e pixelada. `Loop` faz o efeito pulsar continuamente; `Pulse Speed` controla a frequência. Se `Damage Texture` estiver vazia, usa o padrão pixelado integrado. Uma textura em tons de cinza pode substituir ou misturar com o padrão; áreas brancas recebem mais cor de dano. Ative o override da textura ao atribuí-la.

Os efeitos são apenas visuais: não há sistema de vida, dano, cura ou gameplay. Para acioná-los pelo seu próprio código, deixe o override no Profile e altere os parâmetros do componente:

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

Para um pulso contínuo, defina `damageLoop.value = true`. Para uma animação própria, mantenha Loop desligado e anime `damageIntensity.value` no seu código. `Volume.profile` é a instância do Profile usada pela câmera; evite modificar `sharedProfile` se não quiser alterar o asset compartilhado.

### PSX Rotating Object

Adicione `PSX Rotating Object` pelo menu `Add Component > PSX Ultimate Framework > Utilities > Rotating Object` ao item que deseja destacar ou tornar coletável. `Rotation Degrees Per Second` controla a velocidade nos eixos X/Y/Z (use zero para desativar um eixo). `Bob` ativa o movimento vertical suave; `Bob Axis`, `Bob Amplitude` e `Bob Frequency` definem direção, distância e ciclos por segundo. A animação parte da posição e rotação iniciais, sem acumular deslocamento. O componente não implementa coleta nem interação.

### Sombras binárias pretas

Os shaders **PSX Surface**, **Layered Surface**, **Terrain**, **Vegetation** e **Lava** incluem um passe `ShadowCaster`, permitindo que esses materiais projetem sombras reais no mapa de sombras da URP. Nos quatro primeiros, abra Lighting e habilite `Binary Black Shadows` para transformar a sombra recebida em uma máscara totalmente preta. `Shadow Threshold` define o limite entre iluminado e sombreado. O shader de água também possui esse controle para as sombras que recebe.

Para sombras reais, confirme todos estes pontos:
- No URP Asset ativo, em **Lighting > Main Light**, selecione **Pixel Lighting** e habilite **Cast Shadows**. A Unity remove variantes de shader quando o suporte a sombras da Main Light está desabilitado.
- Na Directional Light, use **Mode = Realtime** ou **Mixed**, **Shadows = Hard** ou **Soft**, e **Strength = 1**. Luzes Baked não produzem sombras em tempo real.
- Nos Mesh Renderers, mantenha **Cast Shadows = On** e **Receive Shadows = On**.
- Use `Vertex Lit`, `Pixel Lit` ou `Flat Lit`; `Unlit` ignora iluminação e sombras.
- Para um ciclo dia/noite com sombras dinâmicas, prefira **Light Mode = Realtime**. Luzes Baked e partes estáticas de luzes Mixed dependem do lightmap e não atualizam suas sombras baked quando o sol se move.

Fake Point Lights são somadas depois da máscara principal e ainda podem iluminar uma área sombreada. `Binary Black Shadows` altera a recepção da sombra; o passe `ShadowCaster` permite que o objeto projete a própria sombra. São duas etapas diferentes.
