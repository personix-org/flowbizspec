---
created: 2026-12-25
status: approved
tags: [flowbizspec, review, step-3]
---

# Review record: step 3 (generate definition)

Generated from the scenario walkthrough used for the review and from the comment threads left on it. Comments are kept verbatim in the language they were written in.

## Scenarios

| # | Scenario | Kind | Reviewed | Proof |
|---|---|---|---|---|
| 1 | Spuštění příkazu a načtení popisu | happy path | yes | `FlowBizGenerator_WithMarkdown_UsesOnlyFlowbizBlocks` |
| 2 | Popis má chybu v syntaxi | failure | yes | `FlowBizGenerator_WithASyntaxError_DoesNotBuildTheGraph`, `FlowBizGenerator_WithAnErrorInOneOfTwoFlows_WritesNeither`, `Cli_GenerateWithAnUnreadableFile_ExitsWithTwo (e2e)` |
| 3 | Chyba v popisu, nic se nezapíše | failure | yes | `FlowBizGenerator_WithAnyError_DoesNotCallTheWriter`, `Cli_GenerateWithTwoErrors_PrintsBothAndExitsWithOne (e2e)` |
| 4 | Definice je na disku | happy path | yes | `Cli_Generate_WritesTheDefinitionNextToTheDescription (e2e)` |
| 5 | Kroky jdou jeden za druhým | happy path | yes | `GraphBuilder_WithTwoSentences_ConnectsTheSecondToTheFirst`, `GraphBuilder_WithTheFirstSentence_ConnectsItToTheStart`, `GraphBuilder_WithCommentsAndActors_LeavesThemOut`, `JsonDefinitionWriter_WithASentence_LeavesTheActionEmpty` |
| 6 | Podmínka rozdělí flow na dvě cesty | happy path | yes | `GraphBuilder_WithIfAndElse_PutsOppositeConditionsOnTheArrows`, `GraphBuilder_WithElseIf_RequiresTheEarlierConditionsToFail`, `GraphBuilder_WithAStepAfterIf_JoinsBothWays`, `GraphBuilder_WithIfWithoutElse_LeadsAnArrowAroundTheBlock`, `GraphBuilder_WithNestedIf_KeepsTheOuterConditionOnItsOwnArrow`, `GraphBuilder_WithFinishInABranch_LeadsNoArrowOutOfIt`, `GraphBuilder_WithALineMovedOutOfIf_ChangesTheGraph` |
| 7 | Smyčka opakuje kroky, dokud platí podmínka | happy path | yes | `GraphBuilder_WithWhile_MakesOneStepWithItsOwnBody`, `GraphBuilder_WithRepeatUntil_ChecksTheConditionAfterThePass`, `GraphBuilder_WithForEach_RepeatsOverTheList`, `GraphBuilder_WithALoopInsideALoop_NestsTheBodies`, `GraphBuilder_WithAStepAfterALoop_ConnectsItToTheLoop`, `JsonDefinitionWriter_WithALoop_WritesNoArrowBack` |
| 8 | Dvě větve běží současně | happy path | yes | `GraphBuilder_WithBranches_StartsAllOfThemFromTheSameStep`, `GraphBuilder_WithAStepAfterBranches_WaitsForAllOfThem`, `GraphBuilder_WithNothingBeforeTheBranches_StartsThemFromTheStart` |
| 9 | Jedno flow spouští druhé | happy path | yes | `GraphBuilder_WithRunFlow_FillsInTheActionItself`, `FlowBizGenerator_WithTwoFlows_WritesOneFileForEach`, `FlowBizGenerator_WithTheSameStepIdInTwoFlows_AcceptsIt`, `FlowBizGenerator_WithRunFlowNotDescribedHere_AcceptsIt`, `Cli_GenerateWithAnOutputFolder_WritesThere (e2e)` |
| 10 | Krok nemá označení | failure | yes | `GraphBuilder_WithASentenceWithoutAStepTag_ReportsItAndSuggestsOne`, `GraphBuilder_WithALoopWithoutAStepTag_ReportsIt`, `GraphBuilder_WithAFlowWithoutAFlowTag_ReportsIt`, `GraphBuilder_WithTheSameStepIdTwice_ReportsTheSecondOne`, `GraphBuilder_WithASuggestionAlreadyTaken_SuggestsAnotherOne`, `Cli_GenerateWithAMissingId_WritesNothingAndExitsWithOne (e2e)` |
| 11 | Popis používá něco, co FlowGate ještě neumí | failure | yes | `GraphBuilder_WithTry_ReportsThatItIsNotSupportedYet`, `GraphBuilder_WithWaiting_ReportsThatItIsNotSupportedYet`, `GraphBuilder_WithFail_ReportsThatItIsNotSupportedYet`, `GraphBuilder_WithFinishInALoopOrABranch_ReportsThatItIsNotSupportedYet`, `Cli_CheckWithTry_ExitsWithZero (e2e)` |
| 12 | Ke kroku se flow nikdy nedostane | failure | yes | `GraphBuilder_WithAStepAfterFinish_ReportsIt`, `GraphBuilder_WithBothBranchesFinishing_ReportsTheNextStep`, `GraphBuilder_WithSeveralStepsAfterFinish_ReportsOnlyTheFirst`, `GraphBuilder_WithFinishAtTheVeryEnd_ReturnsNoDiagnostics` |
| 13 | Definice se nepřepíše | failure | yes | `JsonDefinitionWriter_WithAnExistingFile_ThrowsAndKeepsIt`, `JsonDefinitionWriter_WithOneOfTwoFilesExisting_WritesNeither`, `Cli_GenerateOverAnExistingDefinition_ExitsWithTwo (e2e)` |

## 1. Spuštění příkazu a načtení popisu

```mermaid
sequenceDiagram
  autonumber
  participant author as Autor flow
  participant cli as flowbiz CLI
  participant generator as FlowBizGenerator
  participant structure as StructureChecker
  participant reader as SourceReader
  author->>cli: flowbiz generate order.flowbiz
  cli->>generator: GenerateFileAsync(path, folder, ct)
  generator->>reader: ReadAsync(path, ct)
  generator->>structure: Check(lines) → []
```

| Step | What happens | Message | Where | Proof |
|---|---|---|---|---|
| 1 | **Autor chce z popisu definici** — Popis je hlavní a kostra definice pro FlowGate se generuje z něj. Autor proto spustí příkaz generate s cestou k popisu. Parametrem output může určit složku, jinak definice vznikne vedle popisu. | `flowbiz generate order.flowbiz` | src/FlowBizSpec.Cli/CliApplication.cs |  |
| 2 | **Předání knihovně** — CLI předá generátoru cestu k popisu a cílovou složku. Generátor řídí celý převod od textu až po zapsaný soubor. | `GenerateFileAsync(path, folder, ct)` | Application/FlowBizSpec/FlowBizGenerator |  |
| 3 | **Načtení popisu** — Generátor si nechá načíst text popisu. Použije stejný reader jako kontrola syntaxe, takže umí i bloky v markdownu. Když soubor nejde přečíst, reader vyhodí výjimku, CLI ji zachytí a skončí s návratovým kódem dvě. | `ReadAsync(path, ct)` | src/FlowBizSpec/Sources/FileSourceReader.cs |  |
| 4 | **Nejdřív syntaxe** — Text se rozebere na řádky a projde stejnou kontrolou syntaxe jako u příkazu check. Tady je bez chyb, takže se pokračuje. | `Check(lines) → []` | src/FlowBizSpec/Checking/StructureChecker.cs |  |

## 2. Popis má chybu v syntaxi

```mermaid
sequenceDiagram
  autonumber
  participant author as Autor flow
  participant cli as flowbiz CLI
  participant generator as FlowBizGenerator
  participant structure as StructureChecker
  generator->>structure: Check(lines)
  structure-xgenerator: FBS0011 @4:3 Empty block after IF
  Note over generator,author: Chyba v popisu, nic se nezapíše
```

| Step | What happens | Message | Where | Proof |
|---|---|---|---|---|
| 1 | **Kontrola syntaxe** — Popis je načtený a generátor ho předá stejné kontrole syntaxe, kterou používá příkaz check. Pod podmínkou v něm ale není žádný krok. | `Check(lines)` | src/FlowBizSpec/Checking/StructureChecker.cs |  |
| 2 | **Prázdná podmínka** — Kontrola vrátí chybu FBS0011. Převod na graf se kvůli ní vůbec nespustí, protože by stavěl na řádcích, u kterých není jasné, kam patří. | `FBS0011 @4:3 Empty block after IF` | src/FlowBizSpec/Checking/StructureChecker.cs |  |
| 3 | **Chyba v popisu, nic se nezapíše** — Když je v souboru víc flow, nezapíše se ani to bez chyby. | `Chyba v popisu, nic se nezapíše` |  |  |

Sample of step 1:

```
FLOW Order flow..order
  Reserve the goods. step..reservation
  # nothing is written under the condition
  IF all items are in stock
  Close the order. step..close
```

## 3. Chyba v popisu, nic se nezapíše

```mermaid
sequenceDiagram
  autonumber
  participant author as Autor flow
  participant cli as flowbiz CLI
  participant generator as FlowBizGenerator
  generator-xgenerator: diagnostics.Count > 0
  generator-->>cli: GenerationResultModel(diagnostics: [FBS0031 @7:5], files: [])
  cli-->>author: exit 1
```

| Step | What happens | Message | Where | Proof |
|---|---|---|---|---|
| 1 | **Aspoň jedna chyba** — Kontrola syntaxe nebo převod na graf vrátily aspoň jednu chybu. Generátor proto writer vůbec nezavolá, takže na disku nezůstane neúplná definice. | `diagnostics.Count > 0` | Application/FlowBizSpec/FlowBizGenerator |  |
| 2 | **Chyby a žádný soubor** — Generátor vrátí do CLI seznam chyb a prázdný seznam souborů. | `GenerationResultModel(diagnostics: [FBS0031 @7:5], files: [])` | Application/FlowBizSpec/FlowBizGenerator |  |
| 3 | **Návratový kód jedna** — CLI vypíše všechny nalezené chyby ve stejném tvaru jako příkaz check a skončí s návratovým kódem jedna. | `exit 1` | src/FlowBizSpec.Cli/CliApplication.cs |  |

Sample of step 3:

```
order.flowbiz:7:5: error FBS0031: Step has no id. Add a tag, for example 'step..pack-the-item'
```

### Review threads

- **Step 3** (note, 2026-12-25 21:06): otázka je, jeslti by něměl končit s návratovými kody popisujícími ty chyby, ale zase je asi pravda, že pro multiple chyby by se to těžce kombinovalo ty čísla
  - *Claude* (2026-12-25 21:12): Nechal bych to tak, přesně z důvodu, který píšeš. Návratový kód je jen jedno číslo a chyb může být v popisu víc. Číslo proto říká jen druh výsledku: 0 je v pořádku, 1 jsou chyby v popisu, 2 znamená, že se příkaz vůbec nepovedl provést, třeba nejde přečíst soubor. Každá chyba má svůj vlastní kód ve výpisu, třeba FBS0031, i s řádkem a sloupcem, takže podle něj může rozhodovat i skript.
  - *Pavel* (2026-12-25 21:14): Souhlasím.

## 4. Definice je na disku

```mermaid
sequenceDiagram
  autonumber
  participant author as Autor flow
  participant cli as flowbiz CLI
  participant generator as FlowBizGenerator
  participant writer as DefinitionWriter
  writer-->>generator: [order.json]
  generator-->>cli: GenerationResultModel(diagnostics: [], files: [order.json])
  cli-->>author: order.json<br/>exit 0
```

| Step | What happens | Message | Where | Proof |
|---|---|---|---|---|
| 1 | **Soubor je na disku** — Writer vrátí cestu k souboru, který vytvořil. | `[order.json]` | Infrastructure/FlowBizSpec/Definitions/JsonDefinitionWriter |  |
| 2 | **Výsledek bez chyb** — Generátor vrátí prázdný seznam chyb a seznam vytvořených souborů. | `GenerationResultModel(diagnostics: [], files: [order.json])` | Application/FlowBizSpec/FlowBizGenerator |  |
| 3 | **Návratový kód nula** — CLI vypíše cestu k definici a skončí s návratovým kódem nula. | `order.json` `exit 0` | src/FlowBizSpec.Cli/CliApplication.cs |  |

## 5. Kroky jdou jeden za druhým

```mermaid
sequenceDiagram
  autonumber
  participant author as Autor flow
  participant cli as flowbiz CLI
  participant generator as FlowBizGenerator
  participant graph as GraphBuilder
  participant writer as DefinitionWriter
  Note over author,generator: Spuštění příkazu a načtení popisu
  generator->>graph: Build(lines)
  graph-->>generator: $start → reservation → payment
  generator->>writer: WriteAsync([order], folder, ct)
  Note over writer,author: Definice je na disku
```

| Step | What happens | Message | Where | Proof |
|---|---|---|---|---|
| 1 | **Spuštění příkazu a načtení popisu** — V popisu jsou dvě věty pod sebou, rezervace zboží a platba. | `Spuštění příkazu a načtení popisu` |  |  |
| 2 | **Z řádků graf** — Převod na graf projde řádky a z každé věty udělá krok. Komentáře vynechá. Řádek STARTS WHEN a tagy pro lidi a data zůstávají jen v popisu, protože je FlowGate ke spuštění nepotřebuje. | `Build(lines)` | Application/FlowBizSpec/Graph/GraphBuilder |  |
| 3 | **Kroky a šipky** — Vrátí graf, ve kterém věty pod sebou spojuje šipka. První krok navazuje na začátek flow. Graf ještě neví nic o tom, jak se bude ukládat. | `$start → reservation → payment` | Application/FlowBizSpec/Graph/FlowGraphModel |  |
| 4 | **Zápis definice** — Writer převede graf na JSON a uloží ho pod ID flow. Každý krok má ID z tagu, název z věty a předchůdce. Akce zůstane prázdná, protože z věty nejde poznat, co se má zavolat. Doplní se přímo v definici. | `WriteAsync([order], folder, ct)` | Infrastructure/FlowBizSpec/Definitions/JsonDefinitionWriter |  |
| 5 | **Definice je na disku** — Akce jsou zatím prázdné. Dokud je autor nedoplní, FlowGate takovou definici nespustí. | `Definice je na disku` |  |  |

Sample of step 1:

```
FLOW Order flow..order
  Reserve the goods. step..reservation
  Charge the card. step..payment
```

Sample of step 4:

```
{
  "id": "order",
  "conditions": [],
  "steps": [
    {
      "id": "reservation",
      "name": "Reserve the goods.",
      "previousSteps": [{ "step": "$start" }],
      "action": null
    },
    {
      "id": "payment",
      "name": "Charge the card.",
      "previousSteps": [{ "step": "reservation" }],
      "action": null
    }
  ]
}
```

## 6. Podmínka rozdělí flow na dvě cesty

```mermaid
sequenceDiagram
  autonumber
  participant author as Autor flow
  participant cli as flowbiz CLI
  participant generator as FlowBizGenerator
  participant graph as GraphBuilder
  participant writer as DefinitionWriter
  Note over author,generator: Spuštění příkazu a načtení popisu
  generator->>graph: Build(lines)
  graph-->>generator: graf se dvěma cestami
  generator->>writer: WriteAsync([order], folder, ct)
  Note over writer,author: Definice je na disku
```

| Step | What happens | Message | Where | Proof |
|---|---|---|---|---|
| 1 | **Spuštění příkazu a načtení popisu** — Autor generuje definici z popisu, kde se po rezervaci zboží buď platí, nebo se upozorní obchodník. Objednávka se nakonec uzavře v obou případech. | `Spuštění příkazu a načtení popisu` |  |  |
| 2 | **Kam patří podmínka** — Převod na graf nedělá z podmínky krok, ale zapíše ji na šipku. FlowGate má dnes podmínku u kroku a zkouší ji na výsledek každého předchůdce. Po vnořené podmínce by tak dostala data nesprávného kroku, proto se tohle ve FlowGate změní. | `Build(lines)` | Application/FlowBizSpec/Graph/GraphBuilder |  |
| 3 | **Dvě cesty a jejich spojení** — Z rezervace vedou dvě šipky se stejnou podmínkou, u druhé musí neplatit. Do uzavření objednávky vede šipka z obou cest. Kdyby ELSE chybělo, vedla by jedna šipka přímo z rezervace. Cesta zakončená slovem FINISH už dál nevede. | `graf se dvěma cestami` | Application/FlowBizSpec/Graph/FlowGraphModel |  |
| 4 | **Podmínka jen na jednom místě** — Writer zapíše podmínku do seznamu podmínek jednou i s textem z popisu a šipky na ni jen odkazují. Přesný výraz v jazyce CEL zůstane prázdný. Doplní se jednou a platí pro obě cesty, takže se nemůžou rozejít. | `WriteAsync([order], folder, ct)` | Infrastructure/FlowBizSpec/Definitions/JsonDefinitionWriter |  |
| 5 | **Definice je na disku** — Shared part, described in its own scenario. | `Definice je na disku` |  |  |

Sample of step 1:

```
FLOW Order flow..order
  Reserve the goods. step..reservation
  IF all items are in stock
    Charge the card. step..payment
  ELSE
    Tell the sales rep. step..notice
  Close the order. step..close
```

Sample of step 3:

```
$start      → reservation
reservation → payment   když condition-1 platí
reservation → notice    když condition-1 neplatí
payment     → close
notice      → close
```

Sample of step 4:

```
{
  "id": "order",
  "conditions": [
    {
      "id": "condition-1",
      "text": "all items are in stock",
      "expression": null
    }
  ],
  "steps": [
    …
    {
      "id": "payment",
      "previousSteps": [
        {
          "step": "reservation",
          "when": [{ "condition": "condition-1", "is": true }]
        }
      ],
      …
    },
    {
      "id": "notice",
      "previousSteps": [
        {
          "step": "reservation",
          "when": [{ "condition": "condition-1", "is": false }]
        }
      ],
      …
    },
    {
      "id": "close",
      "previousSteps": [{ "step": "payment" }, { "step": "notice" }],
      …
    }
  ]
}
```

## 7. Smyčka opakuje kroky, dokud platí podmínka

```mermaid
sequenceDiagram
  autonumber
  participant author as Autor flow
  participant cli as flowbiz CLI
  participant generator as FlowBizGenerator
  participant graph as GraphBuilder
  participant writer as DefinitionWriter
  Note over author,generator: Spuštění příkazu a načtení popisu
  generator->>graph: Build(lines)
  graph-->>generator: graf se smyčkou
  generator->>writer: WriteAsync([order], folder, ct)
  Note over writer,author: Definice je na disku
```

| Step | What happens | Message | Where | Proof |
|---|---|---|---|---|
| 1 | **Spuštění příkazu a načtení popisu** — Autor generuje definici z popisu, kde se zboží vyzvedává a balí, dokud něco zbývá. Pak se objednávka odešle. | `Spuštění příkazu a načtení popisu` |  |  |
| 2 | **Smyčka je jeden krok** — Převod na graf udělá ze smyčky jeden krok, který má uvnitř vlastní malý graf. Proto má i řádek WHILE svůj tag kroku. V diagramu uvidí čtenář normální šipku zpět na podmínku. | `Build(lines)` | Application/FlowBizSpec/Graph/GraphBuilder |  |
| 3 | **Vnitřek a okolí smyčky** — Uvnitř smyčky vede šipka od vyzvednutí k zabalení. Odeslání navazuje na smyčku jako celek, takže se spustí až po posledním průchodu. | `graf se smyčkou` | Application/FlowBizSpec/Graph/FlowGraphModel |  |
| 4 | **Proč v zápisu není šipka zpět** — Writer uloží smyčku jako krok s vlastními kroky a způsobem opakování. Šipka zpět by ve FlowGate uvázla, protože krok čeká na všechny své předchůdce. Stejně se zapíše REPEAT s podmínkou na konci a FOR EACH se seznamem místo podmínky. | `WriteAsync([order], folder, ct)` | Infrastructure/FlowBizSpec/Definitions/JsonDefinitionWriter |  |
| 5 | **Definice je na disku** — Spouštět smyčky se FlowGate naučí hned v další etapě. | `Definice je na disku` |  |  |

Sample of step 1:

```
FLOW Order flow..order
  WHILE some items are not packed step..packing
    Pick the item. step..pick
    Pack the item. step..pack
  Ship the order. step..ship
```

Sample of step 3:

```
$start  → packing
packing → ship

uvnitř packing, dokud condition-1 platí:
  $start → pick
  pick   → pack
```

Sample of step 4:

```
{
  "id": "order",
  "conditions": [
    {
      "id": "condition-1",
      "text": "some items are not packed",
      "expression": null
    }
  ],
  "steps": [
    {
      "id": "packing",
      "previousSteps": [{ "step": "$start" }],
      "repeat": { "kind": "while", "condition": "condition-1" },
      "steps": [
        { "id": "pick", "previousSteps": [{ "step": "$start" }], … },
        { "id": "pack", "previousSteps": [{ "step": "pick" }], … }
      ]
    },
    {
      "id": "ship",
      "previousSteps": [{ "step": "packing" }],
      …
    }
  ]
}
```

## 8. Dvě větve běží současně

```mermaid
sequenceDiagram
  autonumber
  participant author as Autor flow
  participant cli as flowbiz CLI
  participant generator as FlowBizGenerator
  participant graph as GraphBuilder
  participant writer as DefinitionWriter
  Note over author,generator: Spuštění příkazu a načtení popisu
  generator->>graph: Build(lines)
  graph-->>generator: graf se dvěma větvemi
  generator->>writer: WriteAsync([order], folder, ct)
  Note over writer,author: Definice je na disku
```

| Step | What happens | Message | Where | Proof |
|---|---|---|---|---|
| 1 | **Spuštění příkazu a načtení popisu** — Autor generuje definici z popisu, kde se po zaplacení zároveň vystaví faktura a objedná dopravce. Pak se objednávka uzavře. | `Spuštění příkazu a načtení popisu` |  |  |
| 2 | **Větve nejsou kroky** — Převod na graf ze slov IN PARALLEL a BRANCH žádný krok nedělá. Určují jen, odkud a kam vedou šipky. | `Build(lines)` | Application/FlowBizSpec/Graph/GraphBuilder |  |
| 3 | **Rozdělení a spojení** — Z platby vede šipka do obou větví a z obou větví do uzavření objednávky. FlowGate čeká na všechny předchůdce už dnes, takže objednávku uzavře až po obou. | `graf se dvěma větvemi` | Application/FlowBizSpec/Graph/FlowGraphModel |  |
| 4 | **Krok s dvěma předchůdci** — Writer u uzavření objednávky zapíše dva předchůdce. Nic dalšího souběh v definici nepotřebuje. | `WriteAsync([order], folder, ct)` | Infrastructure/FlowBizSpec/Definitions/JsonDefinitionWriter |  |
| 5 | **Definice je na disku** — Shared part, described in its own scenario. | `Definice je na disku` |  |  |

Sample of step 1:

```
FLOW Order flow..order
  Charge the card. step..payment
  IN PARALLEL
    BRANCH invoice
      Issue the invoice. step..invoice
    BRANCH shipping
      Book the carrier. step..shipping
  Close the order. step..close
```

Sample of step 3:

```
$start   → payment
payment  → invoice
payment  → shipping
invoice  → close
shipping → close
```

Sample of step 4:

```
{
  "id": "close",
  "name": "Close the order.",
  "previousSteps": [{ "step": "invoice" }, { "step": "shipping" }],
  "action": null
}
```

## 9. Jedno flow spouští druhé

```mermaid
sequenceDiagram
  autonumber
  participant author as Autor flow
  participant cli as flowbiz CLI
  participant generator as FlowBizGenerator
  participant graph as GraphBuilder
  participant writer as DefinitionWriter
  Note over author,generator: Spuštění příkazu a načtení popisu
  generator->>graph: Build(lines)
  rect rgb(240, 244, 242)
  Note over author: pro každé popsané flow
  graph-->>generator: dva grafy
  generator->>writer: WriteAsync([order, refund], folder, ct)
  end
  Note over writer,author: Definice je na disku
```

| Step | What happens | Message | Where | Proof |
|---|---|---|---|---|
| 1 | **Spuštění příkazu a načtení popisu** — V souboru je popsaná objednávka a vrácení peněz. Objednávka vrácení peněz spouští řádkem RUN FLOW. Autor si definice nechá zapsat do vlastní složky. | `Spuštění příkazu a načtení popisu` |  |  |
| 2 | **Každé flow zvlášť** — Převod na graf vytvoří pro každé FLOW vlastní graf. ID kroku musí být jedinečné jen uvnitř jednoho flow. | `Build(lines)` | Application/FlowBizSpec/Graph/GraphBuilder |  |
| 3 | **Spuštění je obyčejný krok** — Z řádku RUN FLOW je krok jako každý jiný, jen se u něj ví, co má udělat. Vezme se to z tagu flow. Jestli takové flow opravdu existuje, ověří až FlowGate, protože může být popsané v jiném souboru. | `dva grafy` | Application/FlowBizSpec/Graph/FlowGraphModel |  |
| 4 | **Dva soubory** — Writer dostane oba grafy najednou a pro každý vytvoří soubor pojmenovaný podle ID flow. U spuštění jiného flow rovnou zapíše akci. Chybějící složku založí. | `WriteAsync([order, refund], folder, ct)` | Infrastructure/FlowBizSpec/Definitions/JsonDefinitionWriter |  |
| 5 | **Definice je na disku** — Vytvořené soubory jsou dva a CLI vypíše každý na vlastní řádek. | `Definice je na disku` |  |  |

Sample of step 1:

```
FLOW Order flow..order
  Cancel the order. step..cancel
  RUN FLOW Refund flow..refund step..give-money-back

FLOW Refund flow..refund
  Send the money back. step..transfer
```

Sample of step 3:

```
order:
  $start → cancel
  cancel → give-money-back   (spustí flow refund)

refund:
  $start → transfer
```

Sample of step 4:

```
{
  "id": "give-money-back",
  "name": "Refund",
  "previousSteps": [{ "step": "cancel" }],
  "action": {
    "kind": "flow",
    "parameters": { "flow": "refund" }
  }
}
```

## 10. Krok nemá označení

```mermaid
sequenceDiagram
  autonumber
  participant author as Autor flow
  participant cli as flowbiz CLI
  participant generator as FlowBizGenerator
  participant graph as GraphBuilder
  Note over author,generator: Spuštění příkazu a načtení popisu
  generator->>graph: Build(lines)
  graph-xgenerator: FBS0031 @7:5 Step has no id. Add a tag, for example 'step..pack-the-item'
  Note over graph,author: Chyba v popisu, nic se nezapíše
```

| Step | What happens | Message | Where | Proof |
|---|---|---|---|---|
| 1 | **Spuštění příkazu a načtení popisu** — Autor generuje definici z popisu, kde u jedné věty chybí tag kroku. Kontrola syntaxe projde, protože věta sama je v pořádku. | `Spuštění příkazu a načtení popisu` |  |  |
| 2 | **Každý krok musí mít ID** — Převod na graf ověří, že má ID každá věta, každá smyčka a každé spuštění jiného flow. Podle ID se totiž později pozná, ke kterému kroku patří doplněná akce. Vysvětlení pro čtenáře se proto nově píše jako komentář, ne jako věta. | `Build(lines)` | Application/FlowBizSpec/Graph/GraphBuilder |  |
| 3 | **Chyba s návrhem ID** — Vznikne chyba FBS0031 na řádku té věty a rovnou nabídne ID složené z jejích slov. Sám nástroj ho nedoplní, protože by se změnil s každou úpravou věty. Chybějící ID flow má kód FBS0030 a dvakrát použité ID kód FBS0032. | `FBS0031 @7:5 Step has no id. Add a tag, for example 'step..pack-the-item'` | Application/FlowBizSpec/Graph/GraphBuilder |  |
| 4 | **Chyba v popisu, nic se nezapíše** — Shared part, described in its own scenario. | `Chyba v popisu, nic se nezapíše` |  |  |

Sample of step 1:

```
FLOW Order flow..order
  STARTS WHEN the customer submits an order

  // Every item gets its own box.
  Reserve the goods. step..reservation
  WHILE some items are not packed step..packing
    Pack the item.
```

## 11. Popis používá něco, co FlowGate ještě neumí

```mermaid
sequenceDiagram
  autonumber
  participant author as Autor flow
  participant cli as flowbiz CLI
  participant generator as FlowBizGenerator
  participant graph as GraphBuilder
  Note over author,generator: Spuštění příkazu a načtení popisu
  generator->>graph: Build(lines)
  graph-xgenerator: FBS0033 @12:3 'WAIT UNTIL' cannot be generated into a definition yet
  Note over graph,author: Chyba v popisu, nic se nezapíše
```

| Step | What happens | Message | Where | Proof |
|---|---|---|---|---|
| 1 | **Spuštění příkazu a načtení popisu** — Autor generuje definici z popisu, ve kterém flow čeká na potvrzení od dopravce. Jazyk to zná a příkaz check takový popis přijme. | `Spuštění příkazu a načtení popisu` |  |  |
| 2 | **Převod narazí na čekání** — FlowGate zatím neumí flow uspat, zachytit selhání kroku ani ho ukončit neúspěchem. Převod na graf proto pro slova WAIT, TRY a FAIL nemá co vytvořit. Totéž platí pro FINISH uvnitř smyčky nebo souběžné větve. | `Build(lines)` | Application/FlowBizSpec/Graph/GraphBuilder |  |
| 3 | **Chyba místo tichého vynechání** — Vznikne chyba FBS0033 na tom řádku. Vynechat čekání potichu by bylo horší, protože by se flow chovalo jinak, než popis říká. Jakmile se to FlowGate naučí, chyba zmizí. | `FBS0033 @12:3 'WAIT UNTIL' cannot be generated into a definition yet` | Application/FlowBizSpec/Graph/GraphBuilder |  |
| 4 | **Chyba v popisu, nic se nezapíše** — Shared part, described in its own scenario. | `Chyba v popisu, nic se nezapíše` |  |  |

Sample of step 1:

```
…
  Book the carrier. step..shipping
  WAIT UNTIL the carrier confirms pickup AT MOST 2 days step..pickup
```

### Review threads

- **Step 4** (note, 2026-12-25 20:42): to by asi chtělo aby to flow gate uměla, nějaké retry policy je plánované nebo možná už v tom infrastructur mediátoru pro volání akcí, ale zkonztroluj to a případně doplánuj to zbylé chování - ty možnosti, aby si je mohl business definovat ve flow, co se má stát
  - *Claude* (2026-12-25 20:51): Zkontroloval jsem to. FlowGate dnes opakuje jen celý běh. Když cíl neodpoví, zkusí to za minutu znovu, nejvýš desetkrát, a hotové kroky neopakuje. V mediátoru pro akce žádné opakování není, u volání po síti je schválně vypnuté. Business to ve flow nastavit nemůže. Doplánoval jsem to jako samostatnou etapu hned po smyčkách. Půjde určit, kolikrát a po jaké době krok zkusit, co udělat, když selže, a kdy flow ukončit úspěchem nebo neúspěchem. Čekání přijde až s ukládáním běhů do databáze, protože flow musí umět usnout. Do té doby platí chyba z tohoto scénáře.
  - *Pavel* (2026-12-25 21:15): nevím, jestli není lepší, aby scheduller neměl maximální počet attemptů daného flow na daném stepu nebo tak něco?
  - *Claude* (2026-12-25 21:20): Ano, je to lepší. Dnes se počítají pokusy celého běhu, takže dlouhé flow může svých deset pokusů vyplýtvat na krátkých výpadcích různých kroků. Započítá se dokonce i přerušení při vypnutí aplikace. Do návrhu FlowGate jsem zapsal, že si každý krok v daném běhu počítá vlastní neúspěšné pokusy. Vypnutí aplikace se nepočítá a ve smyčce se každý průchod počítá od nuly. Běh skončí, až některý krok svůj limit vyčerpá. Obecný limit je v konfiguraci a business si ho ve flow může pro vybrané kroky změnit. Udělá se to v etapě o selháních, na scénářích téhle etapy se nic nemění.
  - *Pavel* (2026-12-25 21:21): Souhlasím.

## 12. Ke kroku se flow nikdy nedostane

```mermaid
sequenceDiagram
  autonumber
  participant author as Autor flow
  participant cli as flowbiz CLI
  participant generator as FlowBizGenerator
  participant graph as GraphBuilder
  Note over author,generator: Spuštění příkazu a načtení popisu
  generator->>graph: Build(lines)
  graph-xgenerator: FBS0034 @8:3 Step 'close' can never run, the flow ends before it
  Note over graph,author: Chyba v popisu, nic se nezapíše
```

| Step | What happens | Message | Where | Proof |
|---|---|---|---|---|
| 1 | **Spuštění příkazu a načtení popisu** — Autor generuje definici z popisu, kde obě cesty podmínky končí slovem FINISH. Za podmínkou je ale ještě uzavření objednávky. | `Spuštění příkazu a načtení popisu` |  |  |
| 2 | **Krok nemá na co navázat** — Převod na graf hledá pro uzavření objednávky předchůdce. Žádná cesta k němu nevede, takže by se nikdy nespustilo. | `Build(lines)` | Application/FlowBizSpec/Graph/GraphBuilder |  |
| 3 | **Nedosažitelný krok** — Vznikne chyba FBS0034 na řádku toho kroku. Nejčastěji ji způsobí řádek se špatným odsazením. Další kroky za ním už se nehlásí, oprava je společná. | `FBS0034 @8:3 Step 'close' can never run, the flow ends before it` | Application/FlowBizSpec/Graph/GraphBuilder |  |
| 4 | **Chyba v popisu, nic se nezapíše** — Shared part, described in its own scenario. | `Chyba v popisu, nic se nezapíše` |  |  |

Sample of step 1:

```
FLOW Order flow..order
  Reserve the goods. step..reservation
  IF all items are in stock
    Charge the card. step..payment
    FINISH
  ELSE
    FINISH
  Close the order. step..close
```

### Review threads

- **Step 4** (note, 2026-12-25 20:44): obecně se mi zdá, že tady ve scénářích procházím popis toho samého pořád dokona a ty niance se liší. Moc to nerespektuje princip DRY. představoval bych si, že dílčí fungionalitu i zavolání třeba endpointu popíšeme někde (happy i failing path) a pak jenom při použití se na to odkážeme v řadě scénářů ne?
  - *Claude* (2026-12-25 20:51): Souhlasím, upraveno. Co se opakovalo, je teď popsané jednou ve skupině Společné části, zvlášť úspěšná a zvlášť chybová cesta. Ostatní scénáře na ně jen odkazují rámečkem v diagramu a říkají, co je u nich jiné. Klik na rámeček část otevře a tlačítko Zpět tě vrátí. Platí to jako pravidlo i pro další projekty, třeba pro volání endpointu.
    - Worked into **Spuštění příkazu a načtení popisu**, step 1: Spuštění příkazu a načtení popisu je popsané jednou.
    - Worked into **Popis má chybu v syntaxi**, step 1: Chybová cesta načtení, zkrácená.
    - Worked into **Chyba v popisu, nic se nezapíše**, step 1: Konec s chybou je popsaný jednou.
    - Worked into **Definice je na disku**, step 1: Úspěšný konec je popsaný jednou.
  - *Pavel* (2026-12-25 21:13): Souhlasím.

## 13. Definice se nepřepíše

```mermaid
sequenceDiagram
  autonumber
  participant author as Autor flow
  participant cli as flowbiz CLI
  participant generator as FlowBizGenerator
  participant graph as GraphBuilder
  participant writer as DefinitionWriter
  Note over author,generator: Spuštění příkazu a načtení popisu
  generator->>graph: Build(lines) → order
  generator->>writer: WriteAsync([order], folder, ct)
  writer--xcli: DefinitionExistsException(order.json)
  cli-->>author: stderr: order.json already exists and was not changed<br/>exit 2
```

| Step | What happens | Message | Where | Proof |
|---|---|---|---|---|
| 1 | **Spuštění příkazu a načtení popisu** — Autor upravil popis a generuje znovu. Definice z minula už na disku leží a má doplněné akce a podmínky. | `Spuštění příkazu a načtení popisu` |  |  |
| 2 | **Popis je v pořádku** — Převod na graf proběhne bez chyb. | `Build(lines) → order` | Application/FlowBizSpec/Graph/GraphBuilder |  |
| 3 | **Pokus o zápis** — Writer nejdřív ověří, že žádný z cílových souborů neexistuje. Teprve pak by začal zapisovat. | `WriteAsync([order], folder, ct)` | Infrastructure/FlowBizSpec/Definitions/JsonDefinitionWriter |  |
| 4 | **Soubor už existuje** — Writer vyhodí výjimku a nezapíše nic, jinak by se doplněné akce ztratily. Generátor ji nechá projít a zachytí ji CLI. | `DefinitionExistsException(order.json)` | Infrastructure/FlowBizSpec/Definitions/JsonDefinitionWriter |  |
| 5 | **Návratový kód dvě** — CLI z výjimky vypíše na chybový výstup, který soubor překáží, a skončí s návratovým kódem dvě. Přegenerování, které doplněné akce zachová, přijde ve vlastní etapě. | `stderr: order.json already exists and was not changed` `exit 2` | src/FlowBizSpec.Cli/CliApplication.cs |  |

## Added during implementation

The independent code review found parts of a description that would have been lost without anyone
noticing. They are reported as errors, in line with the approved rule that nothing is left out silently:

- `FBS0035`: a condition, a list, a step or `RUN FLOW` without text, or a flow without steps.
- `FBS0036`: a `step..` or `flow..` tag on a line that cannot have it, or a text after `ELSE`.
