// The mirror of the backend's LlmCallLabels: every journaled call carries its code, the page
// names it in Russian. An unknown code shows as it is.
const LABELS: Record<string, string> = {
  completion: "Запрос без метки",
  gametext_batch: "Перевод пачки строк",
  gametext_repair: "Repair-проход пачки",
  gametext_recheck: "Перепроверка по оригиналу",
  chain_link: "Перевод звена",
  chain_repair: "Repair-проход звена",
  chain_editing: "Editing-проход",
  rewrite: "Переписывание фрагмента",
  glossary_scan: "Скан глоссария",
  glossary_render: "Подбор вариантов терминов",
  synopsis: "Синопсис"
};

export function llmCallLabel(code: string): string {
  return LABELS[code] ?? code;
}
