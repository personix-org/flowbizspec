  // Every lifeline: a role name, the type behind it and the members a caller can see.
  const P = {
    author: { layer: "Vně", label: "Autor flow", type: "shell, editor, CI", members: ["flowbiz check <path>", "flowbiz check - < soubor", "echo $?"],
      about: "Člověk nebo jiný nástroj, který chce vědět, jestli je popis flow napsaný správně. Spustí kontrolu v příkazové řádce a čte výpis chyb a návratový kód." },
    cli: { layer: "Host", label: "flowbiz CLI", type: "FlowBizSpec.Cli Program.cs (System.CommandLine)", members: [
      "Main(args)", "check <path>", "check - [--kind markdown]", "check <path> --definition <json>…", "generate <path> [--output <folder>]", "DiagnosticPrinter.Print(diagnostics, stdout)", "return exitCode"],
      about: "Příkazová řádka. Přijme cestu k souboru nebo text na standardním vstupu, nechá ho zkontrolovat, vypíše chyby ve tvaru, kterému rozumí editory, a vrátí návratový kód. Nula znamená bez chyb, jednička nalezené chyby, dvojka chybné spuštění nebo nečitelný soubor." },
    checker: { layer: "Application", label: "FlowBizChecker", type: "FlowBizSpec.FlowBizChecker (veřejné API knihovny)", members: [
      "CheckFileAsync(path, ct)", "CheckText(text, kind)", "CheckFileAsync(path, catalog, ct)", "CheckText(text, kind, catalog)"],
      about: "Vstupní bod knihovny. Kontroluje soubor i předaný text. Pluginy do editorů použijí druhou knihovnu se stejnými kontrolami, napsanou pro prohlížeč a editory. Načte zdroj, nechá rozebrat řádky, zkontroluje stavbu bloků a vrátí seznam chyb seřazený podle řádku." },
    reader: { layer: "Infrastructure", label: "SourceReader", type: "ISourceReader → FileSourceReader", members: [
      "ReadAsync(path, ct)", "ExtractFlowbizBlocks(markdown)"],
      about: "Přečte soubor z disku. U souboru s popisem vrátí celý text, u markdownu jen bloky označené flowbiz a ke každému číslo řádku, na kterém v souboru začíná." },
    lines: { layer: "Application", label: "LineParser", type: "FlowBizSpec.Parsing.LineParser", members: [
      "Parse(block) → IReadOnlyList<LineModel>"],
      about: "Rozebere každý řádek zvlášť. Zjistí odsazení, klíčové slovo, text, komentář a tagy a ohlásí chyby, které jdou poznat z jednoho řádku." },
    structure: { layer: "Application", label: "StructureChecker", type: "FlowBizSpec.Checking.StructureChecker", members: [
      "Check(lines) → IReadOnlyList<DiagnosticModel>"],
      about: "Projde rozebrané řádky jako celek. Hlídá, aby každé ELSE mělo své IF, aby větve byly uvnitř paralelního bloku a aby žádný blok nebyl prázdný." },
    program: { layer: "Host", label: "Program v C#", type: "aplikace, která používá knihovnu (třeba FlowGate)", members: ["zkontroluje popis proti vlastní definici"],
      about: "Aplikace, která má definice flow v paměti a chce k nim zkontrolovat popis. Použije knihovnu přímo, bez příkazové řádky." },
    catalog: { layer: "Application", label: "DefinitionCatalog", type: "FlowBizSpec.Definitions.DefinitionCatalog (veřejné API knihovny)", members: [
      "LoadAsync(paths, ct)", "new DefinitionCatalog(definitions)", "Find(flowId) → DefinitionModel?"],
      about: "Seznam definic, se kterými se popis porovnává. Naplní se ze souborů nebo přímo z programu. Hlídá, aby dvě definice neměly stejné označení." },
    definitions: { layer: "Infrastructure", label: "DefinitionReader", type: "IDefinitionReader → JsonDefinitionReader", members: [
      "ReadAsync(path, ct) → DefinitionModel"],
      about: "Přečte z jednoho souboru JSON označení flow a označení jeho kroků. Ostatních údajů si nevšímá, takže mu nevadí, když definice později dostane další." },
    consistency: { layer: "Application", label: "ConsistencyChecker", type: "FlowBizSpec.Checking.ConsistencyChecker", members: [
      "Check(lines, catalog) → IReadOnlyList<DiagnosticModel>"],
      about: "Porovná odkazy v popisu s definicí. Najde flow a kroky, které v definici nejsou, a kroky definice, které popis vynechal." },
    generator: { layer: "Application", label: "FlowBizGenerator", type: "FlowBizSpec.FlowBizGenerator (veřejné API knihovny)", members: [
      "GenerateFileAsync(path, folder, ct) → GenerationResultModel"],
      about: "Vstupní bod pro generování. Nechá načíst popis, zkontroluje syntaxi, převede ho na graf a graf nechá zapsat jako definici. Když najde chybu, nezapíše nic." },
    graph: { layer: "Application", label: "GraphBuilder", type: "FlowBizSpec.Graph.GraphBuilder", members: [
      "Build(lines) → GraphResultModel"],
      about: "Převede rozebrané řádky popisu na graf. Z vět a smyček udělá kroky, z podmínek a souběžných větví šipky mezi nimi. Ohlásí popis, ze kterého graf postavit nejde." },
    writer: { layer: "Infrastructure", label: "DefinitionWriter", type: "IDefinitionWriter → JsonDefinitionWriter", members: [
      "WriteAsync(graphs, folder, ct)"],
      about: "Uloží graf jako definici v JSON, jeden soubor pro každé flow. Místa pro akce a přesné podmínky nechá prázdná a existující soubor nikdy nepřepíše." },
  };
