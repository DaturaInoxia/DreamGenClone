# Pose prompt vocabulary — the all-fours family and the bent-over standing poses

Ready-to-paste wording for a woman on hands and knees, on her chest with her hips high, and standing bent
over. One subject, one person per frame, full body.

Two dialects, because the model decides the shape of the prompt more than the pose does:

- **§3 — house format** for the tag models (SDXL, Illustrious, Pony). One sentence of comma-chained clauses
  plus a style tail.
- **§4 — Qwen-Image-2.1 long form.** One paragraph of ~20 sentences that decomposes the pose body part by
  body part, with no style tail at all. The tail in §3 is *forbidden* on this path.

Read §1 first either way — the geometric rules apply to both.

---

## 1. Why the prompt you have does not work

### 1.1 A horizontal body on a square canvas gets cropped

A quadruped pose is wider than it is tall — roughly 1.6:1. On a `1024x1024` canvas the model fits the torso
and the frame cuts the hands and the feet, and it does that before any wording is read. The wording cannot
argue with the canvas. Use a landscape canvas (`1216x832`, `1344x768`, or the API's `2688*1536`) for every
pose in this family that has the body horizontal, and say `entire body from head to feet inside the frame` in
the prompt.

This is also the usual explanation for "it leaves out limbs": the limbs exist and were rendered outside the
crop.

### 1.2 `on all fours` is one opaque phrase, and `doggy position` is not geometry at all

`on all fours` is a single concept to the text encoder. It does not decompose into two hands down, two knees
down, hips up, back in a particular curve, because nothing in the phrase says which of those it means. The
model fills the gap with its most common prior: a compressed crouch, head up, hips level with the shoulders.

`doggy position` is worse: it is a scene prior, not a body configuration. It pulls a second person, a bed, a
camera angle and a crop of the thighs, and it carries no answer at all to "where are the elbows". Take the
word out of the pose clause. If the connotation is wanted, it belongs in a setting clause, never in the
geometry clause.

The replacement is the same information spread over four kinds of clause, in this order:

1. **Contact points** — what touches the floor, in body order from the head end.
2. **Pelvis and spine** — where the hips are relative to the knees and shoulders, and which way the spine
   curves.
3. **One clause per limb**, each anchored to a joint.
4. **Head**, then **the shot**.

### 1.3 `arched` is ambiguous, and `chest on the floor` plus `back arched` contradict each other

`back arched` can mean the lumbar curve sagging (belly down, tailbone up) or the spine bowing up toward the
ceiling (cat). Both are called "arched" in ordinary speech, so a prompt that says only `back arched` gets
whichever the model prefers, and re-rolls alternate.

And `chest on the floor` with `back arched` is two different shapes unless the arch is named as the segment
that still arches. In the pose you are after, the chest is flat, the lower back is arched, and the hips are
high — so say exactly that and only that:

```
chest and ribcage flat on the floor, lower back arched so the tailbone lifts, hips high above her knees
```

Describe by assertion. Do not write `not child's pose` — the API profiles in
`ImageCompilerProfileRepository` forbid negation tokens, and local models attend to the noun they were told
to avoid.

### 1.4 The pose you want is not `all fours`, it is a different pose with a different name

"On hands and knees with the chest on the floor and the hips high" is **puppy pose** (anahatasana, "melting
heart"). It is a kneeling backbend: the contact points are arms, chest, and knees — not hands held vertically.
Calling it a variant of all fours is what makes the two shapes fight in the prompt.

### 1.5 The reference skeleton contains no such pose, and two of them contain no arm

Every one of the twelve poses in `pose-packs/openpose-nsfw/NSFW_all_fours` has the nose above the shoulder
line (measured: 117/195, 133/198, 184/312, … — nose always the smaller y, i.e. higher in frame). Every one
is a head-up crouch. **There is no chest-on-the-floor pose in that pack at all**, so conditioning on those
skeletons and asking for puppy pose asks the model to contradict its own reference.

Two are also incomplete: `NSFW_all_fours006` has `l_wrist` at confidence 0.00 and `NSFW_all_fours010` has
both `r_elbow` and `r_wrist` at 0.00. A missing joint is a limb the model has to invent. No wording supplies
it — the same finding as `specs/image-generator-tests/pose-library-all-fours/README.md` §"The canned-prompt
question", where the two poses wording could not move were exactly 006 and 010.

### 1.6 Geometry first — what the body can actually reach

Take a 165 cm woman, arms straight, palms flat, knees on the floor:

| Measurement | Value |
|---|---|
| Shoulder to wrist | ≈ 54 cm (0.33 × stature) |
| Wrist joint above the floor, palm flat | ≈ 3 cm |
| **Shoulder height, arms vertical** | **≈ 57 cm** |
| Hip to knee | ≈ 40 cm (0.245 × stature) |
| Knee joint above the floor, kneeling | ≈ 5 cm |
| **Hip height, thighs vertical** | **≈ 45 cm** |

The arm is simply longer than the thigh — that is the whole argument, and it needs no percentile tables. So:

**1. With straight arms the back is never horizontal.** The shoulders sit ~12 cm higher than the hips and the
back slopes down toward them. "Flat back" is a yoga *cue* meaning *don't round it*, not a measurement; in a
prompt it fights `arms straight and vertical`. Say `her back straight, her shoulders a little higher than her
hips` and the model has one consistent shape. A genuinely horizontal back needs the hands forward and the
chest down — that is 3.4, not 3.1.

**2. `hips higher than her shoulders` needs the shoulders below hip height (< 45 cm).** With `hands directly
under her shoulders` that cannot happen at any stature. Hands in front of the shoulders (3.4) or chest on the
floor (3.5) is the only route.

**3. Arching does not raise the hip joint.** It rotates the pelvis — tailbone up, belly down — which changes
the silhouette and nothing about the height. "Ass high" in a straight-armed pose is an arch-and-camera read.

**4. `elbows directly under her shoulders` is true only when the chest is LIFTED** — sphinx, forearm plank,
where the 32 cm upper arm stands vertically and holds the chest up. With the chest *on* the floor the shoulder
is only ≈ 8 cm up, so a 32 cm upper arm pointing straight down would end below the floor: the elbow sits
≈ 30 cm in *front* of the shoulder (3.5, 3.6).

**5. With the knees on the floor the hips top out at ≈ 45 cm** — one thigh length above the knee joint.

**6. Relational anchors survive every body proportion; degrees do not.** `her shoulders above her knees` is
checkable. `her torso at forty-five degrees` is a number no model can verify and no two bodies satisfy alike.

The clause audit, for when you write your own:

| Clause | Physically true when |
|---|---|
| `her back flat` | never with straight vertical arms — use `back straight, shoulders a little higher than her hips` |
| `hips higher than her shoulders` | the chest is down, or the elbows are bent — never on straight arms with hands under the shoulders |
| `hips level with her shoulders` | the hands are well in front of the shoulders, so the chest is down (3.4) |
| `elbows directly under her shoulders` | the chest is lifted: sphinx, forearm plank |
| `elbows in front of her shoulders` | the chest is on or near the floor: puppy |
| `thighs vertical, knees under her hips` | hips at their maximum, one thigh length above the floor |
| `hands directly under her shoulders, arms straight` | shoulders ≈ 57 cm, hips ≈ 45 cm — hips cannot be higher |
| `hands in front of her shoulders` | the shoulders drop, which is what makes high hips possible at all |
| `shins flat pointing back` | knees on the floor, feet behind |
| `tops of her feet on the floor` | hips and legs flat, lying prone |
| `hands flat beside her feet` | knees bent, or the back rounded, or the hands slightly forward |
| `back arched` | never alone — say belly down or spine up |

---

## 2. Limb locks

Fragments that stop a limb from being dropped or fused.

| Problem | Fragment |
|---|---|
| A limb going missing entirely | `both arms visible, both legs visible, nothing cropped` |
| A limb behind the body in profile | `her far arm visible behind her near arm, her far leg visible behind her near leg` |
| A limb merging into the floor or the torso | `arms separated from her torso, elbows clear of her ribs, knees clear of her hands` |
| Hands read as stumps | `hands flat with all fingers spread on the floor` |
| An arm bending the wrong way | `arms straight, elbows not bent` (or `elbows bent at a right angle, forearms flat`) |
| Extra limbs | negative prompt only — see §6 |

In a true left profile the far arm and far leg *are* physically hidden behind the near ones. That is correct
anatomy and it reads as a missing limb, so state it positively rather than leaving the model to choose
between occlusion and deletion.

---

## 3. House-format prompts — SDXL / Illustrious / Pony

Complete strings in the app's stored-pose format, so they can be dropped into a pose card's prompt box:

```
A full-body photograph of <subject>, <pose clauses>, natural skin texture, photorealistic, plain studio background, 85mm.
```

`<subject>` is `a naked woman` (an NSFW pack) or `a woman in a plain grey sweater and dark trousers`.
`seen from the side` is the neutral default; swap it for `seen from the side, her left side toward the camera`
for the left profile. In this codebase `ProfileLeft` means the **subject's** left toward the camera
(`PoseFacingDirection`), not the viewer's — a mirrored reference is the one failure nobody notices.

**Do not use these on Qwen.** The tail is forbidden there; see §4.

### 3.1 `tabletop` — hands and knees, back straight (the neutral one)

> A full-body photograph of <subject> on both hands and both knees, her back straight and sloping gently down
> from her shoulders to her hips, her shoulders a little higher than her hips and directly above her hands,
> both arms straight and vertical with her hands planted flat on the floor shoulder-width apart, both thighs
> vertical with her knees on the floor hip-width apart and her shins flat pointing back, her head up and
> looking forward, seen from the side, entire body from head to feet inside the frame, natural skin texture,
> photorealistic, plain studio background, 85mm.

A horizontal back is a different pose: it needs the hands forward and the chest down (3.4). Asking for both
`arms straight and vertical` and `back flat` is asking the model to break one of them.

### 3.2 `arch-high-hips` — back sagging, belly down, tailbone up (the "doggy" shape)

Her shoulders are ~12 cm above her hips here — true geometry, not a compromise. The "ass high" read comes from
the deep lumbar arch, the lifted tailbone, and a camera down at hip level. Asking for the hips above the
shoulders makes the model bend an elbow, sink the chest or grow a second torso, which is what "mangled" looks
like.

> A full-body photograph of <subject> on both hands and both knees with both arms straight and vertical, her
> hands planted flat on the floor under her shoulders, her knees under her hips and her hips pushed back over
> them, her lower back in a deep arch so her belly drops toward the floor and her tailbone lifts, her head
> lifted and looking forward, seen from the side, camera low at the level of her hips, entire body from head
> to feet inside the frame, natural skin texture, photorealistic, plain studio background, 85mm.

If the picture in your head has the hips clearly *above* the shoulders, her chest is down — 3.4 or 3.5.

### 3.3 `round-head-down` — cat, back bowed up, head tucked

> A full-body photograph of <subject> on both hands and both knees with her back bowed up toward the ceiling,
> her shoulders and hips drawn toward each other, her head tucked down between her arms, both arms straight
> with her hands planted flat on the floor under her shoulders, her knees on the floor hip-width apart with
> her shins flat pointing back, seen from the side, entire body from head to feet inside the frame, natural
> skin texture, photorealistic, plain studio background, 85mm.

### 3.4 `sloped` — hands down, chest near the floor, hips high, back slanting up

The halfway shape, and the only straight-armed one where the hips really are above the shoulders. The arms
angle forward rather than standing vertical — that forward reach is what drops the shoulders, and it is the
clause most prompts for this shape leave out.

> A full-body photograph of <subject> on both hands and both knees with her chest lowered close to the floor
> and her hips raised high above her shoulders, so her back slants upward from her shoulders to her hips, her
> thighs vertical and her knees on the floor under her hips with her shins flat pointing back, her arms
> straight and angled forward so her hands rest flat on the floor well in front of her shoulders, her head
> lowered and looking forward along the floor, seen from the side, entire body from head to feet inside the
> frame, natural skin texture, photorealistic, plain studio background, 85mm.

### 3.5 `puppy` — chest and arms on the floor, hips high (the one you could not get)

The clauses that carry it: `thighs vertical`, `hips directly above her knees`, `chest and ribcage flat on the
floor`, `arms stretched forward past her head`, `elbows in front of her shoulders`. Drop one and it collapses
into a neighbour — hips drift back to the heels → child's pose (3.7); forearms tuck under the chest and elbows
come back under the shoulders → sphinx (3.6); arms lift the chest → the sloped pose (3.4).

> A full-body photograph of <subject> kneeling with her thighs vertical and her hips stacked directly above
> her knees, her torso lowered until her chest and ribcage rest flat on the floor, both arms stretched
> forward along the floor past her head with her palms flat, her forearms resting on the floor and her elbows
> in front of her shoulders, her lower back arched and her tailbone lifted so her hips stay high above her
> knees, one cheek resting on the floor between her upper arms, seen from the side, her far arm visible
> behind her near arm, entire body from head to feet inside the frame, natural skin texture, photorealistic,
> plain studio background, 85mm.

### 3.6 `sphinx` — forearms down, chest lifted, hips low

> A full-body photograph of <subject> lying face down with her hips and her legs flat on the floor, propped
> up on both forearms with her elbows directly under her shoulders and her upper arms vertical, her forearms
> flat on the floor, her chest lifted and her shoulders drawn back, her head up, her legs extended straight
> behind her with the tops of her feet on the floor, seen from the side, entire body from head to feet inside
> the frame, natural skin texture, photorealistic, plain studio background, 85mm.

This is the one pose in the family where `elbows directly under her shoulders` is correct, precisely because
the chest is up.

### 3.7 `childs` — hips back on the heels, arms forward

> A full-body photograph of <subject> kneeling with her knees apart and her hips sitting back on her heels,
> her torso folded forward between her thighs, her chest and forehead resting on the floor, both arms
> extended straight forward with her palms flat on the floor, her back long, her hips low, seen from the
> side, entire body from head to feet inside the frame, natural skin texture, photorealistic, plain studio
> background, 85mm.

### 3.8 `stand-hands-knees` — standing, bent forward, hands on the knees

No degree in this one: `her shoulders above her knees` is the relation that holds, and at forty-five degrees
the hands cannot reach the knees with straight arms at all.

> A full-body photograph of <subject> standing with her feet shoulder-width apart and her knees slightly
> bent, bent forward at the hips with her hips pushed back and her back flat, her shoulders above her knees,
> both hands resting on her knees with her arms nearly straight, her head up and looking forward, seen from
> the side, entire body from head to feet inside the frame, natural skin texture, photorealistic, plain
> studio background, 85mm.

### 3.9 `stand-hands-floor-straight` — forward fold, legs straight, hands on the floor

> A full-body photograph of <subject> standing with her legs straight and her feet apart, folded forward at
> the hips with her torso hanging down over her legs, her back rounded and her head hanging, both hands
> planted flat on the floor just in front of her feet, her arms straight, seen from the side, entire body
> from head to feet inside the frame, natural skin texture, photorealistic, plain studio background, 85mm.

`Just in front of her feet`, not `beside` them: with locked knees and straight arms the hands land forward of
the feet, never in line with them.

### 3.10 `stand-hands-floor-bent` — knees bent, hips back, hands on the floor

> A full-body photograph of <subject> standing with her knees bent and her hips pushed back, her torso folded
> forward over her thighs until her chest is close to her knees, both arms hanging straight down with her
> palms flat on the floor in front of her feet, her head hanging, seen from the side, entire body from head
> to feet inside the frame, natural skin texture, photorealistic, plain studio background, 85mm.

---

## 4. Qwen-Image-2.1 — the long-form dialect

### 4.1 What the sources say, and where they disagree

**The model's own prompt rewriter** — vendored byte-exact at
`helpers/qwen-prompt-enhancer/prompts/system_prompt_t2i.txt`, pinned at `QwenLM/Qwen-Image-2.1` commit
`7307809`. Eight fixed steps. The output is **one paragraph of about twenty sentences, 400–500 words**,
written as *an observer describing a photograph that already exists*: the opening sentence names medium,
style, subject and background; the frame is then walked (background first, then left → centre → right); the
lighting gets a sentence of its own; exactly one closing whole-frame sentence covers composition, palette and
mood. **The aspect ratio lives in a separate `wh_ratio` field and never appears in the prompt.** Quality
boosters are forbidden by name: "masterpiece", "8K", "highly detailed", "award-winning".

**The app's own Qwen contract** (`SceneImageCompilerSystemPrompts.Qwen21Beat`, lines 204–242) is that shape,
and three of its rules are the whole answer to the limb problem:

- "Give the pose and what each part of the body is doing — **which limb touches what, in which direction, at
  what height**."
- "**A contact is a sentence, not a noun phrase** … Never make a body part the subject of the sentence."
- "**Decompose the pose: one clause per body part** (torso, hips, forearms, hands, knees, feet). A summary
  such as 'bending over' alone does not tell the image model where anything is."

It also forbids by name: `35mm`, `natural skin texture`, `shallow depth of field`, `film grain`,
"masterpiece", "highly detailed", "8K", any ratio or resolution, and any comma-separated tag list.

**So the §3 tail is not optional styling on this path — it is a banned token.** `natural skin texture,
photorealistic, plain studio background, 85mm` is an SDXL idiom. Keep §3 for SDXL/Illustrious/Pony, use §4
for Qwen.

**The API adds hard numbers and two levers the prose rules never mention**
([Alibaba Cloud, Qwen-Image API reference](https://www.alibabacloud.com/help/en/model-studio/qwen-image-api)):

| Limit | Value |
|---|---|
| Prompt tokens, `qwen-image-2.0` series | 1,300 — excess is **silently truncated** |
| Prompt tokens, other Qwen-Image models | 800 |
| `negative_prompt` | exists, ≤ 500 characters |
| `size` | separate parameter, e.g. `2688*1536` |
| `prompt_extend` | **default `true`** — the model rewrites your prompt and *adds detail* |

Two levers follow:

1. **`prompt_extend: false` when the pose must survive.** With it on, the vendor's rewriter is free to add a
   limb, a prop or a second figure — it is a prompt *rewriter* with a mandate to invent the frame. With it off
   you get exactly what you wrote, which is what a decomposed pose needs.
2. **`negative_prompt` exists here, and the vendor's own example is `distorted limbs, malformed fingers`.**
   I was wrong to tell you Qwen takes no negative: what does not work is negation *inside* the positive
   prompt. See §6.

Budget in this app: `profile-qwen-image-2-1` is **120–3,400 characters, 700 max tokens**, cfg 1.0,
euler/simple. 400–500 words ≈ 2,400–3,000 characters ≈ 600–700 tokens — the vendor target fits the cap, but
not with room to spare. Put the pose first and let setting and light take what is left.

One caution on sourcing: the Model Studio *text-to-image prompt guide*
([link](https://www.alibabacloud.com/help/en/model-studio/text-to-image-prompt)) teaches a keyword formula —
`Subject + Setting + Style + Camera + Atmosphere + Detail modifiers` — with `4K`, `8K` and `best quality` in
its own examples. That page documents **Wan V2**, not Qwen-Image, and the 2.1 rewriter forbids exactly those
tokens. For Qwen-Image-2.1 the rewriter's rules are the closer authority, and they are what this repo already
implements.

### 4.2 The scaffold

Seven parts, assembled in this order. Only part 4 changes between poses.

**1. Opening** — one sentence, ~20 words, medium + subject + view.
> A photorealistic photograph of a single nude adult woman ⟨the pose in five words⟩, seen from her left side
> at the height of her hips.

**2. Placement** — where she sits in the frame, and that nothing is cut off.
> She fills the middle of the frame from the left third to the right third, with a hand's width of empty floor
> above her and a strip of floor below her, and the whole of her from the crown of her head to her heels
> inside the picture.

**3. Distance and camera** — the fact that decides whether the pose reads.
> The camera is close to the floor and level with her hips.

**4. Pose block** — see 4.4. Five to nine sentences, one per body part, each stating contact, direction and
height. This is the only part that changes.

**5. Surface** — nude, and observable surface only. Keep it MATTE: a sheen on skin, and the
"highlight" that produces one, are what make a render look oiled rather than lit.
> She is nude, her skin pale and cool and matte, the light lying evenly across her shoulders and the backs
> of her thighs.

**6. Setting and light** — one sentence of setting, then one of light with source, direction and shadow.
> The floor is seamless pale grey, matte and faintly scuffed, and the wall behind her is the same grey one
> shade deeper, entirely empty, with nobody else in the frame.
> One large soft light sits high on her left, laying soft even light along her flank and the top of
> her hip and dropping a soft-edged shadow of her body onto the floor in front of her.

**7. Closing** — exactly one whole-frame sentence.
> The composition is low, wide and still, hung on the long slide of her back, its greys close and its mood
> calm and clinical.

That is 13 sentences with a short pose block and 17 with a long one. The vendor says about twenty and also
says a single quiet subject runs shorter, so this is inside the contract; add distance, texture and shadow
detail before you add a second object.

### 4.3 A worked example — `puppy`, left profile

> A photorealistic photograph of a single nude adult woman kneeling with her chest on the floor and her hips
> raised, seen from her left side at the height of her hips. She fills the middle of the frame from the left
> third to the right third, with a hand's width of empty floor above her raised hips and a strip of floor
> below her chest, and the whole of her from the crown of her head to the backs of her heels inside the
> picture. The camera is close to the floor and level with her hips, so her hips sit near the top of the
> frame and her chest near the bottom. Her weight is on her knees, her chest and her forearms. Her knees rest
> on the floor directly beneath her hips, hip-width apart, and her thighs stand vertical from the floor to
> her pelvis. Her shins lie flat along the floor behind her knees, the tops of her feet turned down and her
> toes pointing away from the camera. Her torso drops forward and down between her thighs until her chest and
> ribcage lie flat on the floor, so her breasts are pressed under her. Both arms stretch forward along the
> floor past her head, the palms flat and the fingers spread, and her elbows rest on the floor well in front
> of her shoulders rather than beneath them. Her far arm lies parallel to the near one, visible beyond it.
> Her lower back arches so the small of her back dips low and her tailbone tilts up, which holds her hips
> higher than her shoulders by most of the length of her thighs. Her shoulder blades stand up either side of
> her spine and the long muscle of her back runs unbroken from her tailbone to her neck. Her neck lengthens
> along the floor and one cheek rests on it between her upper arms, her face turned three-quarters toward the
> camera so one eye shows under her brow. Her hair spills forward past her cheek and pools on the floor
> beside her temple. She is nude, her skin pale and cool and matte, the light lying evenly along her flank
> and the rise of her hip. The floor is seamless pale grey, matte and faintly scuffed, and the wall behind
> her is the same grey one shade deeper, entirely empty, with nobody else in the frame. One large soft light
> sits high on her left, laying soft even light along her flank, the top of her raised hip and the curve of
> her shoulder, and dropping a soft-edged shadow of her body onto the floor in front of her chest. The
> composition is low, wide and still, hung on the long slide of her back from her lifted hips down to her
> flat chest, its greys close and its mood calm and clinical.

Eighteen sentences, ~2,600 characters, no tail, no ratio, no booster.

### 4.4 Pose blocks

Drop one in at part 4. Each states contact, direction and height for every loaded part, and nothing else.

**`tabletop`**
> Her weight is on both hands and both knees. Her knees rest on the floor directly under her hips, hip-width
> apart, and her shins lie flat along the floor behind them with the tops of her feet turned down. Her thighs
> are vertical, rising straight from the floor to her pelvis. Both arms are straight and vertical,
> shoulder-width apart, the palms flat and the fingers spread, with her wrists directly under her shoulders.
> Her back is straight and unrounded and slopes gently down from her shoulders to her hips, because her arms
> are longer than her thighs. Her neck lengthens forward and her head is up, her chin level and her gaze
> forward.

**`arch-high-hips`**
> Her weight is on both hands and both knees. Her knees rest on the floor directly under her hips, hip-width
> apart, her shins flat behind them with the tops of her feet turned down, and her thighs stand vertical to
> her pelvis. Both arms are straight and vertical with the palms flat and the wrists directly under her
> shoulders. Her lower back is deeply arched: the small of her back dips toward the floor, her belly hangs
> toward it, and her tailbone tilts up so the rise of her hips stands above the straight line of her spine.
> Her head is lifted and her neck is long, her chin up and her gaze forward.

**`round-head-down`**
> Her weight is on both hands and both knees, with her knees under her hips and her shins flat behind them,
> the tops of her feet turned down. Both arms are straight with the palms flat and the wrists under her
> shoulders. Her back is rounded up toward the ceiling, the highest point of the curve between her shoulder
> blades, and her shoulders and her pelvis are drawn toward each other so the curve closes at both ends. Her
> head is tucked down between her upper arms, chin toward her chest, the crown of her head toward the camera.

**`sloped`**
> Her weight is on both hands and both knees, and her chest hangs only a hand's width above the floor. Her
> knees rest under her hips with her shins flat behind them, and her thighs are vertical. Both arms are
> straight and angled forward, the palms flat on the floor well in front of her shoulders, so her shoulders
> sit lower than her hips and her back slants upward from her shoulders to her raised hips. Her head hangs
> low, her face turned along the floor toward the camera.

**`sphinx`**
> Her hips and her legs lie flat on the floor. Both forearms rest flat and shoulder-width apart with the
> elbows directly under her shoulders and the upper arms vertical, taking her weight. Her chest is lifted
> clear of the floor, her shoulders drawn back and down, her head up. Her legs extend straight behind her,
> hip-width apart, the tops of her feet flat on the floor.

**`childs`**
> Her knees are apart on the floor and her hips sit back on her heels, so her pelvis is low and her thighs
> fold under her torso. Her torso is folded forward between her knees until her chest and her forehead rest
> on the floor. Both arms stretch forward with the palms flat and the elbows straight, and the line of her
> back runs long and flat from her hips to her shoulders.

**`stand-hands-knees`**
> She stands with her feet a little more than hip-width apart and her knees softly bent. She is hinged
> forward at the hips with her pelvis pushed back, so her torso leans forward over her thighs. Her back is
> straight and unrounded and her shoulders sit above her knees. Both hands rest on her knees, the fingers
> spread over the kneecaps, her arms nearly straight. Her head is up and her gaze is forward.

**`stand-hands-floor-straight`**
> She stands with her legs locked straight and her feet a little apart. She is folded forward at the hips
> with her torso hanging down over her legs, her back rounded and her head hanging, her hair falling toward
> the floor. Both arms hang straight and the palms rest flat on the floor just in front of her toes, the
> fingers spread.

**`stand-hands-floor-bent`**
> She stands with her knees deeply bent and her pelvis pushed back behind her heels. Her torso is folded
> forward over her thighs until her chest comes close to her knees. Both arms hang straight down from her
> shoulders and the palms rest flat on the floor in front of her feet, her head hanging between her arms.

---

## 5. One page of the clauses

| Element | Phrasings that work | Watch for |
|---|---|---|
| Support | `on both hands and both knees` · `forearms flat on the floor` · `chest and ribcage flat on the floor` · `hips and legs flat on the floor` · `palms flat` | `forearms flat` and `chest flat` compete with sphinx's lifted chest |
| Pelvis | `hips stacked directly above her knees` · `hips pushed back over her knees` · `hips sitting back on her heels` · `tailbone lifted` · `thighs vertical` | `hips level with her shoulders` or higher — only with the chest down |
| Spine | `back straight` · `lower back arched so her belly drops and her tailbone lifts` · `back bowed up toward the ceiling` · `back slanting upward from her shoulders to her hips` · `folded forward at the hips` | `arched` alone — always say which way; `flat` with straight arms |
| Arms | `arms straight, elbows not bent` · `elbows bent at a right angle, forearms flat` · `elbows directly under her shoulders` (chest up only) · `elbows in front of her shoulders` (chest down) · `arms angled forward` | mixing the two elbow anchors |
| Legs | `knees on the floor hip-width apart` · `shins flat pointing back` · `legs extended straight behind her` · `tops of her feet on the floor` | hips above one thigh length |
| Head | `head up and looking forward` · `head lowered, looking along the floor` · `one cheek resting on the floor` · `head hanging` | `head up` inside a deep fold |
| Shot | `seen from the side` · `her left side toward the camera` · `camera at the level of her hips` · `entire body from head to feet inside the frame` | `eye level` on a floor pose is a high angle |

`bent at the hips` is not `bent at the waist` — the first is a hip hinge and gives a straight back, the second
rounds it.

---

## 6. Negative prompt

**Qwen API route:** `negative_prompt` exists (≤ 500 characters). The vendor's own example is about limbs, and
it is a reasonable default:

```
Low resolution, low quality, distorted limbs, malformed fingers, extra limbs, missing limb, fused limbs,
oversaturated colors, wax-figure appearance, lack of facial detail, chaotic composition, two people
```

**SDXL / Illustrious / Pony:** same content, tag-shaped:

```
extra limbs, missing arm, missing leg, fused limbs, merged knees, extra fingers, deformed hands,
hands cropped, feet cropped, out of frame, two people, duplicated body, twisted spine, floating limbs,
elongated neck, distorted anatomy, child, teenager, young
```

`child, teenager, young` belongs in the negative on every NSFW render as a matter of course.

**FLUX and the API profiles in `ImageCompilerProfileRepository`:** no negative. Those rows declare
`Negative = string.Empty`, and their `ForbiddenTokensJson` includes `negation` — write the affirmation instead.

---

## 7. Model syntax

- **Qwen-Image-2.1** — §4. One paragraph, ~20 sentences, no tail, no ratio, no boosters, `prompt_extend`
  off when the pose must survive.
- **FLUX** — natural-language sentences; no negatives, no weights, no tag lists. The §4 scaffold works here
  too; drop the ratio and the boosters as well.
- **SDXL / Illustrious** — the pose must land inside the first 75 tokens; everything up to `seen from the
  side` fits, and the tail beyond it is decoration. Weight the two or three clauses that carry the shape:
  `(thighs vertical:1.2)`, `(forearms flat, elbows forward:1.3)`.
- **Pony** — booru tags, denser per token: `1girl, solo, all fours, on stomach, arched back, ass up,
  forearms on floor, from side, full body`, then the score tags.
- **Anime checkpoints** — drop `natural skin texture, photorealistic` and the studio/85mm tail entirely.

---

## 8. Where these words live in this app

`PoseMetadataPrompt.Compose` builds a pose's prompt from four fields only — stance, direction, camera,
rating — and its all-fours branch is the single clause `on all fours` (line 197). Every pose in the pack
therefore gets the identical sentence, and none of the differences above can be expressed there. That is by
design: the skeleton was meant to carry geometry, and the words only for the two things a flat skeleton
cannot say.

Per-pose wording is already supported and is the intended place for this. The prompt is **stored**, and
`SetPosePromptAsync` writes the operator's own words verbatim and marks the row operator-edited, so an inline
metadata edit will not recompose over it (`PoseMetadataPrompt.IsComposedFor` decides ownership). Paste 3.5 or
the §4.3 paragraph into the pose card and it stays.

Which one depends on the model. §3's tail is right for the tag models and *wrong* for Qwen — the Qwen profile
row's `ForbiddenTokensJson` and `Qwen21Beat` both refuse those tokens, so a §3 string pasted onto a Qwen card
is a contract violation, not just a style choice.

If you want these shapes producible *automatically* rather than per card, the composer needs a field it does
not have — a per-pose declared prompt clause in `pack.json`, or a `PoseStance` value per sub-pose
(`AllFoursChestDown`, `StandingHandsOnFloor`). That is a schema change; the ownership rule in
`IsComposedFor` would have to be revisited at the same time, or every stored operator prompt would start
reading as stale.

---

## 9. What wording cannot fix

- **A missing joint in the reference.** `NSFW_all_fours006` and `…010` are missing a wrist, and an elbow plus
  a wrist. No prompt places a limb the skeleton does not contain.
- **Wording is a ±3-point lever, not a fix.** The all-fours proof measured pose-specific phrasing against the
  generic prompt at identical seeds and found it moved cells in both directions
  (`specs/image-generator-tests/pose-library-all-fours/README.md`).
- **A shape the pack does not contain.** Puppy pose is not in the library at all (§1.5). It needs a reference
  built for it, or a text-only render with no pose conditioning.
- **An unreachable clause.** No model renders a pose the body cannot hold; it renders the nearest thing it
  can, which is why impossible clauses show up as bent elbows, a sunken chest, a floating pelvis or a second
  torso rather than as an error (§1.6).
- **Two people from one prompt.** `doggy position` pulls a partner. One subject, and the word `solo` in a tag
  model or `a single woman` in prose.
