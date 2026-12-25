# New Scotland, the city

New Scotland grown from a ferry port into a city: plan, art, scenes and lists. It stands on `../new-scotland-1`, which is loaded and never changed.

The plan comes first and everything else reads it.

- `ground/places2.cjs`: the plan as data, set out by hand.
- `ground/field2.cjs`: the height of the ground at any point, one function for both regions.
- `ground/build2.cjs`: writes the height, still water and paint files of both regions and `plan.json`.
- `checks/ground2.cjs`: checks the plan. `--prove` spoils each subject once.
- `lib/plan_sheets.py`: draws sheets 01 to 04 in `review/`.

    node ground/build2.cjs
    node checks/ground2.cjs --prove
    python3 lib/plan_sheets.py
