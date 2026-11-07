---
kind: CompatibilityRule
entryId: click.8
scope: Global
title: click.8
---

## Description
A guarded woman meets a pushy man.

## Source
- generated: B-193-DESIGN-SPEC.md (section 6 click.8)

## Payload
```json
{"applies":"agent(a).disposition.boundaryFirmness \u003E= 60 and agent(b).drive.pursuit \u003E= 60","effects":[{"dimension":"resentment","amount":"(agent(a).disposition.boundaryFirmness \u002B agent(b).drive.pursuit) / 40"}]}
```
