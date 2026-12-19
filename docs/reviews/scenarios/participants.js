  // Every lifeline: a role name, the type behind it and the members a caller can see.
  const P = {
    author: { layer: "Vně", label: "Autor flow", type: "shell, editor, CI", members: ["flowbiz check <path>", "flowbiz check - < soubor", "echo $?"],
      about: "Člověk nebo jiný nástroj, který chce vědět, jestli je popis flow napsaný správně. Spustí kontrolu v příkazové řádce a čte výpis chyb a návratový kód." },
    cli: { layer: "Host", label: "flowbiz CLI", type: "FlowBizSpec.Cli Program.cs (System.CommandLine)", members: [
      "Main(args)", "check <path>", "check - [--kind markdown]", "DiagnosticPrinter.Print(diagnostics, stdout)", "return exitCode"],
      about: "Příkazová řádka. Přijme cestu k souboru nebo text na standardním vstupu, nechá ho zkontrolovat, vypíše chyby ve tvaru, kterému rozumí editory, a vrátí návratový kód. Nula znamená bez chyb, jednička nalezené chyby, dvojka chybné spuštění nebo nečitelný soubor." },
    checker: { layer: "Application", label: "FlowBizChecker", type: "FlowBizSpec.FlowBizChecker (veřejné API knihovny)", members: [
      "CheckFileAsync(path, ct)", "CheckText(text, kind)"],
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
  };
