import { type IProject, type IProjectCompact } from '../types'
import { defineStore } from "pinia";
import { ref } from "vue";
import { type OperationResult, Result } from "../PsiUI/utils/operationResults";
import ProjectsServiceInstance from '@/shared/services/ProjectsService.ts'

export const useProjectsStore = defineStore("projects", () => {
	const projectsService = ProjectsServiceInstance;

  const selectedProject = ref<IProject>();
  const projectSettingsVisible = ref(false);

  async function getProjects(): Promise<OperationResult<IProjectCompact[]>> {
    return await projectsService.getProjectsList();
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
