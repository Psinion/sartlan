// Зеркало Sartlan.Domain.Enums.TranslationeseMatchKind — значения совпадают, enum пересекает
// границу как число.
export enum TranslationeseMatchKind {
  Phrase = 0,
  Regex = 1
}

export interface ITranslationeseEntry {
  id: number;
  pattern: string;
  kind: TranslationeseMatchKind;
  note: string;
  isEnabled: boolean;
  // Сколько вердиктов во всех книгах назвали эту конструкцию; 0 — молчит, кандидаты на удаление.
  hitCount: number;
}

export interface ITranslationeseEntryRequest {
  pattern: string;
  kind: TranslationeseMatchKind;
  note: string;
  isEnabled?: boolean;
}
