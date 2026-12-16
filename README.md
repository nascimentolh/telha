# Telha

Um desktop no estilo do [Omarchy](https://omarchy.org) para o Windows 11: as janelas se organizam sozinhas, lado a lado, e quase tudo se faz pelo teclado.

> **Estado:** experimental, recém-nascido. Funciona, mas espere arestas.

![Alt+Tab com miniaturas ao vivo e o espaço de cada janela](docs/alttab.png)

## A ideia

Quem usa Omarchy, ou lê o [Fabio Akita escrevendo sobre ele](https://akitaonrails.com/tags/omarchy/), quer aquilo: abrir um programa e ele já cair no lugar certo, pular entre espaços com uma tecla, um tema só em tudo. Mas nem todo mundo pode largar o Windows.

O Telha leva essa experiência para dentro do Windows, sem trocar de sistema e sem juntar cinco ferramentas. É um único programa, escrito do zero em C#/WPF sobre as APIs do próprio Windows, **sem nenhum pacote de terceiros**. Ao sair, ele devolve janelas, barra de tarefas e cores como estavam.

O nome: *tile*, em inglês, é telha.

```
 ┌───────────────┬───────┐
 │               │   2   │   Cada janela nova divide ao meio
 │       1       ├───┬───┤   a que está em foco (dwindle,
 │               │ 3 │ 4 │   o layout do Hyprland).
 └───────────────┴───┴───┘
```

## O que tem

- **Mosaico automático** com espaçamento, animação, borda na janela em foco e transparência nas outras
- **10 espaços** e um scratchpad, lembrados quando o Telha reinicia
- **Abas:** várias janelas no mesmo lugar, como os grupos do Hyprland
- **Mouse:** `Super` + arrastar move, com o botão direito redimensiona
- **Barra:** espaços com os ícones dos apps, música, clima, bandeja, CPU e memória
- **Menus próprios** para aplicativos, Wi-Fi, som (com volume por app), temas e sistema
- **Alt+Tab próprio**, com miniaturas ao vivo de todos os espaços
- **11 temas** do Omarchy, que também pintam o Windows Terminal e o modo claro/escuro do Windows

![Menu de som](docs/som.png)

## Instalar

Precisa do Windows 11 e do [SDK do .NET 10](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/nascimentolh/telha
cd telha
dotnet build -c Release
bin\Release\telha.exe
```

Para sair: `Super+Alt+Espaço` › **Sair do Telha**. No mesmo menu dá para iniciar junto com o Windows.

Se ele morrer no meio e deixar janelas escondidas, isto traz tudo de volta:

```powershell
bin\Release\telha.exe --restaurar
```

## Atalhos

`Super` é a tecla Windows. `Super+K` mostra a lista completa.

| Atalho | O que faz |
|---|---|
| `Super+Enter` | Terminal |
| `Super+Espaço` | Abrir aplicativo |
| `Super+Alt+Espaço` | Menu do Telha |
| `Super+W` | Fechar janela |
| `Super+setas` | Mudar o foco |
| `Super+Shift+setas` | Trocar a janela de lugar |
| `Super+-` / `Super+=` | Mover a divisória |
| `Super+J` | Trocar a direção da divisão |
| `Super+T` | Flutuar / voltar ao mosaico |
| `Super+F` | Tela cheia |
| `Super+Alt+F` | Maximizar, mantendo a barra |
| `Super+1…0` | Ir para o espaço |
| `Super+Shift+1…0` | Levar a janela para o espaço |
| `Super+Shift+Alt+1…0` | Mandar a janela sem ir junto |
| `Super+Tab` | Próximo espaço |
| `Super+S` / `Super+Alt+S` | Scratchpad / mandar para ele |
| `Super+A` | Agrupar em abas / desfazer |
| `Super+Alt+setas` | Juntar em abas com a vizinha |
| `Super+Ctrl+W` / `Super+Ctrl+A` | Wi-Fi / som |
| `Super+Ctrl+Shift+Espaço` | Temas |

Para mudar um atalho, edite [`App/Commands.cs`](App/Commands.cs) e recompile.

## Limites conhecidos

- Só o monitor principal é organizado; nos outros as janelas ficam livres.
- Programas abertos como administrador ficam de fora, e os atalhos não funcionam enquanto um deles está em foco.
- `Super+L` sempre bloqueia a tela: o Windows não deixa usar essa tecla.
- Esconder janelas e trocar a saída de som dependem de interfaces internas do Windows, que podem mudar numa atualização.
- A interface está só em português.

## Privacidade

Nada é coletado. O único acesso à internet que o Telha faz sozinho é ao [wttr.in](https://wttr.in), a cada 30 minutos, para mostrar o clima; ele deduz a cidade pelo seu IP. Erros ficam só na sua máquina, em `%LOCALAPPDATA%\Telha\telha.log`.

## Contribuir

Veja o [CONTRIBUTING.md](CONTRIBUTING.md).

## Créditos e licença

[MIT](LICENSE). Inspirado no [Omarchy](https://github.com/basecamp/omarchy), de onde vêm os atalhos e as paletas dos temas ([aviso de licença](THIRD_PARTY.md)), e no [Hyprland](https://hypr.land). Projeto independente, sem ligação com eles.
