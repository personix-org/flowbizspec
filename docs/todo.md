---
title: FlowBizSpec — Todo
status: active
language: en
created: 2026-12-21
updated: 2026-12-25
---

# Todo

Ideas agreed for later. The order of work is in [plan.md](plan.md).

## AI advisory check of sentences

The consistency check compares graphs, not the meaning of sentences. It does not see whether a sentence tells the
truth about its step, so `Send the customer a gift. step..payment` passes.

- An optional AI pass reads each sentence next to the step it is tagged with and points out
  sentences that do not match what the step does.
- Its results are advisory warnings and never change the exit code, because the model can be
  wrong and must not decide whether a build passes.
- LLM calls go through ClaudePool.
- Separate extension with its own scenarios and review, after the skeleton filling skill.
