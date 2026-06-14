<template>
  <PsiDialog
    :visible="visible"
    psi-form
    @update:visible="$emit('update:visible', $event)"
    @confirm="onConfirm"
    @open="onOpen"
  >
    <template #header>
      Создать проект
    </template>

    <div class="create-project-dialog">
      <PsiInput
        v-model="projectTitle"
        required
        label="Название"
        :max-length="64"
      />
    </div>
  </PsiDialog>
</template>

<script setup lang="ts">
import PsiDialog from "@/shared/PsiUI/components/PsiDialog/PsiDialog.vue";
import { ref } from "vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";

const props = defineProps({
  visible: {
    type: Boolean,
    default: false
  }
});

const emit = defineEmits({
  "update:visible": (value: boolean) => true,
  "confirm": (title: string) => true
});

const projectTitle = ref("");

function onOpen() {
  projectTitle.value = "";
}

const onConfirm = () => {
  emit("confirm", projectTitle.value);
  emit("update:visible", false);
};
</script>

<style scoped lang="scss" src="./CreateProjectDialog.scss"></style>
