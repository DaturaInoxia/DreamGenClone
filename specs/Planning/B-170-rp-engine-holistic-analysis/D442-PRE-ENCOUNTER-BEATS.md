# D-442 pre-encounter beat inventory (2026-12-18)

**Status:** discovery inventory. Base storylets only; register/variant files not listed. No intimacy-step. "First" = before the pair's first crossing; "post" = post-crossing.
**Source:** `content/drama/Storylet/*.md` [code/content]. No engine changes.

## 1. Other-man-initiated, first-encounter

| Entry | What it is |
|---|---|
| `om.flirt` | deniable line aimed at her; a compliment she can laugh off, a double meaning, a guess |
| `om.leading-question` | question that invites her to say the wanting herself |
| `om.proposition` | explicit ask: "Do you want this, with me, tonight?" |
| `om.pursue` | make an opening; get her attention and keep it |
| `om.pursue.patient` | wait, come back next time |
| `om.opportunity` | cross the house and join her where she is |
| `om.follow-her` | she has gone ahead; he goes after her to where she now is |
| `om.read-the-room` | take the room in first: who is watching, where the husband is, how much time |
| `om.touch` | his hand, under cover — the other man's answer to the wife's display |

Other theme-gated first approaches exist: `compete.courted`, `compete.courted-again`, `rival.opportunity`, `stag.other-offers`, `reawaken.detail-remembered`, etc. [code/content]

## 2. Wife-initiated, first-encounter

### Displays — the main wife pre-encounter family

`display.*` (19 base): bend / bend.unaware / bend.daring, down-blouse, flash.ass / flash.tits / flash.pussy, kneel / kneel.unaware / kneel.daring, knows-she-does-not, pretends, reach-up, self-touch, unaware, upskirt / upskirt.unaware / upskirt.daring / upskirt.showpussy.

`facade.*` (5 base) and `publicfacade.*` (3 base) are the husband-nearby / public-facade display variants (e.g. `facade.facade-display`, `publicfacade.display-unseen`). [code/content]

### Other first-encounter wife beats

| Entry | What it is |
|---|---|
| `wife.seek-attention` | put herself where he will see her and let him look |
| `fling.approach` | theme:fling — she goes to a man she has never had sex with and makes her move |
| `reawaken.attention-lands` | theme:wife-reawakening — she receives the other man's whole attention |
| `reawaken.first-admission` | theme:wife-reawakening — she says, or nearly says, that she wants something |

`fling.approach` is the one general-content model of the wife making **the first move** — but it is gated to the fling theme, not part of the core pre-encounter pool. [code/content]

## 3. Post-crossing wife beats (not first-encounter)

`wife.invites` (display as invitation), `wife.meet-me` (the whisper and the place), `wife.waiting` (she is there first), `wife.performs-for-him` (the show for him now). All explicitly post-crossing. [code/content]

Post-crossing other-man beats: `om.hovers`, `om.assumes`, `om.asks-again`. [code/content]

## 4. Intended pre-encounter, currently miscoded as acts

`act.gaze` (1a) and `act.hand-brush` (1b) are still ladder acts with `initiator: wife`, `intimacy-step`, and one-act contracts. They are the two the operator wants out of encounter start. [code/content]

## 5. Gaps in the current pre-encounter pool

- **No generic wife flirt.** `om.flirt` is other-only; the wife has displays and `wife.seek-attention`, not a verbal flirt.
- **No first-encounter wife proposition.** `wife.meet-me` is post-crossing.
- **No wife follow.** `om.follow-her` is other-only; `conceal.watcher.follow*` is the husband.
- **No standalone compliments** for either side. `om.flirt` can contain a compliment, but it is one other-man move.
- **No damsel-in-distress / rescue beat** at all.
- **No shared pre-encounter group or tag.** Content is fragmented across `om.*`, `display.*`, `wife.*`, and theme families.
- **No other-man display** family; display is wife-only.

## 6. What this means for "either can initiate the whole encounter"

The other man has the verbal initiation chain (flirt → leading question → proposition → follow), while the wife has the display/attention chain and only theme-specific first moves. The ladder acts are almost entirely wife-initiated. Both directions are therefore incomplete for the stated requirement; the pre-encounter group and act agency both need the other direction.

No code/content changed.
