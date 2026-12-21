---
kind: CompatibilityRule
entryId: click.9
scope: Global
title: click.9
---

## Description
A guarded woman meets a patient man.

## Source
- generated: B-193-DESIGN-SPEC.md (section 6 click.9)

## Payload
```json
{"applies":"agent(a).disposition.boundaryFirmness \u003E= 60 and agent(b).drive.pursuit \u003C= 40","effects":[{"dimension":"trust","amount":"(agent(a).disposition.boundaryFirmness \u002B (100 - agent(b).drive.pursuit) \u002B agent(b).disposition.warmth) / 15"}]}
```
