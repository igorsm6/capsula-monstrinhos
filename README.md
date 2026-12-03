# Cápsula Monstrinhos — versão Godot (C#)

Fatia vertical 0.1 da migração: **tela inicial, habitat e exploração com combate e captura**.
A fazenda, a árvore de talentos, os equipamentos e a evolução entram nas próximas etapas.

## Como abrir

1. Instale o **.NET SDK 8** (ou mais novo): https://dotnet.microsoft.com/download
2. Baixe a **Godot 4.4 ou mais nova, versão ".NET"** (a que tem C#): https://godotengine.org/download
3. Abra a Godot → **Importar** → escolha o arquivo `project.godot` desta pasta.
4. Na primeira vez, a Godot importa as imagens (leva um minutinho). Depois clique em **Build** (martelo, canto superior direito) e em **Executar** (▶ ou F5).

> Se aparecer erro dizendo que o `Godot.NET.Sdk/4.4.0` não foi encontrado, abra o `CapsulaMonstrinhos.csproj`
> e troque `4.4.0` pela versão da sua Godot (por exemplo `4.5.1`). Depois clique em Build de novo.

## Controles

| Ação | Teclado | Celular / mouse |
|---|---|---|
| Andar | WASD ou setas | joystick na esquerda (toque e arraste) |
| Atacar | J | botão **Atacar** ou tocar no cenário (mira onde tocou) |
| Esquiva | Espaço | botão **Esquiva** (gasta 5 de energia) |
| Jogar cápsula | F | botão **Cápsula** (no selvagem mais perto) |
| Usar / conversar | E | botão **Usar (E)** |
| Poção | 1 | botão **Poção** |

No habitat: toque num monstrinho para selecionar, toque de novo para fazer carinho, arraste para olhar em volta.

## O que já funciona

- **Tela inicial** com a Vila ao fundo e vagalumes; escolha entre Fennix, Aquolotl e Brotlin. "Novo jogo" pede confirmação antes de apagar o save.
- **Habitat**: todos os monstrinhos da equipe vivem lá com rotina própria. Eles passeiam, comem no potinho, dormem na toca, brincam na clareira, treinam, descansam na sombra e (os de água e gelo) nadam no lago.
  - Fome, alegria e energia caem com o tempo, inclusive com o jogo fechado: o tempo fora conta pela metade, até 8 horas.
  - Ações: encher potinho, frutinha, carinho, brincar, dormir/acordar e partir para a aventura.
- **Exploração** nas **10 áreas pintadas** (Vila, Rota 1, Orla, Mata, Bosque, Caverna, Porto, Cidade, Picos e Ruínas), com a mesma colisão e as mesmas saídas e portais da versão web.
  - Moradores com diálogo, arbustos de frutinha que rebrotam, fogueira animada, Abrigo que cura a equipe e casa vermelha que volta para a cápsula.
  - Luzes de noite (pela hora do aparelho) e folhinhas ao vento.
- **Combate**: ataque básico por elemento. Água, fogo, gelo, luz e sombra atiram projéteis; planta e pedra golpeiam em arco. Tem crítico, vantagem de elemento (▲/▼), esquiva com invulnerabilidade, XP, níveis, moedas e drops.
- **Selvagens** nascem no mato alto: comuns, raros e elites. Os de água, luz, sombra e gelo atiram de longe, com aviso "!" antes.
- **Captura** com chance pela vida que resta. A cápsula voa em arco e balança, e o capturado vai direto para o habitat.
- **Save** automático em `user://save.json`.

## Organização do código

```
scripts/
  core/      regras puras em C# (sem Godot): dá para testar no terminal
    Models.cs, SaveData.cs, Rules.cs, AreaGrid.cs, HabitatSpace.cs
  autoload/  serviços globais: Data (lê data/*.json), Game (save e tempo), Router (vórtice)
  ui/        tema, barras, joystick, sprite animado de monstrinho
  habitat/   monstrinho do habitat e potinho
  world/     jogador, selvagem, projétil, arbusto, portal, efeitos
  scenes/    TitleScreen, HabitatScene, WorldScene
data/        espécies, áreas (máscaras de colisão), regras, habitat, atlas — extraídos da versão web
assets/      mapas, sprites, ícones, efeitos e fonte (DotGothic16, licença OFL)
```

Os testes da lógica ficam em `tests/CoreTests` (a Godot ignora essa pasta):
`dotnet run --project tests/CoreTests/CoreTests.csproj -- .` (96 testes).

## Para exportar para Android

Projeto → Exportar → Adicionar → Android. Siga o assistente da Godot (SDK do Android e keystore).
Em **Recursos → Filtros para exportar arquivos que não são recursos**, coloque `data/*.json`.

## Gerar o .exe sem instalar nada (GitHub Actions)

O projeto já vem com `.github/workflows/exportar-windows.yml` e `export_presets.cfg`.
Este repositório já está configurado: A cada push, o GitHub compila o jogo na nuvem.
Para baixar: aba **Actions** → a execução mais recente → **Artifacts** → `CapsulaMonstrinhos-Windows` (zip com o .exe).
