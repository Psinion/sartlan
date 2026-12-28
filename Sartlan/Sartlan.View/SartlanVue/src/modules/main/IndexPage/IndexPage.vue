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
    <UpdatePage
      v-else-if="updateVisible"
      @close="projectsStore.updatePageVisible = false"
    />
    <LlmLogPage
      v-else-if="llmLogVisible"
      @close="projectsStore.llmLogVisible = false"
    />
    <div
      v-else-if="selectedProject"
      class="index-page"
    >
      <h3>{{ selectedProject.title }}</h3>

      <!-- Игровые реплики — таблица строк, а не цепочка: материал выбирается при создании проекта. -->
      <GameTextPage
        v-if="selectedProject.kind === ProjectKind.GameText"
        class="translate-chain"
      />
      <TranslateChain
        v-else
        class="translate-chain"
      />
    </div>
  </MenuLayout>
</template>

<script setup lang="ts">
import { computed } from "vue";
import MenuLayout from "@/layouts/MenuLayout/MenuLayout.vue";
import MainMenu from "@/shared/components/MainMenu/MainMenu.vue";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import { type IProject, ProjectKind } from "@/shared/types";
import ProjectSettings from "@/modules/main/IndexPage/ProjectSettings/ProjectSettings.vue";
import TranslateChain from "@/modules/main/IndexPage/TranslateChain/TranslateChain.vue";
import GameTextPage from "@/modules/main/IndexPage/GameText/GameTextPage.vue";
import TranslationeseRegistry from "@/modules/main/IndexPage/TranslationeseRegistry/TranslationeseRegistry.vue";
import UpdatePage from "@/modules/main/IndexPage/ServiceUpdate/UpdatePage.vue";
import LlmLogPage from "@/modules/main/IndexPage/LlmLog/LlmLogPage.vue";

const projectsStore = useProjectsStore();

const selectedProject = computed<IProject | undefined>(() => projectsStore.selectedProject);
const projectSettingsVisible = computed(() => projectsStore.projectSettingsVisible);
const registryVisible = computed(() => projectsStore.translationeseRegistryVisible);
const updateVisible = computed(() => projectsStore.updatePageVisible);
const llmLogVisible = computed(() => projectsStore.llmLogVisible);
</script>

<style scoped lang="scss" src="./IndexPage.scss"></style>
