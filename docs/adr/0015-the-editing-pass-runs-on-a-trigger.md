# The Editing Pass runs on a trigger, not on every link

ADR 0006 made the blind Editing Pass a per-Project opt-in, but an opted-in Project paid a second request for every link, including text that reads fine. `Project.UsesEditingPass` now only *permits* the pass; it runs when the checks find a Watched Construction (`translationese`) in the Translation — the finding is the trigger, the Verdict of the edit is kept only if the checks stay quiet about violations. A Project that switches the `translationese` check off therefore also silences the editor.

Considered: always-on (the old ADR 0006 behaviour — a quality floor paid for on clean text, roughly doubling every Run), and no trigger at all (the editor never earns its second request). The trigger won because the constructions are exactly what a blind Russian-only editor is good at, and the deterministic check for them costs microseconds.
