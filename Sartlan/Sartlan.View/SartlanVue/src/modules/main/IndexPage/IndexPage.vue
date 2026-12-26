<template>
  <MenuLayout>
    <template #menu>
      <MainMenu />
    </template>

    <ProjectSettings v-if="projectSettingsVisible" />
    <TranslationeseRegistry
      v-else-if="registryVisible"
      @close="projectsStore.translationeseRegistryVisible = false"
    />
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
import { computed } from "vue";
import MenuLayout from "@/layouts/MenuLayout/MenuLayout.vue";
import MainMenu from "@/shared/components/MainMenu/MainMenu.vue";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import { type IProject } from "@/shared/types";
import ProjectSettings from "@/modules/main/IndexPage/ProjectSettings/ProjectSettings.vue";
import TranslateChain from "@/modules/main/IndexPage/TranslateChain/TranslateChain.vue";
import TranslationeseRegistry from "@/modules/main/IndexPage/TranslationeseRegistry/TranslationeseRegistry.vue";

const projectsStore = useProjectsStore();

const selectedProject = computed<IProject | undefined>(() => projectsStore.selectedProject);
const projectSettingsVisible = computed(() => projectsStore.projectSettingsVisible);
const registryVisible = computed(() => projectsStore.translationeseRegistryVisible);
</script>

<style scoped lang="scss" src="./IndexPage.scss"></style>
