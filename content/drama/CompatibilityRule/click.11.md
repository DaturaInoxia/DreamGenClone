---
kind: CompatibilityRule
entryId: click.11
scope: Global
title: click.11
---

## Description
Libido match.

## Source
- generated: B-193-DESIGN-SPEC.md (section 6 click.11)

## Payload
```json
{"applies":"agent(a).sex.libido \u003E= 0 and agent(b).sex.libido \u003E= 0","effects":[{"dimension":"attraction","amount":"(100 - abs(agent(a).sex.libido - agent(b).sex.libido)) / 10"}]}
```
