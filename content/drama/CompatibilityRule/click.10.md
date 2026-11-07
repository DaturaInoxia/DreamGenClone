---
kind: CompatibilityRule
entryId: click.10
scope: Global
title: click.10
---

## Description
Nurture meets vulnerability.

## Source
- generated: B-193-DESIGN-SPEC.md (section 6 click.10)

## Payload
```json
{"applies":"agent(a).disposition.warmth \u003E= 50 and agent(b).need.validation \u003E= 50","effects":[{"dimension":"closeness","amount":"(agent(a).disposition.warmth \u002B agent(b).need.validation) / 20"}]}
```
