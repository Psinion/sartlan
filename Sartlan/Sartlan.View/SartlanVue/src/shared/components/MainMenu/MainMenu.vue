<template>
  <section class="main-menu">
    <div class="projects">
      <header class="projects-header">
        <PsiInput class="search-input" />
        <PsiButton
          v-tooltip="{
            text: 'Создать проект',
            width: '160px'
          }"
          icon="plus"
          class="create-button"
          :scale="0.9"
          @click="createProjectDialogVisible = true"
        />
      </header>

      <div class="projects-list">
        <ProjectItem
          v-for="project in projectsList"
          :key="project.title"
          :project="project"
          :selected="project.id === selectedProject?.id"
          @settings-click="onProjectSettingsClick"
          @click="selectProject(project.id)"
        />
      </div>
    </div>

    <div class="menu-footer">
      <div class="menu-buttons">
        <PsiButton @click="settingsDialogVisible = true">
          Settings
        </PsiButton>

        <PsiButton @click="projectsStore.translationeseRegistryVisible = true">
          Реестр канцелярита
        </PsiButton>

        <PsiButton @click="projectsStore.updatePageVisible = true">
          Обновление
        </PsiButton>

        <PsiButton @click="projectsStore.llmLogVisible = true">
          Журнал модели
        </PsiButton>
      </div>

      <!-- Which commit this page was built from: compare it against `git rev-parse HEAD`. -->
      <div
        class="app-version hint-regular"
        :title="appVersion"
      >
        {{ appVersionLabel }}
      </div>
    </div>

    <CreateProjectDialog
      v-model:visible="createProjectDialogVisible"
      @confirm="onProjectCreate"
    />
    <SettingsDialog v-model:visible="settingsDialogVisible" />
  </section>
</template>

<script setup lang="ts">
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";
import { computed, onMounted, ref } from "vue";
import SettingsDialog from "@/shared/components/MainMenu/SettingsDialog/SettingsDialog.vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";
import CreateProjectDialog from "@/shared/components/MainMenu/CreateProjectDialog/CreateProjectDialog.vue";
import { type IProjectBase, ProjectKind } from "@/shared/types";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import ProjectItem from "@/shared/components/MainMenu/ProjectItem/ProjectItem.vue";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";
import { generateId } from "@/shared/utils/helpers/generators.ts";

const toaster = useToaster();
const projectsStore = useProjectsStore();

// The build stamp Vite injected (vite.config.ts); the menu shows it short, the full sha on hover.
const appVersion = __APP_VERSION__;
const appVersionLabel = appVersion === "unknown" ? "dev" : `v ${appVersion.slice(0, 7)}`;

const createProjectDialogVisible = ref(false);
const settingsDialogVisible = ref(false);

const projectsList = computed(() => projectsStore.projectsList);

const selectedProject = computed<IProjectBase | undefined>(() => projectsStore.selectedProject);

onMounted(async () => {
  const result = await projectsStore.getProjects();

  result
    .matchObjective({
      success: async (projects) => {
        projectsStore.projectsList = projects;
        await projectsStore.selectProject();
      },
      failure: error => toaster.error(error.message)
    });
});

async function onProjectCreate(
  title: string,
  kind: ProjectKind,
  sourceLanguage: string,
  referenceLanguage: string
) {
  const project = {
    id: generateId(),
    title: title,
    kind: kind,
    sourceLanguage: sourceLanguage.trim(),
    referenceLanguage: referenceLanguage.trim() || null,
    createdAt: new Date()
  };

  (await projectsStore.createProject(project))
    .matchObjective({
      success: project => projectsStore.projectsList.push(project),
      failure: error => toaster.error(error.message)
    });
}

async function onProjectSettingsClick(projectId: number) {
  await selectProject(projectId);
  projectsStore.projectSettingsVisible = true;
}

async function selectProject(projectId: number) {
  await projectsStore.selectProject(projectId);
}
</script>

<style scoped lang="scss" src="./MainMenu.scss"></style>
