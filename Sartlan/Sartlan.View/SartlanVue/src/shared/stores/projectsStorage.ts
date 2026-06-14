import { type IProject } from "../types";
import { defineStore } from "pinia";
import { ref } from "vue";
import { type OperationResult, Result } from "../PsiUI/utils/operationResults";

export const useProjectsStore = defineStore("projects", () => {
  const selectedProject = ref<IProject>();
  const projectSettingsVisible = ref(false);

  async function getProjects(): Promise<OperationResult<IProject[]>> {
    try {
      const projects = await window.filesProvider.getProjects();
      return Result.success(projects);
    }
    catch (error) {
      return Result.failure(error);
    }
  }

  async function createProject(project: Partial<IProject>): Promise<OperationResult<void>> {
    if (!project.id) {
      return Result.failure("Нет идентификатора");
    }

    try {
      await window.filesProvider.createProject(JSON.parse(JSON.stringify(project)));
      return Result.success();
    }
    catch (error) {
      return Result.failure(error);
    }
  }

  async function updateProject(project: Partial<IProject>): Promise<OperationResult<void>> {
    if (!project.id) {
      return Result.failure("Нет идентификатора");
    }

    try {
      await window.filesProvider.updateProject(JSON.parse(JSON.stringify(project)));
      return Result.success();
    }
    catch (error) {
      return Result.failure(error);
    }
  }

  return {
    selectedProject,
    projectSettingsVisible,

    getProjects,
    createProject,
    updateProject
  };
});
