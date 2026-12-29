export interface JobSearch {
  id: string;
  candidateProfileId: string;
  query: string;
  region: string | null;
  maxResults: number;
  intervalHours: number;
  isActive: boolean;
  /** Null while the search is stopped. */
  nextRunAt: string | null;
  lastRunAt: string | null;
  lastError: string | null;
}

export interface NewJobSearch {
  candidateProfileId: string;
  query: string;
  region: string | null;
  maxResults: number;
  intervalHours: number;
}

export const isRunning = (search: JobSearch, now: number) =>
  search.isActive && search.nextRunAt !== null && Date.parse(search.nextRunAt) <= now;
