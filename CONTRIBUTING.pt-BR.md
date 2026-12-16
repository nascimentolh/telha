# Contribuindo com o Telha

[English](CONTRIBUTING.md) · **Português** · [Español](CONTRIBUTING.es.md)

Relatos de erro, ideias e código são bem-vindos, em inglês, português ou espanhol.

## Relatar um erro

Abra uma [issue](https://github.com/nascimentolh/telha/issues) com:

- a versão do Windows (`winver`) e quantos monitores você usa;
- o que fez, o que esperava e o que aconteceu;
- o final de `%LOCALAPPDATA%\Telha\telha.log`, se existir.

Antes de anexar uma captura de tela, confira o que aparece **por trás** das janelas transparentes.

## Rodar e testar

```powershell
dotnet build -c Release
bin\Release\telha.exe --selftest   # lógica do mosaico, instantâneo
pwsh tests\e2e.ps1                 # ponta a ponta, com janelas de mentira
pwsh tests\terminais.ps1           # com os Windows Terminal já abertos; devolve cada um ao lugar
```

Os dois últimos usam o seu desktop e o seu teclado de verdade. Feche o Telha, deixe o PC parado por 15 segundos e espere cerca de um minuto. Eles abortam se o foco sair das janelas de teste.

A variável `TELHA_SO` faz o Telha enxergar só as janelas com aquele prefixo no título (ou daquela classe), sem mexer no resto. É assim que os testes se isolam, e serve para experimentar.

## Onde fica cada coisa

| Pasta | O que tem |
|---|---|
| `App/` | Início, atalhos e comandos, estado salvo, chamadas ao Windows |
| `Tiling/` | Árvore do mosaico, espaços, foco, animação, abas, borda |
| `Hotkeys/` | Teclado e mouse globais |
| `Bar/` | Barra, bandeja, música, clima |
| `Menu/` | O menu que todos os outros usam |
| `Games/` | Detecção de jogos, FPS, sensores e o painel |
| `Languages/` | Todos os textos, nas três línguas |
| `Network/`, `Sound/`, `Switcher/`, `Themes/` | Wi-Fi, som, Alt+Tab, temas |

Uma pasta por funcionalidade, sem camadas. Para começar, leia `Tiling/Tree.cs` (lógica pura, com teste no final) e `App/Commands.cs`.

## O que orienta o projeto

1. **Sem dependências de terceiros.** Só .NET e as APIs do Windows.
2. **Devolver tudo ao sair.** Se o seu código muda algo no Windows ou na janela de outro programa, ele precisa desfazer em `Restore()` e em `--restore`, mesmo depois de uma queda. Guarde o valor original em `State` antes de mudar.
3. **Nunca travar o teclado.** O hook só decide e enfileira; o trabalho acontece na thread da interface.
4. **Pouco código.** A menor mudança que resolve. Sem configuração para o que ninguém pediu.
5. **Na dúvida, como o Omarchy faz.** Atalho novo: veja antes qual ele usa.

## Enviar uma mudança

- Um assunto por pull request, explicando o problema que ele resolve.
- `--selftest` e `tests\e2e.ps1` passando. Mudou comportamento de janela? Acrescente uma checagem.
- Comentários e mensagens de commit novos em inglês, dizendo o porquê. Parte do código antigo ainda está comentada em português.
- Texto novo na tela: escreva em inglês dentro de `T("...")` e ponha as traduções em `Languages/Text.cs`.

Boas primeiras contribuições: vários monitores, outro idioma (`Languages/Text.cs`), sensores de GPU AMD e Intel (`Games/Gpu.cs`) e temas novos (`Themes/Theme.cs`).

Ao contribuir, você concorda em licenciar seu código sob a [MIT](LICENSE).
