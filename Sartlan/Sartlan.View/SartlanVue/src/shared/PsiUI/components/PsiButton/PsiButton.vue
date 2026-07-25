<template>
  <component
    :is="tag"
    class="psi-button caption-regular"
    :class="classes"
    :type="nativeType"
    draggable="false"
  >
    <PsiIcon
      v-if="icon"
      :icon="icon"
      :scale="scale"
    />
    <slot />
  </component>
</template>

<script setup lang="ts">

import { computed, type PropType } from "vue";
import type { TPsiButtonNativeType, TPsiButtonTag } from "@/shared/PsiUI/components/PsiButton/types.ts";
import PsiIcon from "@/shared/PsiUI/components/PsiIcon/PsiIcon.vue";
import { type TPsiIcon } from "@/shared/PsiUI/components/PsiIcon/types.ts";

const props = defineProps({
  icon: {
    type: String as PropType<TPsiIcon>,
    default: null
  },
  nativeType: {
    type: String as PropType<TPsiButtonNativeType>,
    default: "button"
  },
  disabled: {
    type: Boolean,
    default: false
  },
  flat: {
    type: Boolean,
    default: false
  },
  tag: {
    type: String as PropType<TPsiButtonTag>,
    default: "button"
  },
  scale: {
    type: Number,
    default: 1
  }
});

const classes = computed(() => {
  return [{ disabled: props.disabled, flat: props.flat }];
});

</script>

<style scoped src="./PsiButton.scss" />
