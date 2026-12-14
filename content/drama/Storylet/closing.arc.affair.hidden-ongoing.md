---
kind: Storylet
entryId: closing.arc.affair.hidden-ongoing
scope: Global
title: Hidden and ongoing
---

## Description
It keeps going in the gaps of ordinary life, unseen and unconfessed.

## Source
- generated: B-193-DESIGN-SPEC.md (section 7.2 arc.affair:hidden-ongoing)

## Payload
```json
{"initiator": {"role": null, "world": true}, "intention": null, "roles": [{"name": "wife", "eligibility": "true", "renders": true, "order": 0}, {"name": "other", "eligibility": "true", "renders": true, "order": 1}, {"name": "husband", "eligibility": "true", "renders": true, "order": 2}], "preconditions": "exists(fact('intimacy-step', {a: wife, b: other}))", "interest": "1", "tags": ["content:closing", "closing:hidden-ongoing"], "checks": [], "effects": ["move_to('other', 'wife')", "move_to('husband', 'wife')"], "contract": {"mustInclude": ["It keeps going in the gaps of ordinary life, unseen and unconfessed."], "mustNot": [], "stopCondition": "Stop when the closing is told.", "covertActions": []}, "tempo": "tempo.linger", "duration": {"min": 10, "max": 20}, "gap": {"min": 0, "max": 0}, "intensityBand": {"min": 1, "max": 5}, "cooldown": {"minutes": null, "steps": 1, "scope": "Storylet"}, "milestones": []}
```
