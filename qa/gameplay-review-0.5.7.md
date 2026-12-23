# SenseIQ 0.5.7 gameplay sensitivity review QA

- Native build, application self-test and lifecycle UI QA passed. Default and minimum-size review screenshots inspected using synthetic unreviewed fixture; no fake recommendation or real footage displayed.
- Synthetic model response/math fixtures: repeated undershoots increase sensitivity, repeated overshoots decrease, observed hit tempers estimate, contradictory directions retain baseline, inadequate evidence withholds estimate. High-confidence alignment-only review remains distinct from hit/miss outcomes; missing post-click image and low outcome confidence count as uncertain. Missing outcome schema rejected.
- Click sampling spans entire match, retains earlier IDs when budget increases, accepts stationary shots for model outcome evaluation and selects available later frame before next click. No fabricated model output.
- Existing capture persistence, storage retention, portable runtime, local readiness, progress, mutex, and signed in-place update regression tests passed. Prior updater verified signed 0.5.7.0 manifest and version. Old payloads retained.
- Real AI inference, real gameplay accuracy, and installed-user-app GitHub update not exercised by QA. No private recording or API key accessed or uploaded. Results remain estimates; game indicators and short between-shot timing may make hit/miss evidence unavailable.
