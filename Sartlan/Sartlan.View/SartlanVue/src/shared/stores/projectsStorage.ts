import { type IGlossaryScanProgress, type IProject, type IProjectBase, type IProjectChainLink, type IRewriteResult, type ISynopsisProgress, type ITranslationRun } from "../types";
import { defineStore } from "pinia";
import { ref } from "vue";
import { type OperationResult } from "../PsiUI/utils/operationResults";
import ProjectsServiceInstance from "@/shared/services/ProjectsService.ts";
import type { IProjectCreateRequest, IProjectUpdateRequest } from "@/shared/services/base";
import ChainLinksServiceInstance from "@/shared/services/ChainLinksService.ts";
import type { IChainLinkCreateRequest, IChainLinkRewriteRequest, IChainLinkUpdateRequest } from "@/shared/services/base/IChainLinksTypes.ts";

export const useProjectsStore = defineStore("projects", () => {
  const projectsService = ProjectsServiceInstance;
  const chainLinksService = ChainLinksServiceInstance;

  const projectsList = ref<IProjectBase[]>([]);
  const selectedProject = ref<IProject>();

  const projectSettingsVisible = ref(false);

  // Глобальный реестр канцелярита — он не относится к выбранной книге, но панель живёт здесь же.
  const translationeseRegistryVisible = ref(false);

  async function selectProject(projectId?: number): Promise<void> {
    let targetProjectId = projectId;

    if (projectsList.value.length === 0) {
      return;
    }

    if (!projectId) {
      targetProjectId = projectsList.value[0]?.id;
    }

    (await getProject(targetProjectId!)).onSuccess(value => selectedProject.value = value);
  }

  async function getProjects(): Promise<OperationResult<IProjectBase[]>> {
    return await projectsService.getProjectsList();
  }

  async function getProject(projectId: number): Promise<OperationResult<IProject>> {
    return await projectsService.getProject(projectId);
  }

  async function createProject(params: IProjectCreateRequest): Promise<OperationResult<IProject>> {
    return await projectsService.createProject(params);
  }

  async function updateProject(projectId: number, params: IProjectUpdateRequest): Promise<OperationResult<IProject>> {
    return await projectsService.updateProject(projectId, params);
  }

  // Terms the Chain repeats, offered as proposals nobody has confirmed yet.
  async function proposeGlossary(projectId: number, signal?: AbortSignal): Promise<OperationResult<IProject>> {
    return await projectsService.proposeGlossary(projectId, signal);
  }

  // How far the running Glossary Map pass has got — read by the settings UI while it waits or has stopped.
  async function getGlossaryScanProgress(projectId: number, signal?: AbortSignal): Promise<OperationResult<IGlossaryScanProgress>> {
    return await projectsService.getGlossaryScanProgress(projectId, signal);
  }

  // The card about the story: the Synopsis Pass reads the Chain and writes it; only the finished
  // card is stored, and a person edits it below the pass.
  async function composeSynopsis(projectId: number, signal?: AbortSignal): Promise<OperationResult<IProject>> {
    return await projectsService.composeSynopsis(projectId, signal);
  }

  // How far the running Synopsis Pass has got — read by the settings UI while it waits or has stopped.
  async function getSynopsisProgress(projectId: number, signal?: AbortSignal): Promise<OperationResult<ISynopsisProgress>> {
    return await projectsService.getSynopsisProgress(projectId, signal);
  }

  // «Перевести всё» ведёт сервер: страница запускает Run, останавливает его и смотрит за ним.
  async function startTranslationRun(projectId: number): Promise<OperationResult<ITranslationRun>> {
    return await projectsService.startTranslationRun(projectId);
  }

  async function stopTranslationRun(projectId: number): Promise<OperationResult<ITranslationRun>> {
    return await projectsService.stopTranslationRun(projectId);
  }

  async function getCurrentTranslationRun(projectId: number): Promise<OperationResult<ITranslationRun>> {
    return await projectsService.getCurrentTranslationRun(projectId);
  }

  async function createChainLink(params: IChainLinkCreateRequest): Promise<OperationResult<IProjectChainLink>> {
    return await chainLinksService.createChainLink(params);
  }

  async function updateChainLink(chainLinkId: number, params: IChainLinkUpdateRequest): Promise<OperationResult<IProjectChainLink>> {
    return await chainLinksService.updateChainLink(chainLinkId, params);
  }

  async function getChainLinksByProjectList(projectId: number): Promise<OperationResult<IProjectChainLink[]>> {
    return await chainLinksService.getChainLinksByProjectList(projectId);
  }

  async function divideTextToChainLinksList(projectId: number, text: string): Promise<OperationResult<IProjectChainLink[]>> {
    return await chainLinksService.divideTextToChainLinksList(projectId, text);
  }

  // One translation request: the backend asks the model server and stores the result.
  async function translateChainLink(chainLinkId: number, signal?: AbortSignal): Promise<OperationResult<IProjectChainLink>> {
    return await chainLinksService.translateChainLink(chainLinkId, signal);
  }

  // Переделка выделенного куска перевода: один запрос — один вариант, бэкенд ничего не хранит.
  async function rewriteChainLink(chainLinkId: number, params: IChainLinkRewriteRequest, signal?: AbortSignal): Promise<OperationResult<IRewriteResult>> {
    return await chainLinksService.rewriteChainLink(chainLinkId, params, signal);
  }

  // Dismissing only moves the link in or out of Review.
  async function dismissVerdict(chainLinkId: number): Promise<OperationResult<IProjectChainLink>> {
    return await chainLinksService.dismissVerdict(chainLinkId);
  }

  async function restoreVerdict(chainLinkId: number): Promise<OperationResult<IProjectChainLink>> {
    return await chainLinksService.restoreVerdict(chainLinkId);
  }

  return {
    projectsList,
    selectedProject,
    projectSettingsVisible,
    translationeseRegistryVisible,

    selectProject,

    getProjects,
    getProject,
    createProject,
    updateProject,
    proposeGlossary,
    getGlossaryScanProgress,
    composeSynopsis,
    getSynopsisProgress,
    startTranslationRun,
    stopTranslationRun,
    getCurrentTranslationRun,

    createChainLink,
    updateChainLink,
    getChainLinksByProjectList,
    divideTextToChainLinksList,
    translateChainLink,
    rewriteChainLink,
    dismissVerdict,
    restoreVerdict
  };
});
