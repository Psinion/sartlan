# Two model-server dialects, and the Provider owns the model parameters

Sartlan speaks OpenAI-compatible HTTP only: CoboldCpp is deleted — enum member, client,
options component and the `LlmCompletionRequest` fields nobody else read — because it was the
sole consumer of half the parameter surface (`max_context_length`, `rep_pen_range`, `typical`,
`tfs`, `top_a`). What remains is a `Provider` row carrying the model parameters themselves —
Temperature, TopK, TopP, MinP, RepeatPenalty, Thinking, MaxTokens — with 0.6 / 64 / 0.9 / 0.05
/ 1.1 as the defaults, instead of constants inside `TranslateChainLinkHandler`.

## Considered Options

- **Keep CoboldCpp hidden in the UI**: preserves a dialect whose parameters no other server
  accepts, so every settings screen would have had a branch that only one provider uses.
- **Parameters in `appsettings.json`**: they belong to a model, and one app translates with
  different models; a file cannot hold three providers.
- **Parameters per Project**: a Project describes how to translate, not which sampler produced
  it — the same Project is routinely translated by different Providers.
- **Parameters per Translation Check**: each check would then own model tuning, and a failing
  check would become impossible to reproduce.

## Consequences

An empty parameter means "do not send it, let the server decide", with one exception:
Thinking defaults to off explicitly, because the Gemma 4 chat template itself defaults
`enable_thinking` to false — an unset field would mean something different per parameter. On
llama.cpp Thinking goes through `chat_template_kwargs: {"enable_thinking": …}`, which is what
the template reads; `reasoning_effort` is not sent, since that template has no effort levels.
The Repair Pass may override only Thinking and Temperature, and never `MaxTokens`: raising the
token ceiling deliberately is the operator's job, and a ceiling above what the server was
started with is expected to fail loudly. Because of that, a generation truncated by the ceiling
is surfaced instead of trusted — `finish_reason == "length"` is a violation without a Repair
Pass, since repeating it would hit the same ceiling. Server-side knobs the app cannot set
(`--reasoning-budget`, `--reasoning-format`, `n_ctx`) are documented as launch advice.
