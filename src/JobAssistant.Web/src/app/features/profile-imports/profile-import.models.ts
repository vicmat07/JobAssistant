export interface ProfileImport {
  id: string;
  fileName: string;
  status: 'Pending' | 'Completed' | 'Failed';
  error: string | null;
  /** The draft that was made from the file, unless it has been deleted. */
  candidateProfileId: string | null;
  /** What to check before the draft is approved. */
  warnings: string[];
  createdAt: string;
}
