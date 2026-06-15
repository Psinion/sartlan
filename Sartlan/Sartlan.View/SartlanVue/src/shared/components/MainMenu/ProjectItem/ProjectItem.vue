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
import { type PropType } from "vue";
import { type IProjectBase } from '@/shared/types'
import PsiButton from "@/shared/PsiUI/components/PsiButton/PsiButton.vue";

const props = defineProps({
  project: {
    type: Object as PropType<IProjectBase>,
    required: true
  },
  selected: {
    type: Boolean,
    default: false
  }
});

const emit = defineEmits({
  settingsClick: (id: number) => true
});
</script>

<style scoped lang="scss" src="./ProjectItem.scss"></style>
