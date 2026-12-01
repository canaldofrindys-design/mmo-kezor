# Evidência: brilho do refino no herói (Itens 006)

> **Story**: `production/epics/itens-runas-forja/story-006-brilho-no-heroi.md`
> **Preparado por**: Claude, 2026-12-01 (bloco autônomo). As capturas e a assinatura são do Alex, na Unity.

## O que já está conferido fora da Unity

`Assets/Tests/EditMode/RefineGlowVisibilityTests.cs` (3 testes, `dotnet test`):

- o 2º cliente recebe no `@S` o nível de runa da arma equipada do 1º (+9 chega como 9);
- cada troca de faixa (+6, +7, +9, +11, +13, +15) chega pelo snapshot de diferença, sem pedir o mundo de novo;
- tirar a arma some com ela (e com o brilho) no 2º cliente.

Conferido que o teste pega o defeito: tirando a aparência da assinatura da ficha (`EntitySig.Player`), o teste das faixas
falha. O cliente remonta o herói quando a aparência muda (`KezorGame.SyncViews`, `v.Look != e.Look`) e o brilho vem de
`Gear.RuneTier(nível)`: +7 `#bfe3ff`, +9 `#ffd36a`, +11 `#ff8a2a`, +13 `#a77bff`, +15 `#7af0ff`, abaixo de +7 nada.

## Passo a passo na Unity (Alex)

1. Ligar o servidor com GM: `cd Build && dotnet run --project Headless -- 55901 --gm-account SuaConta`.
2. Entrar com a conta GM e um herói Guardião (Lâmina de Ferro é dele). A arma refinada pede mais força a cada nível:
   use `GM LEVEL` e distribua os pontos em Força, ou um herói já alto.
3. Para cada nível: `GM ITEM 1 7` (depois 9, 11, 13, 15), equipar pela mochila e tirar a captura do herói.
   Salvar como `production/qa/evidence/brilho-mais7.png`, `brilho-mais9.png`, e assim por diante. Tirar também uma com `GM ITEM 1 6`
   (`brilho-mais6.png`, deve ficar sem brilho).
4. Abrir um 2º cliente (outro Play ou o build), entrar com outra conta no mesmo lugar e capturar o herói do 1º com a arma
   +9 (`brilho-2o-cliente.png`).
5. Caçar no Vale com a arma +7 e dizer se o brilho continua legível no meio dos efeitos.

## Resultado

| Caso | Captura | Resultado |
|---|---|---|
| AC-1 +6 sem brilho | — | pendente |
| AC-1 +7 / +9 / +11 / +13 / +15 | — | pendente |
| AC-2 2º cliente vê o +9 | — | pendente (dados conferidos pelos testes acima) |
| AC-3 +7 legível no combate do Vale | — | pendente: Alex escreve "aprovado" aqui |
