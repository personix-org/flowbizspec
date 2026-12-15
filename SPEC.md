---
title: FlowBizSpec — Specification
status: draft
version: 0.1.0
language: en
created: 2026-12-15
updated: 2026-12-15
---

# FlowBizSpec

## 1. Purpose

FlowBizSpec describes a flow, or a group of flows, so that people who do not write code can
read it. It is a **supplementary description**. The executable definition stays where it is
(in FlowGate, a JSON definition with conditions in CEL). FlowBizSpec does not replace it and
nothing is ever executed from it.

The flow author, and where relevant the operator, is responsible for the description being
correct, accurate and readable. Tools can check the syntax and whether the description matches
the definition. Whether it is understandable and true is decided by a human.

## 2. Where a description lives

- As a fenced code block in Markdown tagged `flowbiz`, so it can sit in documentation next to
  ordinary prose.
- Or as a standalone file with the `.flowbiz` extension.

Encoding is UTF-8. Sentences may be written in any language. Keywords and tags are always English.

## 3. Line structure

Every line is one of:

- **A keyword** in upper case followed by text, e.g. `IF all items are in stock`.
- **A sentence**, one step described in plain language: `Charge the card.`
- **A comment** starting with `//`. It is not rendered in diagrams and not checked.
- An empty line, which has no meaning.

Tags (section 5) may be added anywhere in a line. Their order does not matter.

**Indentation defines nesting**, always two spaces per level. A tab is an error. Whatever is
indented under a keyword belongs to its block.

## 4. Keywords

| Keyword | Meaning |
|---|---|
| `FLOW <name>` | Start of a flow. A file may contain several `FLOW`s, which makes a group of flows. |
| `STARTS WHEN <event>` | What triggers the flow. Allowed only directly under `FLOW`. |
| `IF <condition>` | The block runs only when the condition holds. |
| `ELSE IF <condition>` | Another branch of the same `IF`. |
| `ELSE` | The branch for all remaining cases. |
| `FOR EACH <item> IN <list>` | The block runs once for every item of the list. |
| `WHILE <condition>` | The block repeats while the condition holds. It may run zero times. |
| `REPEAT` … `UNTIL <condition>` | The block runs at least once and repeats until the condition becomes true. `UNTIL` is at the level of `REPEAT`. |
| `IN PARALLEL` | The branches under it run at the same time. Each branch starts with `BRANCH`. |
| `BRANCH <name>` | One branch inside `IN PARALLEL`. The flow continues once all branches finish. |
| `WAIT UNTIL <event>` | The flow waits for an outside event, e.g. a reply from another service or a human approval. |
| `AT MOST <duration>` | The longest wait. Written at the end of a `WAIT UNTIL` line. |
| `ON TIMEOUT` | What happens when the wait expires. At the level of `WAIT UNTIL`. |
| `WAIT <duration>` | The flow waits for the given time. |
| `TRY` | A block whose failure is handled. |
| `ON FAILURE` | What happens when the `TRY` block fails. At the level of `TRY`. |
| `RUN FLOW <name>` | Runs another flow as a single step. |
| `FINISH` | The flow ends here successfully. |
| `FAIL <reason>` | The flow ends here unsuccessfully. |

Conditions, events, lists and durations are written in plain words, e.g. `AT MOST 2 days`.
Their exact form is kept in the executable definition.

A description may contain loops even where the executing engine does not support them,
because the description is never executed.

## 5. Tags

Tags add to a sentence who performs the step, which data it uses and which step of the
definition it refers to. A tag is written as **key, two dots, value**.

```
actor..jane
step..reserve-goods
input..order.items
```

- Key and value consist of lower-case ASCII letters and digits. Inside, a single hyphen or a
  single dot may separate characters, e.g. `reserve-goods` or `order.items`.
- A key starts with a letter, a value with a letter or a digit. Neither may start or end with
  a hyphen or a dot.
- Two consecutive dots are only the separator, so it is always clear where the key ends and
  the value begins.
- A key is a full English word. There are no abbreviations or aliases, every tag has exactly
  one spelling.

| Tag | Meaning | Inherited |
|---|---|---|
| `flow..<id>` | Reference to a flow definition. On `FLOW` and `RUN FLOW` lines. | no |
| `step..<id>` | Reference to a step of the definition. | no |
| `actor..<who>` | The person, role or system that performs the step. | yes |
| `input..<data>` | Data the step needs. May repeat. | no |
| `output..<data>` | Data the step produces. May repeat. | no |

**Inheritance.** A tag on a keyword line applies to every line in its block. A tag on a nested
line takes precedence over the inherited one.

**Custom tags.** Any other tag with valid syntax is allowed, e.g. `crm.ticket..123` or
`priority..high`. It is not an error and it is not inherited. Highlighting shows standard tags
and custom tags in slightly different styles.

## 6. Checks

All checks are done by a single command-line tool. Editors and other tools call it.

**Syntax** (error):
- an unknown keyword, or a keyword written in lower case at the start of a line,
- `ELSE`, `ELSE IF`, `UNTIL`, `ON TIMEOUT` or `ON FAILURE` without its counterpart,
- `BRANCH` outside `IN PARALLEL`,
- indentation that is not a multiple of two spaces, or a tab,
- a tag whose key or value contains characters that are not allowed,
- a block with no lines.

**Consistency with the definition** (error), when the definition is supplied:
- `flow..` refers to a definition that does not exist,
- `step..` refers to a step that is not in the definition,
- a step of the definition that no `step..` refers to.

Readability and truthfulness of sentences are not checked.

## 7. Grammar

```ebnf
document    = { line } ;
line        = indent ( keywordLine | sentence | comment ) [ tags ] newline
            | newline ;
indent      = { "  " } ;
keywordLine = keyword [ text ] ;
keyword     = "FLOW" | "STARTS WHEN" | "IF" | "ELSE IF" | "ELSE"
            | "FOR EACH" | "WHILE" | "REPEAT" | "UNTIL"
            | "IN PARALLEL" | "BRANCH" | "WAIT UNTIL" | "WAIT"
            | "ON TIMEOUT" | "TRY" | "ON FAILURE" | "RUN FLOW"
            | "FINISH" | "FAIL" ;
sentence    = text ;
comment     = "//" text ;
tags        = tag { " " tag } ;
tag         = key ".." value ;
key         = lower { alnum } { separator alnum { alnum } } ;
value       = alnum { alnum } { separator alnum { alnum } } ;
separator   = "-" | "." ;
alnum       = lower | digit ;
```

`AT MOST` and `IN` are part of the text of `WAIT UNTIL` and `FOR EACH` lines. Syntax
highlighting colours them as keywords.

## 8. Full example

```flowbiz
FLOW Order fulfillment flow..order actor..eshop
  STARTS WHEN the customer submits an order.

  Reserve the goods in the warehouse. step..reservation actor..warehouse input..order output..reservation
  IF all items are in stock
    TRY
      Charge the card. step..payment actor..payment-gateway input..order
    ON FAILURE
      Release the reservation. step..release actor..warehouse input..reservation
      FAIL the payment did not go through.
  ELSE
    Tell the sales rep which items are missing. step..notice actor..sales-rep
    FINISH

  IN PARALLEL
    BRANCH invoice
      Issue the invoice. step..invoice actor..accountant output..invoice
    BRANCH shipping
      Book the carrier. step..shipping actor..carrier output..shipment

  WAIT UNTIL the carrier confirms pickup AT MOST 2 days step..pickup
  ON TIMEOUT
    Alert the sales rep about the delayed shipment. step..delay actor..sales-rep

  FOR EACH item IN the order
    Send the customer a review request for the item. step..review actor..eshop input..order.items
  FINISH
```

## 9. Tooling

Built one at a time, each with its own review:

1. A C# command-line tool: the checks from section 6, a description skeleton generated from
   the definition, and export to Mermaid and Excalidraw.
2. An assistant skill and an n8n flow that fill sentences into the skeleton.
3. A TextMate grammar for highlighting in VS Code, JetBrains IDEs, Sublime Text and GitHub.
4. A language server (LSP) on top of the tool from item 1, for checks inside the editor.
5. An Obsidian plugin with highlighting and checks.

---

## Appendix A. Run state while debugging

This appendix is not part of the language. It describes the output of a debugging tool in
FlowGate.

The tool can print a description with the state of each step of one particular run marked.
The state is a marker at the start of the line. Authors never write it into a description.

| Marker | FlowGate step state |
|---|---|
| `.` | `NotYetRun`, has not run yet |
| `.-` | `InProgress`, running |
| `.w` | `WaitingForOtherPreviousSteps`, waiting for its other predecessors |
| `.x` | `Finished`, done |
| `.f` | `Failed`, failed |
| `.r` | `WillNotRun`, will not run |
