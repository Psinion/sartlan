<template>
  <section class="project-settings">
    <div
      v-if="settingsLoading"
      class="header"
    >
      <div class="left-part">
        <PsiButton
          icon="left"
          @click="onBackButtonClick"
        />

        <h3>Настройки «{{ selectedProject?.title }}»</h3>
      </div>
    </div>

    <div
      v-if="settingsLoading"
      class="skeleton"
    >
      <PsiSkeleton
        height="20px"
        width="100%"
      />
      <PsiSkeleton
        height="20px"
        width="100%"
      />
      <PsiSkeleton
        height="20px"
        width="100%"
      />
      <PsiSkeleton
        height="20px"
        width="100%"
      />
    </div>
    <PsiForm
      v-else
      v-slot="{ valid }"
    >
      <div class="header">
        <div class="left-part">
          <PsiButton
            icon="left"
            @click="onBackButtonClick"
          />

          <h3>Настройки «{{ selectedProject?.title }}»</h3>
        </div>

        <PsiTransitionFade :visible="valid">
          <PsiButton
            native-type="submit"
            @click="onSaveSettings"
          >
            Сохранить
          </PsiButton>
        </PsiTransitionFade>
      </div>

      <div class="content">
        <PsiInput
          v-model="title"
          class="title-input"
          label="Название"
        ></PsiInput>

        <div class="prompts">
          <PsiTextarea
            v-model="systemPrompt"
            label="Промпт"
          />
          <div class="glossary-field">
            <PsiTextarea
              v-model="glossary"
              label="Глоссарий"
            />
            <p
              v-if="glossaryParsing.unparsable.length"
              class="glossary-hint error hint-regular"
            >
              Не распознаны строки: {{ glossaryParsing.unparsable.join(", ") }}
            </p>
            <p
              v-else
              class="glossary-hint hint-regular"
            >
              Терминов: {{ glossaryParsing.entries.length }} — термин = вариант | вариант
            </p>
          </div>
        </div>
        <div class="checks">
          <h4>Проверки перевода</h4>

          <p class="checks-hint hint-regular">
            Выключенная проверка перестаёт находить проблемы в новых переводах. Уже записанные
            вердикты звеньев она не переписывает.
          </p>

          <ul class="checks-list">
            <li
              v-for="check in translationChecks"
              :key="check.code"
            >
              <PsiToggle
                :model-value="!switchedOffChecks.includes(check.code)"
                :active-label="check.label"
                @update:model-value="onCheckToggle(check.code, $event)"
              />
            </li>
          </ul>
        </div>
      </div>
    </PsiForm>
  </section>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import { type IProjectBase } from "@/shared/types";
import { glossaryToJson, glossaryToText, parseGlossary } from "@/shared/utils/glossary.ts";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import PsiTextarea from "@/shared/PsiUI/components/PsiTextarea/PsiTextarea.vue";
import PsiForm from "@/shared/PsiUI/components/PsiForm/PsiForm.vue";
import PsiTransitionFade from "@/shared/PsiUI/components/PsiTransitionFade/PsiTransitionFade.vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";
import PsiToggle from "@/shared/PsiUI/components/PsiToggle/PsiToggle.vue";
import { TRANSLATION_CHECKS } from "@/shared/utils/translationChecks.ts";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";
import { Result } from "@/shared/PsiUI/utils/operationResults.ts";
import PsiSkeleton from "@/shared/PsiUI/components/PsiSkeleton/PsiSkeleton.vue";

const toaster = useToaster();
const projectsStore = useProjectsStore();

const selectedProject = computed<IProjectBase | undefined>(() => projectsStore.selectedProject);

const settingsLoading = ref(false);
const savingLoading = ref(false);
const title = ref("");
const systemPrompt = ref("");
const glossary = ref("");

// The textarea holds lines; the column holds entries. Parsing runs on every keystroke so a person
// sees which lines were not read as terms before pressing Сохранить.
const glossaryParsing = computed(() => parseGlossary(glossary.value));

// The checks a Project switches off, by their code.
const translationChecks = TRANSLATION_CHECKS;
const switchedOffChecks = ref<string[]>([]);

function onCheckToggle(code: string, enabled: boolean) {
  switchedOffChecks.value = enabled
    ? switchedOffChecks.value.filter(switched => switched !== code)
    : [...switchedOffChecks.value, code];
}

watch(() => selectedProject.value, async (project) => {
  if (!project?.id) {
    return;
  }

  await Result.withLoading(() => projectsStore.getProject(project.id), settingsLoading, {
    success: (p) => {
      title.value = p?.title;
      systemPrompt.value = p?.systemPrompt;
      glossary.value = glossaryToText(p?.glossary);
      switchedOffChecks.value = p?.switchedOffChecks ?? [];
    },
    failure: error => toaster.error("Произошла ошибка при получении проекта", error.message)
  });
}, { immediate: true });

function onBackButtonClick() {
  projectsStore.projectSettingsVisible = false;
}

async function onSaveSettings() {
  const project = selectedProject.value;
  if (!project) {
    return;
  }

  if (glossaryParsing.value.unparsable.length > 0) {
    toaster.error("Глоссарий: строки не распознаны", glossaryParsing.value.unparsable.join("; "));
    return;
  }

  await Result.withLoading(() => (projectsStore.updateProject(project.id, {
    title: title.value,
    systemPrompt: systemPrompt.value,
    glossary: glossaryToJson(glossaryParsing.value.entries),
    switchedOffChecks: switchedOffChecks.value
  })), savingLoading, {
    success: (value) => {
      projectsStore.selectedProject!.title = value.title;
      projectsStore.selectedProject!.systemPrompt = value.systemPrompt;
      projectsStore.selectedProject!.glossary = value.glossary;
      projectsStore.selectedProject!.switchedOffChecks = value.switchedOffChecks;
      switchedOffChecks.value = value.switchedOffChecks;
      glossary.value = glossaryToText(value.glossary);
      toaster.success("Проект сохранён");
    },
    failure: error => toaster.error("Произошла ошибка при сохранении проекта", error.message)
  });
}
</script>

<style scoped lang="scss" src="./ProjectSettings.scss"></style>
