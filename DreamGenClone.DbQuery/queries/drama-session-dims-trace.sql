-- Per committed state snapshot: the D-555 display-drive / pursuit-urgency dimensions and the D-556 unaware dimensions,
-- pivoted by role. Complements drama-session-dims.sql (which covers arousal/guilt/tension/thrill/libido).
WITH snaps AS (
    SELECT StepIndex, StateJson
    FROM DramaStateSnapshots
    WHERE SessionId = '{{id}}'
),
agents AS (
    SELECT snaps.StepIndex,
           json_extract(a.value, '$.role')                   AS role,
           json_extract(a.value, '$.dims."need.sexual"')     AS need_sexual,
           json_extract(a.value, '$.dims."drive.pursuit"')   AS drive_pursuit,
           json_extract(a.value, '$.dims."affect.arousal"')  AS arousal,
           json_extract(a.value, '$.dims."disposition.attentiveness"') AS attentiveness,
           json_extract(a.value, '$.dims."affect.intoxication"')       AS intoxication
    FROM snaps, json_each(snaps.StateJson, '$.agents') a
)
SELECT StepIndex,
       ROUND(MAX(CASE WHEN role = 'other'  THEN need_sexual END), 2) AS other_need_sexual,
       ROUND(MAX(CASE WHEN role = 'other'  THEN drive_pursuit END), 2) AS other_drive_pursuit,
       ROUND(MAX(CASE WHEN role = 'other'  THEN arousal END), 2) AS other_arousal,
       ROUND(MAX(CASE WHEN role = 'wife'   THEN arousal END), 2) AS wife_arousal,
       ROUND(MAX(CASE WHEN role = 'wife'   THEN attentiveness END), 2) AS wife_attentiveness,
       ROUND(MAX(CASE WHEN role = 'wife'   THEN intoxication END), 2) AS wife_intoxication
FROM agents
GROUP BY StepIndex
ORDER BY StepIndex;
