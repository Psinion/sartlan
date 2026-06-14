<template>
  <div
    class="project-item"
    :class="[{selected: selected}]"
  >
    <div class="title">
      {{ project.title }}
    </div>

    <div class="actions">
      <PsiButton
        icon="settings"
        flat
        class="settings"
        @click.stop="$emit('settingsClick', project.id)"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
import { PropType } from "vue";
import { IProject } from "@/shared/types";
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";

const props = defineProps({
  project: {
    type: Object as PropType<IProject>,
    required: true
  },
  selected: {
    type: Boolean,
    default: false
  }
});

const emit = defineEmits({
  settingsClick: (id: string) => true
});
</script>

<style scoped lang="scss" src="./ProjectItem.scss"></style>
