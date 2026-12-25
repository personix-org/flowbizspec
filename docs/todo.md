---
title: FlowBizSpec — Todo
status: active
language: en
created: 2026-12-21
updated: 2026-12-25
---

# Todo

Ideas agreed for later. The planned tooling order is in [SPEC.md, section 9](../SPEC.md#9-tooling).

## AI advisory check of sentences

The consistency check compares step ids only. It does not see whether a sentence tells the
truth about its step, so `Send the customer a gift. step..payment` passes.

- An optional AI pass reads each sentence next to the step it is tagged with and points out
  sentences that do not match what the step does.
- Its results are advisory warnings and never change the exit code, because the model can be
  wrong and must not decide whether a build passes.
- LLM calls go through ClaudePool.
- Separate extension with its own scenarios and review, after the skeleton filling skill.

## Compare the block a step lies in

Moving a line by a whole level keeps the syntax valid but changes the meaning, for example a
step moves out of its `IF`. The text alone cannot show it, and the consistency check compares
step ids only, so both versions pass.

- The check also compares the block each step lies in (condition, loop, parallel branch) with
  the definition and reports a step that lies elsewhere.
- It waits until FlowGate has a settled notation of conditions and loops in the JSON
  definition, because the minimal contract carries only the ids of the flow and its steps.
- Separate extension with its own scenarios and review.
