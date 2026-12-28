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

      <!-- Тип выбирается один раз: цепочка прозы и таблица игровых реплик не смешиваются в одном
           проекте и не превращаются друг в друга. -->
      <PsiSelect
        v-model="projectKind"
        label="Материал"
        :options="kindOptions"
      />

      <!-- Языки игрового проекта задаются сразу: дубликаты схлопываются по ним при импорте и
           потом не переключуются. Позже их можно поправить в настройках. -->
      <template v-if="projectKind === ProjectKind.GameText">
        <PsiInput
          v-model="sourceLanguage"
          label="Исходный язык (код)"
          :max-length="8"
        />
        <PsiInput
          v-model="referenceLanguage"
          label="Язык оригинала (пусто — нет)"
          :max-length="8"
        />
      </template>
    </div>
  </PsiDialog>
</template>

<script setup lang="ts">
import PsiDialog from "@/shared/PsiUI/components/PsiDialog/PsiDialog.vue";
import { ref } from "vue";
import PsiInput from "@/shared/PsiUI/components/PsiInput/PsiInput.vue";
import PsiSelect from "@/shared/PsiUI/components/PsiSelect/PsiSelect.vue";
import { ProjectKind } from "@/shared/types";

defineProps({
  visible: {
    type: Boolean,
    default: false
  }
});

const emit = defineEmits({
  "update:visible": (value: boolean) => true,
  "confirm": (title: string, kind: ProjectKind, sourceLanguage: string, referenceLanguage: string) => true
});

const projectTitle = ref("");
const projectKind = ref<ProjectKind>(ProjectKind.Prose);
const sourceLanguage = ref("en");
const referenceLanguage = ref("");

const kindOptions = [
  { id: ProjectKind.Prose, label: "Сплошной текст (книга)" },
  { id: ProjectKind.GameText, label: "Игровые реплики (таблица строк)" }
];

function onOpen() {
  projectTitle.value = "";
  projectKind.value = ProjectKind.Prose;
  sourceLanguage.value = "en";
  referenceLanguage.value = "";
}

const onConfirm = () => {
  emit("confirm", projectTitle.value, projectKind.value, sourceLanguage.value, referenceLanguage.value);
  emit("update:visible", false);
};
</script>

<style scoped lang="scss" src="./CreateProjectDialog.scss"></style>
