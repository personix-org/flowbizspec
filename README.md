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

FlowBizSpec does not replace an executable workflow definition. It sits next to it, so that
people who do not write code can read what a flow does, who does it and with which data.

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

## License

MIT
