// The Translation Checks the backend runs, named by the code that is stable across the wire: a Project
// switches a check off by this code and the Verdict reports a finding under it. The list mirrors
// `TranslationChecks.All` in C# — a check added there has to appear here too.
export interface ITranslationCheckOption {
  code: string;
  label: string;
}

export const TRANSLATION_CHECKS: ITranslationCheckOption[] = [
  { code: "empty_output", label: "Модель вернула пустой ответ" },
  { code: "truncated", label: "Ответ оборвался на лимите токенов" },
  { code: "context_echo", label: "Перевод повторяет контекст предыдущего звена" },
  { code: "not_translated", label: "Текст вернулся без перевода" },
  { code: "glossary_coverage", label: "Термин переведён не по глоссарию" },
  { code: "register_jump", label: "Скачок обращения ты/вы" },
  { code: "length_ratio", label: "Перевод несоразмерен по объёму" },
  { code: "sentence_count", label: "Число предложений не совпадает" },
  { code: "translationese", label: "Канцелярит и кальки" }
];
