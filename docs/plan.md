---
title: FlowBizSpec — Plan
status: active
language: en
created: 2026-12-25
updated: 2026-12-25
---

# Plan

## Decision of 25 December 2026

The description is the source and the skeleton of the definition is generated from it. Before that
the specification called it a supplement to a definition written by hand.

Three things are kept apart:

| Layer | What it is | Who sees it |
|---|---|---|
| Language | the text a person writes and reads | everyone |
| Graph | steps, conditions and arrows the text turns into | shown as a diagram |
| Storage | the JSON definition FlowGate runs | can stay hidden from the user |

The language is not limited by what the engine can run today. The engine catches up, loops first.

A sentence does not say what to call or how exactly to evaluate a condition. The generated
skeleton therefore leaves a place for the action of each step and for the exact condition (CEL),
and they are filled in next to it.

## Order of work

Each step has its own scenarios for review before tests and code.

1. **A new definition from a description** (`flowbiz generate`). Done. Text to graph with loops
   included, and the first write of the skeleton. The shape of the JSON definition is in Appendix B
   of [SPEC.md](../SPEC.md). FlowGate cannot load it until step 2.
2. **Definitions in JSON, loops and nested flows in FlowGate**, see its `docs/execution-layer.md`.
3. **Failures the business decides about**, together with FlowGate. `TRY`, `ON FAILURE`, `FAIL` and
   `FINISH` get into the definition and the language gains how many times to try and how often. The
   wording `TRY AT MOST 5 times EVERY 10 minutes` is a proposal. See the FlowGate `docs/flow-model.md`.
4. **Generating again** over a definition that already has actions and conditions filled in. They
   are kept, matched by the step id.
5. **Consistency check.** The description and the definition are both turned into the graph and the
   graphs are compared. This also finds a line moved out of its block, which a comparison of step
   ids cannot see. It replaces the first proposal, which compared ids only and was not approved.

Export to Mermaid and Excalidraw draws the same graph. The remaining tooling stays as listed in
section 9 of the specification.

## Open questions

- How is a filled in condition matched when the text of the condition changes?
- What happens to a filled in action when its step disappears from the description?
- Parallel branches that may end without a step (an `IF` without `ELSE`) roughly double the arrows into
  the next step, each such block after another. Is it worth a step of its own that only joins them?
