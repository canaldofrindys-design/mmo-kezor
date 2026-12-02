# Matar o processo no meio da gravação (persistência, story 004)

**Data**: 2026-12-02 · **Onde**: container Linux, .NET 8 · **Quem**: Claude (bloco autônomo)

## Como foi feito

Um programa de teste (fonte abaixo) liga um processo filho que grava o mesmo herói sem parar com o `JsonFileRepository`
(ouro alternando entre 1 e 2, 60 poções na bolsa). O pai espera de 5 a 120 ms (sorteio com semente 7), mata o filho com
`Process.Kill` (SIGKILL, sem `finally`) e carrega o herói com um repositório novo.

## Resultado

| Gravação | Mortes | Arquivo inteiro (ouro 1 ou 2) | JSON cortado | `.tmp` sobrando |
|---|---|---|---|---|
| `WriteAtomic` atual (`.tmp` + `File.Replace`) | 400 | **400** | **0** | 1 |
| Controle: escrita direta no arquivo (mutação) | 200 | 63 | 137 (`FormatException JSON: fim inesperado`) | 0 |

O controle mostra que o teste pega o defeito: sem a troca atômica, 2 de cada 3 mortes deixam o JSON cortado. Com a troca, nenhuma.
O `.tmp` que sobra de uma morte é o da gravação interrompida; o arquivo de verdade fica intacto, e o próximo `Save` o sobrescreve.

## Fonte do programa

```csharp
using System; using System.Diagnostics; using System.IO; using System.Linq;
using Kezor.Core.Characters; using Kezor.Core.Server; using Kezor.Core.Items;
if (args[0] == "write")
{   // filho: grava o mesmo herói sem parar, alternando o ouro entre 1 e 2
    var repo = new JsonFileRepository(args[1]);
    var c = new Character(1, "Corte", CharacterClass.Warden);
    for (int i = 0; i < 60; i++) c.Inventory.TryAdd(new Item(ItemDatabase.HealthPotion) { Quantity = 1 }, out _);
    Console.WriteLine("ready"); Console.Out.Flush();
    for (long n = 0; ; n++) { c.Gold = 1 + (n % 2); repo.Save(c); }
}
var dir = Path.Combine(Path.GetTempPath(), "kezor-kill"); if (Directory.Exists(dir)) Directory.Delete(dir, true);
var rng = new Random(7); int ok = 0, bad = 0; int runs = int.Parse(args[1]);
var self = Environment.ProcessPath!; var dll = typeof(Program).Assembly.Location;
for (int r = 0; r < runs; r++)
{
    var p = Process.Start(new ProcessStartInfo("dotnet", $"\"{dll}\" write \"{dir}\"") { RedirectStandardOutput = true })!;
    p.StandardOutput.ReadLine();
    System.Threading.Thread.Sleep(rng.Next(5, 120));
    p.Kill(); p.WaitForExit();
    try
    {
        var c = new JsonFileRepository(dir).Load("Corte");
        if (c != null && (c.Gold == 1 || c.Gold == 2)) ok++; else { bad++; Console.WriteLine($"run {r}: herói {(c == null ? "null" : "gold " + c.Gold)}"); }
    }
    catch (Exception e) { bad++; Console.WriteLine($"run {r}: {e.GetType().Name} {e.Message}"); }
}
var tmps = Directory.GetFiles(dir, "*.tmp", SearchOption.AllDirectories).Length;
Console.WriteLine($"mortes: {runs}, arquivo inteiro: {ok}, cortado: {bad}, .tmp no fim: {tmps}");
```

Projeto: `net8.0`, `ProjectReference` para `Build/Core/Kezor.Core.csproj`. Rodar: `dotnet killtest.dll check 400`.
