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

## License

MIT
