import { type IProject, type IProjectBase, type IProjectChainLink } from '../types'
import { defineStore } from "pinia";
import { ref } from "vue";
import { type OperationResult, Result } from "../PsiUI/utils/operationResults";
import ProjectsServiceInstance from '@/shared/services/ProjectsService.ts'
import type { IProjectCreateRequest } from '@/shared/services/base'
import ChainLinksServiceInstance from '@/shared/services/ChainLinksService.ts'
import type { IChainLinkCreateRequest } from '@/shared/services/base/IChainLinksTypes.ts'

export const useProjectsStore = defineStore("projects", () => {
	const projectsService = ProjectsServiceInstance;
	const chainLinksService = ChainLinksServiceInstance;

  const selectedProjectItem = ref<IProjectBase>();
  const projectSettingsVisible = ref(false);

  async function getProjects(): Promise<OperationResult<IProjectBase[]>> {
    return await projectsService.getProjectsList();
  }

	async function getProject(projectId: number): Promise<OperationResult<IProject>> {
		return await projectsService.getProject(projectId);
	}

  async function createProject(params: IProjectCreateRequest): Promise<OperationResult<IProject>> {
		return await projectsService.createProject(params);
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

	async function createChainLink(params: IChainLinkCreateRequest): Promise<OperationResult<IProjectChainLink>> {
		return await chainLinksService.createChainLink(params);
	}

	async function getChainLinksByProjectList(projectId: number): Promise<OperationResult<IProjectChainLink[]>> {
		return await chainLinksService.getChainLinksByProjectList(projectId);
	}

  return {
    selectedProjectItem,
    projectSettingsVisible,

    getProjects,
		getProject,
    createProject,
    updateProject,
		createChainLink,
		getChainLinksByProjectList,
  };
});
