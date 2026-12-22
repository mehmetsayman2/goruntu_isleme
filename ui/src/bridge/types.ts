// C# tarafındaki karşılıkları: ImageProcessingApp/Studio/StudioMessages.cs

/** Çalıştırılacak ödev ve parametreleri. Ödev seçilmemişse açık resim gösterilir. */
export interface RunSpec {
  assignmentId: string | null;
  values: number[];
}

export interface AssignmentInfo {
  id: string;
  name: string;
  description: string;
  interactive: boolean;
}

export interface WeekInfo {
  number: number;
  title: string;
  assignments: AssignmentInfo[];
}

export interface Catalog {
  weeks: WeekInfo[];
}

export interface WindowState {
  maximized: boolean;
  active: boolean;
}

export interface SourceInfo {
  fileName: string;
  width: number;
  height: number;
  sampleId: string | null;
}

export interface ParameterInfo {
  label: string;
  value: number;
  defaultValue: number;
  min: number;
  max: number;
}

export interface ResultInfo {
  title: string;
  width: number;
  height: number;
  url: string;
}

export interface RunResult {
  ok: boolean;
  requestId: number;
  assignmentId: string | null;
  elapsedMs: number;
  usesInput: boolean;
  originalUrl: string | null;
  parameters: ParameterInfo[];
  results: ResultInfo[];
  error: string | null;
}
