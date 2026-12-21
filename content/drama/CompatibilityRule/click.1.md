---
kind: CompatibilityRule
entryId: click.1
scope: Global
title: click.1
---

## Description
Her attention need meets his attentiveness.

## Source
- generated: B-193-DESIGN-SPEC.md (section 6 click.1)

## Payload
```json
{"applies":"agent(a).need.attention \u003E 0 and agent(b).disposition.attentiveness \u003E 0","effects":[{"dimension":"attraction","amount":"(agent(a).need.attention * agent(b).disposition.attentiveness) / 500"}]}
```
