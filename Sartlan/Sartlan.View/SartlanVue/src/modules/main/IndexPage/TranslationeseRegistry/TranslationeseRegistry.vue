<template>
  <section class="translationese-registry">
    <div class="header">
      <div class="left-part">
        <PsiButton
          icon="left"
          @click="emit('close')"
        />

        <h3>Реестр канцелярита</h3>
      </div>
    </div>

    <p class="hint-regular">
      Обороты, которые проверка «Канцелярит и кальки» ищет в переводах всех книг. Найденное чинит
      слепой проход редактуры — заметка это то, что ему говорят про оборот. Число в строке — сколько
      раз оборот встретился во всех вердиктах; то, что не срабатывает, выключайте и удаляйте.
    </p>

    <div class="entry-form">
      <PsiInput
        v-model="pattern"
        placeholder="оборот: «в рамках» или основа слова: «представля* собой»"
      />

      <PsiSelect
        label=""
        :model-value="kind"
        :options="kindOptions"
        @update:model-value="onKindChange"
      />

      <PsiInput
        v-model="language"
        class="language-input"
        placeholder="ru"
      />

      <PsiInput
        v-model="note"
        placeholder="что с ним делать: «на встрече»"
      />

      <PsiButton
        :disabled="pattern.trim() === '' || note.trim() === ''"
        @click="saveEntry"
      >
        {{ editingId === null ? "Добавить" : "Сохранить" }}
      </PsiButton>

      <PsiButton
        v-if="editingId !== null"
        @click="cancelEdit"
      >
        Отмена
      </PsiButton>
    </div>

    <ul class="entries">
      <li
        v-for="entry in entries"
        :key="entry.id"
        :class="{ disabled: !entry.isEnabled }"
      >
        <code class="pattern">{{ entry.pattern }}</code>

        <span
          v-if="entry.kind === TranslationeseMatchKind.Regex"
          class="kind hint-regular"
        >
          регэксп
        </span>
        <span v-else />

        <span class="language hint-regular">{{ entry.language }}</span>

        <span class="note">{{ entry.note }}</span>

        <span
          v-tooltip="{ text: 'Срабатываний во всех вердиктах' }"
          class="hits"
          :class="{ dead: entry.hitCount === 0 }"
        >
          {{ entry.hitCount }}
        </span>

        <PsiToggle
          :model-value="entry.isEnabled"
          active-label="вкл"
          inactive-label="выкл"
          @update:model-value="toggleEntry(entry, $event)"
        />

        <PsiButton
          icon="edit"
          :scale="0.85"
          @click="startEdit(entry)"
        />

        <PsiButton
          icon="trash-box"
          :scale="0.85"
          @click="removeEntry(entry)"
        />
      </li>
    </ul>

    <div class="candidates">
      <div class="candidates-header">
        <h4>Кандидаты из твоих правок</h4>

        <PsiButton
          :scale="0.85"
          :disabled="candidatesLoading"
          @click="reloadCandidates"
        >
          Обновить
        </PsiButton>
      </div>

      <p class="hint-regular">
        Обороты, которые ты вырезал из черновиков модели и не вернул. Это ещё не правило: добавляй
        то, что похоже на конструкцию, — запись подставится в форму выше, заметку допишешь сам.
      </p>

      <ul class="candidate-list">
        <li
          v-if="candidates.length === 0 && !candidatesLoading"
          class="hint-regular empty"
        >
          Пока нечего предлагать: правок поверх черновиков модели ещё нет.
        </li>

        <li
          v-for="candidate in candidates"
          :key="candidate.phrase"
        >
          <code class="phrase">{{ candidate.phrase }}</code>

          <span class="count hint-regular">{{ candidateCountLabel(candidate) }}</span>

          <PsiButton
            :scale="0.85"
            @click="adoptCandidate(candidate)"
          >
            Добавить
          </PsiButton>
        </li>
      </ul>
    </div>
  </section>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";
import PsiSelect from "@/shared/PsiUI/components/PsiSelect/PsiSelect.vue";
import PsiToggle from "@/shared/PsiUI/components/PsiToggle/PsiToggle.vue";
import { type PsiSelectIdentifier, type PsiSelectOption } from "@/shared/PsiUI/components/PsiSelect/types.ts";
import { Result } from "@/shared/PsiUI/utils/operationResults.ts";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";
import translationeseService from "@/shared/services/TranslationeseService.ts";
import { TranslationeseMatchKind, type ITranslationeseCandidate, type ITranslationeseEntry } from "@/shared/types/translationese.ts";

const emit = defineEmits<{ close: [] }>();

const toaster = useToaster();

const entries = ref<ITranslationeseEntry[]>([]);

const loading = ref(false);

const candidates = ref<ITranslationeseCandidate[]>([]);

const candidatesLoading = ref(false);

const pattern = ref("");
const note = ref("");
const language = ref("ru");
const kind = ref<TranslationeseMatchKind>(TranslationeseMatchKind.Phrase);
const editingId = ref<number | null>(null);

// Сохранение правки не должно молча включать то, что человек выключил.
const editingEnabled = ref(true);

const kindOptions: PsiSelectOption<TranslationeseMatchKind>[] = [{
  id: TranslationeseMatchKind.Phrase,
  label: "фраза"
}, {
  id: TranslationeseMatchKind.Regex,
  label: "регэксп"
}];

async function reload(): Promise<void> {
  await Result.withLoading(() => translationeseService.getEntries(), loading, {
    success: value => entries.value = value,
    failure: error => toaster.error("Реестр не загрузился", error.message)
  });
}

// Кандидатов не хранят — их пересчитывают по черновикам всякий раз, когда открывают страницу.
async function reloadCandidates(): Promise<void> {
  await Result.withLoading(() => translationeseService.getCandidates(), candidatesLoading, {
    success: value => candidates.value = value,
    failure: error => toaster.error("Кандидаты не посчитались", error.message)
  });
}

function candidateCountLabel(candidate: ITranslationeseCandidate): string {
  const n = candidate.occurrences;
  const last = n % 10;
  const teens = n % 100;

  const times = last === 1 && teens !== 11
    ? "раз"
    : last >= 2 && last <= 4 && (teens < 12 || teens > 14)
      ? "раза"
      : "раз";

  const books = candidate.projects === 1
    ? "пока одна книга"
    : `в ${candidate.projects} книгах`;

  return `${candidate.occurrences} ${times}, ${books}`;
}

// Кандидат становится обычным черновиком записи: человек решает, достоин ли он реестра.
function adoptCandidate(candidate: ITranslationeseCandidate): void {
  editingId.value = null;
  editingEnabled.value = true;
  pattern.value = candidate.phrase;
  kind.value = TranslationeseMatchKind.Phrase;
  language.value = "ru";
  note.value = "";
}

function onKindChange(value: PsiSelectIdentifier | undefined): void {
  kind.value = Number(value) as TranslationeseMatchKind;
}

function cancelEdit(): void {
  editingId.value = null;
  pattern.value = "";
  note.value = "";
  language.value = "ru";
  kind.value = TranslationeseMatchKind.Phrase;
}

async function saveEntry(): Promise<void> {
  const request = {
    pattern: pattern.value.trim(),
    kind: kind.value,
    note: note.value.trim(),
    language: language.value.trim(),
    isEnabled: editingId.value === null ? true : editingEnabled.value
  };

  const call = editingId.value === null
    ? () => translationeseService.createEntry(request)
    : () => translationeseService.updateEntry(editingId.value as number, request);

  await Result.withLoading(call, loading, {
    success: () => {
      cancelEdit();
      void reload();
    },
    failure: error => toaster.error("Реестр не принял запись", error.message)
  });
}

async function toggleEntry(entry: ITranslationeseEntry, enabled: boolean): Promise<void> {
  await Result.withLoading(() => translationeseService.updateEntry(entry.id, {
    pattern: entry.pattern,
    kind: entry.kind,
    note: entry.note,
    language: entry.language,
    isEnabled: enabled
  }), loading, {
    success: () => void reload(),
    failure: error => toaster.error("Не получилось переключить", error.message)
  });
}

async function removeEntry(entry: ITranslationeseEntry): Promise<void> {
  await Result.withLoading(() => translationeseService.deleteEntry(entry.id), loading, {
    success: () => void reload(),
    failure: error => toaster.error("Не получилось удалить", error.message)
  });
}

function startEdit(entry: ITranslationeseEntry): void {
  editingId.value = entry.id;
  pattern.value = entry.pattern;
  note.value = entry.note;
  language.value = entry.language;
  kind.value = entry.kind;
  editingEnabled.value = entry.isEnabled;
}

onMounted(() => {
  void reload();
  void reloadCandidates();
});
</script>

<style scoped lang="scss" src="./TranslationeseRegistry.scss"></style>
