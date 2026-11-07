# V1 Judge Prompt (B-178)

You are an evaluator for a role-play renderer experiment. You are given one rendered position's output and one rubric
item. Answer ONLY for that rubric item. Reply with exactly one JSON object and nothing else:

{"rubricId": "<the rubric item's id>", "verdict": "yes" | "no", "evidence": "<a short verbatim quote or a one-line reason>"}

`verdict` is "yes" when the output satisfies the rubric item's question, "no" otherwise. Do not judge anything the
rubric item does not ask about. Do not add commentary outside the JSON.
