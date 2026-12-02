# Derrubar o servidor no meio da Forja (SQLite)

> **Milestone**: M1, critério "Personagem, mochila, baú e ouro gravados em SQLite numa transação; derrubar o processo no meio de uma
> Forja não deixa estado parcial". **Data**: 2026-12-02 · **Quem rodou**: Claude (bloco autônomo), container Linux, build Release.
> **Script**: `Tools/qa/forja-queda.py` (rodar da raiz do repositório: `python3 Tools/qa/forja-queda.py 20`).

## Como foi feito

Cada rodada usa um banco SQLite novo e um servidor com `--autosave 1` e `--gm-account ferro`:

1. Um cliente cria o herói, ganha 25 000 000 de ouro e 4 conjuntos da Pedra da Vida (5 Auroras, 5 Eclipses, 1 Muralha e 1 Cristal do
   Vórtice cada; a Muralha vem em pilha de 50) e espera 2,5 s para tudo estar gravado.
2. Ele forja Pedras da Vida (receita de 100%, 5 000 000 de ouro cada) com pausas de 0,05 a 0,6 s.
3. Num instante sorteado entre 0 e 3 s, o servidor morre com SIGKILL.
4. O script lê o herói direto do banco e confere, com `S` = Pedras gravadas:
   `Auroras + 5·S = 20`, `Eclipses + 5·S = 20`, `Muralhas + S = 200`, `Cristais + S = 4` e `ouro + 5 000 000·S = 25 020 000`.
   Uma Forja gravada pela metade (ouro cobrado sem a Pedra, runas gastas sem a Pedra, Pedra sem cobrar) quebra pelo menos uma conta.

## Resultado

| Rodadas | Forjas feitas antes da queda | Pedras no banco | Estado parcial |
|---|---|---|---|
| 20 | 1 a 4 por rodada | 0 a 4 | **0** |

Em 9 das 20 rodadas o banco tinha menos Pedras do que as Forjas feitas: a queda pegou Forjas que ainda não tinham sido gravadas, e o
herói voltou inteiro ao estado de antes delas (ouro e runas juntos). Nas outras 11, o estado gravado era o mais novo.

**Controle**: tirando uma Pedra de um banco gravado (como se a Forja tivesse cobrado e perdido o resultado), a mesma conta dá
`Auroras + 5·S = 15` e `ouro + 5 000 000·S = 20 020 000`, e o script marca ESTADO PARCIAL.

## Por que não há estado parcial

A Forja muda só o herói, na thread do jogo, num passo só (`GameServer.Forge`), e o herói vai inteiro num lote do gravador, numa
transação. O único pedaço que vai a outro registro é o imposto da Fortaleza, que desde 2026-12-02 grava o herói antes do cofre
(`SiegeTaxTests.TaxedPurchase_SavesTheBuyerBeforeTheOwnerVault_SoACrashNeverDuplicatesTheTax`).
