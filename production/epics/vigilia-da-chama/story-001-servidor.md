# Story 001: Santuário, ondas, marcha, agenda e prêmio no servidor

> **Epic**: Vigília da Chama
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: M (um dia)
> **Manifest Version**: 2026-11-30
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/gdd/event-vigil.md` §3.1–3.5 · **ADR**: ADR-0013 (agenda de eventos)

## Acceptance Criteria

- [x] Mapa 11 (`VigilSanctum`): 80 m, Pira sólida no centro, 4 braseiros, 3 portões com caminho livre, sem área segura, portal para o Vale.
- [x] `EventOnly`: `/warp VIGILIA` e portais só do aviso de 30 s até o fim; nível 150+; custo 0.
- [x] Agenda: horas pares às :45 (Brasília), aviso de 30 s; `GM VIGIL` abre na hora.
- [x] 5 ondas (12 monstros, ou Devorador + 6 escoltas na 5ª); a próxima sai quando a atual acaba ou após 75 s.
- [x] Marcha: monstro sem alvo anda até a Pira; herói perto puxa o combate; perdeu o alvo, volta a marchar sem curar.
- [x] Chama: −4 por monstro comum que chega (e some), −10 por golpe do Devorador; 0 ou 600 s = derrota.
- [x] Vitória: 5 primeiros em dano, runas 3/2/2/1/1 e ouro `Base × (50 + 50·chama/100)/100`.
- [x] Fim: monstros somem; 20 s depois todos no Santuário voltam ao Vale; login no Santuário fora do evento cai no Vale.
- [x] `@EV VIGIL;chama;máx;onda;ondas;ativo` para quem está no Santuário; o `ClientState` lê.

## Completion Notes

**Completed**: 2026-12-02. `VigilTests` (9 testes); suíte inteira verde (`dotnet test Build/Tests/Kezor.Tests.csproj`).

- `MapTests.MapsAreConsistent`: mapa `EventOnly` dispensa o portal de volta no mapa de destino (entra-se só por `/warp`).
- Experiência informativa dos 5 monstros novos segue `BaseExpFor` (teste do roteiro).

**Evidência**: `production/qa/evidence/vigilia-santuario-simulacao.png` (servidor rodando sem defesa: a 1ª onda marchando dos
portões até a Pira e a curva da chama até apagar na 3ª onda).
