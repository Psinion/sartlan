<template>
  <section
    class="psi-textarea"
    :class="{'disabled': disabled}"
  >
    <label>
      <span class="caption-regular">{{ label }}</span>
      <textarea
        ref="fieldRef"
        class="caption-regular"
        :style="{height: height}"
        :value="inputValue"
        autocomplete="off"
        @focus="onFocus"
        @blur="onBlur"
        @input="onInput($event.target as HTMLInputElement)"
        @select="reportSelection"
        @mouseup="reportSelection"
        @keyup="reportSelection"
      />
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
import { computed, inject, onMounted, type PropType, ref, watch } from "vue";
import useValidationRules from "@/shared/PsiUI/utils/validationRules.ts";
import {
  type PsiValidateFunction,
  type RegisterValidatorFunction,
  usePsiValidation
} from "@/shared/PsiUI/validate/psiValidate.ts";

const props = defineProps({
  modelValue: {
    type: String as PropType<string | undefined>,
    default: undefined
  },
  label: {
    type: String,
    default: null
  },
  required: {
    type: Boolean,
    default: false
  },
  height: {
    type: String,
    default: "300px"
  },
  disabled: {
    type: Boolean,
    default: false
  }
});

const emit = defineEmits({
  "update:modelValue": (value: string | undefined) => true,
  "focus": () => true,
  "blur": () => true,
  // Где сейчас выделение: от него зависит, предложена ли переделка куска.
  "select": (start: number, end: number) => true
});

const fieldRef = ref<HTMLTextAreaElement | null>(null);

const validateRules = computed(() => {
  const validateFunctions: PsiValidateFunction<string | undefined>[] = [];

  const rules = useValidationRules();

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

function onInput(target: HTMLInputElement) {
  emit("update:modelValue", target?.value ? target.value : undefined);
}

// `select` не приходит, когда выделение просто пропало, поэтому его сообщают и мышь, и клавиши.
function reportSelection() {
  const field = fieldRef.value;

  if (!field) {
    return;
  }

  emit("select", field.selectionStart ?? 0, field.selectionEnd ?? 0);
}

// Поставить выделение туда, на что указывает находка проверки, и показать это место.
function selectRange(start: number, end: number) {
  const field = fieldRef.value;

  if (!field) {
    return;
  }

  field.focus();
  field.setSelectionRange(start, end);
  scrollCaretIntoView(field, start);
  reportSelection();
}

// Высота строки у textarea неизвестна, а перенос зависит от его ширины: место курсора меряется на
// копии поля с теми же стилями.
const MEASURED_PROPERTIES = [
  "font-family",
  "font-size",
  "font-weight",
  "line-height",
  "letter-spacing",
  "word-spacing",
  "padding-top",
  "padding-right",
  "padding-bottom",
  "padding-left",
  "text-indent",
  "box-sizing"
];

function scrollCaretIntoView(field: HTMLTextAreaElement, caret: number) {
  const styles = getComputedStyle(field);
  const mirror = document.createElement("div");

  for (const property of MEASURED_PROPERTIES) {
    mirror.style.setProperty(property, styles.getPropertyValue(property));
  }

  mirror.style.setProperty("width", `${field.clientWidth}px`);
  mirror.style.position = "absolute";
  mirror.style.visibility = "hidden";
  mirror.style.whiteSpace = "pre-wrap";
  mirror.style.overflowWrap = "break-word";
  mirror.textContent = field.value.slice(0, caret);

  const marker = document.createElement("span");
  marker.textContent = field.value.slice(caret, caret + 1) || "\u200b";
  mirror.appendChild(marker);

  document.body.appendChild(mirror);

  const top = marker.offsetTop;

  mirror.remove();

  // Треть поля оставляем над курсором, чтобы читался контекст вокруг места.
  field.scrollTop = Math.max(0, top - field.clientHeight / 3);
}

defineExpose({ selectRange });

</script>

<style scoped src="./PsiTextarea.scss" />
