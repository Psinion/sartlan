<template>
  <PsiDialog
    :visible="visible"
    @update:visible="$emit('update:visible', $event)"
    @confirm="onConfirm"
    @open="onOpen"
  >
    <template #header>
      Импорт текста
    </template>

    <div class="import-text-dialog">
      <PsiTextarea v-model="text" />
    </div>
  </PsiDialog>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import { useProjectsStore } from "@/shared/stores/projectsStorage.ts";
import { type IProject, type IProjectChainLink } from "@/shared/types";
import { useToaster } from "@/shared/PsiUI/utils/toaster.ts";
import { Result } from "@/shared/PsiUI/utils/operationResults.ts";
import PsiDialog from "@/shared/PsiUI/components/PsiDialog/PsiDialog.vue";
import PsiTextarea from "@/shared/PsiUI/components/PsiTextarea/PsiTextarea.vue";

defineProps({
  visible: {
    type: Boolean,
    default: false
  }
});

const emit = defineEmits({
  "update:visible": (value: boolean) => true,
  "submit": (chainLinks: IProjectChainLink[]) => true
});

const toaster = useToaster();
const projectsStore = useProjectsStore();

const selectedProject = computed<IProject | undefined>(() => projectsStore.selectedProject);

const loading = ref(false);
const text = ref("");

function onOpen() {
  text.value = "";
}

async function onConfirm() {
  await Result.withLoading(() => projectsStore.divideTextToChainLinksList(selectedProject.value!.id!, text.value), loading, {
    success: (chainedLinks) => {
      emit("submit", chainedLinks);
    },
    failure: error => toaster.error("Произошла ошибка при импорте текста", error.message)
  });
}
</script>

<style scoped lang="scss" src="./ImportTextDialog.scss"></style>
