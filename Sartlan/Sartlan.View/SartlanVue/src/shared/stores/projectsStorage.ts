import { type IGametextImportResult, type IGametextSummary, type IGlossaryScanProgress, type IProject, type IProjectBase, type IProjectChainLink, type IRewriteResult, type ISynopsisProgress, type ITextEntry, type ITextEntryPage, type ITranslationRun } from "../types";
import { TranslationRunKind } from "../types";
import { defineStore } from "pinia";
import { ref } from "vue";
import { type OperationResult } from "../PsiUI/utils/operationResults";
import ProjectsServiceInstance from "@/shared/services/ProjectsService.ts";
import type { IProjectCreateRequest, IProjectUpdateRequest } from "@/shared/services/base";
import ChainLinksServiceInstance from "@/shared/services/ChainLinksService.ts";
import type { IChainLinkCreateRequest, IChainLinkRewriteRequest, IChainLinkUpdateRequest } from "@/shared/services/base/IChainLinksTypes.ts";
import type { ITextEntryUpdateRequest } from "@/shared/services/base/IGametextTypes.ts";
import GametextServiceInstance from "@/shared/services/GametextService.ts";

export const useProjectsStore = defineStore("projects", () => {
  const projectsService = ProjectsServiceInstance;
  const chainLinksService = ChainLinksServiceInstance;
  const gametextService = GametextServiceInstance;

  const projectsList = ref<IProjectBase[]>([]);
  const selectedProject = ref<IProject>();

  const projectSettingsVisible = ref(false);

  // Глобальный реестр канцелярита — он не относится к выбранной книге, но панель живёт здесь же.
  const translationeseRegistryVisible = ref(false);

  // Страница обновления сервиса — тоже глобальная, не привязанная к книге.
  const updatePageVisible = ref(false);

  // Журнал обращений к модели — глобальный, живёт в памяти сервера до перезапуска.
  const llmLogVisible = ref(false);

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
  async function startTranslationRun(
    projectId: number,
    kind: TranslationRunKind = TranslationRunKind.Translate
  ): Promise<OperationResult<ITranslationRun>> {
    return await projectsService.startTranslationRun(projectId, kind);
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

  // Game Text: the table arrives and leaves as files, one line is edited or translated on its own,
  // and the Run that fills the table is the same server-side Run the Chain uses.
  async function getGametextEntries(projectId: number, skip: number, take: number): Promise<OperationResult<ITextEntryPage>> {
    return await gametextService.getEntries(projectId, skip, take);
  }

  async function getGametextSummary(projectId: number): Promise<OperationResult<IGametextSummary>> {
    return await gametextService.getSummary(projectId);
  }

  async function importGametext(
    projectId: number,
    fileText: string,
    format = "faraway",
    signal?: AbortSignal
  ): Promise<OperationResult<IGametextImportResult>> {
    return await gametextService.importEntries(projectId, fileText, format, signal);
  }

  async function exportGametext(projectId: number, format = "faraway"): Promise<OperationResult<string>> {
    return await gametextService.exportEntries(projectId, format);
  }

  async function translateTextEntry(entryId: number, signal?: AbortSignal): Promise<OperationResult<ITextEntry[]>> {
    return await gametextService.translateEntry(entryId, signal);
  }

  async function updateTextEntry(entryId: number, params: ITextEntryUpdateRequest): Promise<OperationResult<ITextEntry>> {
    return await gametextService.updateEntry(entryId, params);
  }

  return {
    projectsList,
    selectedProject,
    projectSettingsVisible,
    translationeseRegistryVisible,
    updatePageVisible,
    llmLogVisible,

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
    restoreVerdict,

    getGametextEntries,
    getGametextSummary,
    importGametext,
    exportGametext,
    translateTextEntry,
    updateTextEntry
  };
});
