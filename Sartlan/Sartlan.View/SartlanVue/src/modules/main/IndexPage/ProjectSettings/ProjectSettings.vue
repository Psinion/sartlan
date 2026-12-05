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
          <PsiTextarea
            v-model="glossary"
            label="Глоссарий"
          />
        </div>
      </div>
    </PsiForm>
  </section>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import { type IProjectBase } from "@/shared/types";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import PsiTextarea from "@/shared/PsiUI/components/PsiTextarea/PsiTextarea.vue";
import PsiForm from "@/shared/PsiUI/components/PsiForm/PsiForm.vue";
import PsiTransitionFade from "@/shared/PsiUI/components/PsiTransitionFade/PsiTransitionFade.vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";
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

watch(() => selectedProject.value, async (project) => {
  if (!project?.id) {
    return;
  }

  await Result.withLoading(() => projectsStore.getProject(project.id), settingsLoading, {
    success: (p) => {
      title.value = p?.title;
      systemPrompt.value = p?.systemPrompt;
      glossary.value = p?.glossary;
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

  await Result.withLoading(() => (projectsStore.updateProject(project.id, {
    title: title.value,
    systemPrompt: systemPrompt.value,
    glossary: glossary.value
  })), savingLoading, {
    success: (value) => {
      projectsStore.selectedProject!.title = value.title;
      projectsStore.selectedProject!.systemPrompt = value.systemPrompt;
      projectsStore.selectedProject!.glossary = value.glossary;
      toaster.success("Проект сохранён");
    },
    failure: error => toaster.error("Произошла ошибка при сохранении проекта", error.message)
  });
}
</script>

<style scoped lang="scss" src="./ProjectSettings.scss"></style>
