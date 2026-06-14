<template>
  <MenuLayout>
    <template #menu>
      <MainMenu />
    </template>

    <ProjectSettings v-if="projectSettingsVisible" />
    <div
      v-else-if="selectedProject"
      class="index-page"
    >
      <h3>{{ selectedProject.title }}</h3>

      <TranslateChain class="translate-chain" />
    </div>
  </MenuLayout>
</template>

<script setup lang="ts">
import { computed, onMounted } from "vue";
import { useLLMProvider } from "@/shared/composables/useLLMProvider.js";
import MenuLayout from "@/layouts/MenuLayout/MenuLayout.vue";
import MainMenu from "@/shared/components/MainMenu/MainMenu.vue";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import { IProject } from "@/shared/types";
import ProjectSettings from "@/modules/main/IndexPage/ProjectSettings/ProjectSettings.vue";
import TranslateChain from "@/modules/main/IndexPage/TranslateChain/TranslateChain.vue";

const projectsStore = useProjectsStore();

const selectedProject = computed<IProject | undefined>(() => projectsStore.selectedProject);
const projectSettingsVisible = computed<IProject | undefined>(() => projectsStore.projectSettingsVisible);

const {
  autoConnect
} = useLLMProvider();

onMounted(() => {
  autoConnect();
});
</script>

<style scoped lang="scss" src="./IndexPage.scss"></style>
