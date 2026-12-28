  // Which project this review belongs to and the stages it is split into.
  const PROJECT = { name: "FlowBizSpec", key: "flowbizspec", repo: "~/RiderProjects/flowbizspec" };
  const STEPS = [
    { no: 1, label: "Kontrola syntaxe", tag: "příkaz flowbiz check, 9 scénářů", approvedCommit: "a995564", implementedCommit: "a995564" },
    { no: 2, label: "Porovnání popisu s definicí", tag: "scénáře se přepíšou", deferred: true,
      intro: ["Tuhle etapu teď neprocházej. Vznikla v době, kdy měl být popis jen doplňkem k ručně psané definici, a porovnává jen označení kroků.",
        "Nově je popis hlavní a definice se generuje z něj. Kontrola shody proto přijde až po generování a bude porovnávat celé grafy. Scénáře se do té doby přepíšou."] },
    { no: 3, label: "Generování definice z popisu", tag: "příkaz flowbiz generate, 13 scénářů, z toho 4 společné části", approvedCommit: "cce5dc1", implementedCommit: "cce5dc1",
      intro: ["Popis je hlavní a definice pro FlowGate se generuje z něj. Tahle etapa ukazuje, jak se z vět, podmínek, smyček a souběžných větví stane graf a z něj soubor s definicí. Co se opakuje, je popsané jednou ve společných částech a scénáře se na ně jen odkazují.",
        "Vzniká tím i společná podoba definice, kterou se pak FlowGate naučí číst a spouštět. Co má krok opravdu zavolat a jak přesně zní podmínka, se do ní doplní zvlášť, z věty se to poznat nedá.",
        "Schválená jsou tři rozhodnutí. Každý krok i smyčka musí mít své označení a vysvětlení pro čtenáře se píše jako komentář. Podmínka patří k šipce, ne ke kroku. A u věcí, které FlowGate ještě neumí, generování ohlásí chybu."] },
  ];
