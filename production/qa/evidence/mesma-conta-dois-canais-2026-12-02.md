# Mesma conta em dois canais, com dois clientes de verdade

> **Milestone**: M1, critério "Mesma conta recusada em dois canais (teste EditMode e teste com dois clientes)".
> **Data**: 2026-12-02 · **Quem rodou**: Claude (bloco autônomo), container Linux, texto puro.

## Teste EditMode

`RealmTests.SameAccountIsRefusedOnAnotherChannel` e `RealmTests.SameAccountIsRefusedOnTheSameChannelAndIgnoresCase` (passam na
suíte do Core, check **testes** do CI).

## Teste com dois clientes

Servidor: `Kezor.Server 55901 --channels 55901,55902 --allow-plaintext --max-per-ip 0` (Realm com os dois canais, 200 bots da praça
ligados ao mesmo tempo). Dois sockets TCP abertos por um script Python (`HELLO`, `REGISTER`, `AUTH`, `CHARS`), um em cada canal:

```
canal 1 HELLO: OK hello 0.19 Kezor;1
canal 2 HELLO: OK hello 0.19 Kezor;2
canal 1 REGISTER: OK conta duplo12700 criada        (o REGISTER já entra na conta)
canal 1 AUTH: ERR já conectado
canal 2 AUTH (mesma conta): ERR esta conta já está conectada
canal 1 ainda responde CHARS: OK chars
```

O canal 2 recusa a conta com a mensagem do Realm (`Realm.AlreadyConnected`), e a conexão do canal 1 continua dona da conta.
