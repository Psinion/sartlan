<template>
  <section
    class="psi-select"
    :class="{'disabled': disabled}"
  >
    <label>
      <span class="caption-regular">{{ label }}</span>
      <select
        :value="modelValue"
        class="select"
        @focus="onFocus"
        @blur="onBlur"
        @change="handleChange"
      >
        <option
          v-for="option in options"
          :key="option.id"
          :value="option.id"
        >
          {{ option.label }}
        </option>
      </select>
    </label>
    <div
      v-if="errorMessage"
      class="error-text hint-regular"
    >
      {{ errorMessage }}
    </div>
  </section>
</template>

<script setup lang="ts">
import { computed, inject, onMounted, type PropType, watch } from "vue";
import useValidationRules from "@/shared/PsiUI/utils/validationRules.ts";
import {
  type PsiValidateFunction,
  type RegisterValidatorFunction,
  usePsiValidation
} from "@/shared/PsiUI/validate/psiValidate.ts";
import type { PsiSelectIdentifier, PsiSelectOption } from "@/shared/PsiUI/components/PsiSelect/types.ts";

const props = defineProps({
  modelValue: {
    type: [String, Number] as PropType<PsiSelectIdentifier>,
    default: undefined
  },
  options: {
    type: Array as PropType<PsiSelectOption<PsiSelectIdentifier>[]>,
    default: null
  },
  label: {
    type: String,
    default: null
  },
  required: {
    type: Boolean,
    default: false
  },
  disabled: {
    type: Boolean,
    default: false
  }
});

const emit = defineEmits({
  "update:modelValue": (value: PsiSelectIdentifier | undefined) => true,
  "focus": () => true,
  "blur": () => true
});

const validateRules = computed(() => {
  const validateFunctions: PsiValidateFunction<PsiSelectIdentifier | undefined>[] = [];

  const rules = useValidationRules({});

  if (props.required) {
    validateFunctions.push(rules.required);
  }

  return validateFunctions;
});
const {
  value: inputValue,
  errorMessage,
  validate,
  handleBlur,
  reset
} = usePsiValidation(validateRules.value, {
  initialValue: props.modelValue
});

watch(
  () => props.modelValue,
  () => {
    inputValue.value = props.modelValue;
  }
);

const registerValidator = inject<RegisterValidatorFunction>("registerValidator");

onMounted(() => {
  if (registerValidator) {
    registerValidator(validate, reset);
  }
});

function onFocus() {
  emit("focus");
}

function onBlur() {
  handleBlur();
  emit("blur");
}

const handleChange = (event: Event) => {
  const target = event.target as HTMLSelectElement;
  const value = target.value;

  if (value === "") {
    emit("update:modelValue", undefined);
    return;
  }

  let emittedValue: PsiSelectIdentifier = value;

  if (props.options.length > 0) {
    const firstOption = props.options[0];
    if (typeof firstOption.id === "number") {
      emittedValue = Number(value);
    }
  }

  emit("update:modelValue", emittedValue);
};
</script>

<style scoped src="./PsiSelect.scss" />
