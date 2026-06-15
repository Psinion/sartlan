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
          @click="projectsStore.selectedProjectItem = project"
        />
      </div>
    </div>

    <PsiButton @click="settingsDialogVisible = true">
      Settings
    </PsiButton>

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
import { type IProjectBase } from '@/shared/types'
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import ProjectItem from "@/shared/components/MainMenu/ProjectItem/ProjectItem.vue";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";
import { generateId } from "@/shared/utils/helpers/generators.ts";

const toaster = useToaster();
const projectsStore = useProjectsStore();

const createProjectDialogVisible = ref(false);
const settingsDialogVisible = ref(false);

const projectsList = ref<IProjectBase[]>([]);

const selectedProject = computed<IProjectBase | undefined>(() => projectsStore.selectedProjectItem);

onMounted(async () => {
  const result = await projectsStore.getProjects();

  result
    .matchObjective({
      success: async (projects) => {
        projectsList.value = projects;

        if (projectsList.value.length > 0) {
					projectsStore.selectedProjectItem = projectsList.value[0];
        }
      },
      failure: error => toaster.error(error.message)
    });
});

async function onProjectCreate(title: string) {
  const project = {
    id: generateId(),
    title: title,
    createdAt: new Date()
  };

  (await projectsStore.createProject(project))
    .matchObjective({
      success: project => projectsList.value.push(project),
      failure: error => toaster.error(error.message)
    });
}

function onProjectSettingsClick(projectId: number) {
  projectsStore.selectedProjectItem = projectsList.value.find(x => x.id == projectId);
  projectsStore.projectSettingsVisible = true;
}
</script>

<style scoped lang="scss" src="./MainMenu.scss"></style>
