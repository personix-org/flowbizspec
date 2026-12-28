---
title: FlowBizSpec
---

# FlowBizSpec

A readable business description language for workflows: English keywords, plain-language
steps, inline tags for actors and data.

```flowbiz
FLOW Order fulfillment flow..order actor..eshop
  STARTS WHEN the customer submits an order.
  Reserve the goods in the warehouse. step..reservation actor..warehouse
  IF all items are in stock
    Charge the card. step..payment actor..payment-gateway
  ELSE
    FINISH
```

People who do not write code can read what a flow does, who does it and with which data. The
description is the source, the skeleton of the executable workflow definition is generated from it.

- [Specification](SPEC.md) (draft)

## Checking a description

`flowbiz check` checks the syntax of a `.flowbiz` file, or of every `flowbiz` code block in a
Markdown file. It is not released yet, so run it from the source with the .NET 11 SDK:

```bash
dotnet run --project src/FlowBizSpec.Cli -- check docs/order.flowbiz
dotnet run --project src/FlowBizSpec.Cli -- check - --kind markdown < docs/order.md
```

Errors are printed as `file:line:column: error CODE: message`. The exit code is 0 without
errors, 1 with errors and 2 when the command is wrong or the file cannot be read.

## Generating a definition

`flowbiz generate` creates a JSON definition for each flow in the file and prints its path. The
definition is created next to the description, or in the folder given by `--output`:

```bash
dotnet run --project src/FlowBizSpec.Cli -- generate docs/order.flowbiz
dotnet run --project src/FlowBizSpec.Cli -- generate docs/order.flowbiz --output definitions
```

Every flow, step and loop needs an id, for example `step..payment`. The definition contains steps
and arrows, what each step calls and how exactly a condition is evaluated is filled in by hand. See
[Appendix B](SPEC.md#appendix-b-generated-definition) for its shape and
[section 6](SPEC.md#6-checks) for what cannot be generated yet.

With any error nothing is created and the exit code is 1. An existing definition is never
overwritten, the command ends with 2 instead.

## License

MIT
