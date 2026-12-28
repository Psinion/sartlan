// One model call the server remembers in its in-memory journal: the prompt it sent and what came
// back. The journal dies with the restart — it is a window, not a record.
export interface ILlmCallMessage
{
  role: string;
  content: string;
}

export interface ILlmCallEntry
{
  at: string;
  projectId: number | null;
  // Why the call went out; the Russian names live in shared/utils/llmLogLabels.ts.
  label: string;
  provider: string;
  model: string | null;
  messages: ILlmCallMessage[];
  success: boolean;
  response: string | null;
  errorCode: string | null;
  errorDescription: string | null;
  durationMs: number;
  // "stop" / "length" as the model server reported it; "length" means the answer was cut off.
  finishReason: string | null;
}
