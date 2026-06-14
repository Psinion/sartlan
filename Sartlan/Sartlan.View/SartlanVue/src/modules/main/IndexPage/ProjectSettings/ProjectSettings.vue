<template>
  <section class="project-settings">
    <PsiForm v-slot="{ valid }">
      <div class="header">
        <div class="left-part">
          <PsiButton
            icon="left"
            @click="onBackButtonClick"
          />

          <h3>Настройки «{{ selectedProject.title }}»</h3>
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
import { computed, onMounted, ref } from "vue";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import { IProject } from "@/shared/types";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import PsiTextarea from "@/shared/PsiUI/components/PsiTextarea/PsiTextarea.vue";
import PsiForm from "@/shared/PsiUI/components/PsiForm/PsiForm.vue";
import PsiTransitionFade from "@/shared/PsiUI/components/PsiTransitionFade/PsiTransitionFade.vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";

const projectsStore = useProjectsStore();

const selectedProject = computed<IProject | undefined>(() => projectsStore.selectedProject);

const title = ref("");
const systemPrompt = ref("");
const glossary = ref("");

onMounted(() => {
  const project = selectedProject.value;

  title.value = project?.title;
  systemPrompt.value = project?.systemPrompt;
  glossary.value = project?.glossary;
});

function onBackButtonClick() {
  projectsStore.projectSettingsVisible = false;
}

async function onSaveSettings() {
  const project = selectedProject.value;
  if (!project) {
    return;
  }

  project.title = title.value;
  project.systemPrompt = systemPrompt.value;
  project.glossary = glossary.value;

  await projectsStore.updateProject(selectedProject.value);
}
</script>

<style scoped lang="scss" src="./ProjectSettings.scss"></style>
