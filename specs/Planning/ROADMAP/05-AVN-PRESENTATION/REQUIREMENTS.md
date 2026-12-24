# Requirements — Leg 5: AVN Presentation & Playback (the end goal)

**Source:** operator requirements, stated 2026-12-22: *"This leads to the final AVN production stage where
the user only has to accept and order the text, images, audio and video so it can be played as an AVN type
content."* These are **goals the product must meet**, not implementation tasks. Requirement text is the
authority; linked files are **reference material only**.

---

## REQ-P1 — Accept-and-order presentation stage (the end goal)

The final production stage: the user **only has to accept and order** the produced assets — **text, images,
audio, and video** — and the result **plays as AVN-type content**. The user's job at this stage is selection
and sequencing; every asset they arrange was produced upstream (legs 1–4) with minimal involvement
(REQ-N15 emission, REQ-I1/A1/V1 hands-off posture).

This closes the loop the roadmap exists for: roleplay session → narrative engine → beats → production data →
rendered assets → **ordered, playable AVN**.

Reference material:
- `../B-101-story-presentation-timeline/` — the full designed leg for this stage: select production records
  and approved assets, add presentation timing/transitions, publish an immutable manifest, and play it
  **without model calls**. State: `designed` (~Aug 2026), zero implementation; written against the legacy RP
  model, so its input keying must be reconciled forward against the Drama engine and B-173 clock semantics
  (see `DIGEST.md`).
- `../multimodal-production-program-roadmap.md` — the two-product framing this requirement realizes:
  production (legs 1–4) and presentation (this leg) stay separate; playback never calls a model.
- `REQ-N15` / `REQ-I1` / `REQ-A1` / `REQ-V1` — the upstream obligations that make "only accept and order"
  possible: the assets and their provenance must exist and be reviewable before this stage is reachable.

**Open scope note (D-RM-1, not resolved by this requirement):** "played as AVN type content" states the goal
but not the delivery form — in-app Visual Novel player (B-101's model), exported video file (leg 4's output),
or both. The requirement is recorded as stated; the operator rules D-RM-1 at design time.

Gaps: no implementation exists; the accept/order UI, the ordering/timing model, and the manifest format for
Drama-era assets are undesigned; B-101's pre-Drama data model needs a forward reconciliation pass.

---

## Coverage snapshot (for the roadmap, not a verdict)

| Req | Existing backing | Status signal |
|---|---|---|
| P1 | B-101 full design (manifest/playback/no-model-calls); upstream obligations stated | zero implementation; delivery form open (D-RM-1); B-101 needs re-baselining against Drama semantics |