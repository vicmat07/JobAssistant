import { Tone } from '../../shared/badge';

export type ApplicationStatus =
  'Pending' | 'AwaitingApproval' | 'Approved' | 'Completed' | 'Rejected' | 'NotMatched' | 'Failed';

/** How each status is shown. "Approved" means that the documents are being written. */
export const STATUS: Record<ApplicationStatus, { label: string; icon: string; tone: Tone }> = {
  Pending: { label: 'Matching', icon: 'hourglass_top', tone: 'neutral' },
  AwaitingApproval: { label: 'Needs your decision', icon: 'front_hand', tone: 'warn' },
  Approved: { label: 'Writing documents', icon: 'edit_note', tone: 'neutral' },
  Completed: { label: 'Documents ready', icon: 'check', tone: 'good' },
  Rejected: { label: 'Rejected', icon: 'block', tone: 'neutral' },
  NotMatched: { label: 'Poor fit', icon: 'do_not_disturb_on', tone: 'neutral' },
  Failed: { label: 'Failed', icon: 'error', tone: 'bad' },
};

export const isInProgress = (status: ApplicationStatus) =>
  status === 'Pending' || status === 'Approved';

/** The title and company are only known once the job description has been read. */
export const jobTitle = (title: string | null, status: ApplicationStatus) =>
  title || (status === 'Pending' ? 'Reading the job description…' : 'Untitled job');

export interface ApplicationSummary {
  id: string;
  candidateProfileId: string;
  jobSearchId: string | null;
  status: ApplicationStatus;
  jobTitle: string | null;
  company: string | null;
  location: string | null;
  sourceUrl: string | null;
  fitScore: number | null;
  fitSummary: string | null;
  createdAt: string;
}

export interface Application {
  id: string;
  candidateProfileId: string;
  jobSearchId: string | null;
  status: ApplicationStatus;
  error: string | null;
  createdAt: string;
  jobInformation: {
    title: string | null;
    company: string | null;
    description: string;
    sourceUrl: string | null;
    location: string | null;
  };
  fitReport: FitReport | null;
  drafts: Draft[];
}

export interface FitReport {
  fitScore: number;
  recommendation: 'Strong' | 'Possible' | 'Weak';
  summary: string;
  requirements: RequirementAssessment[];
}

export type Verdict = 'Met' | 'Partial' | 'Missing';

export interface RequirementAssessment {
  requirement: string;
  type: 'Required' | 'Optional';
  verdict: Verdict;
  explanation: string;
  evidence: { source: string; text: string }[];
  points: number;
  maxPoints: number;
}

export interface Draft {
  id: string;
  status: 'InReview' | 'Approved' | 'Rejected';
  resume: Resume;
  coverLetter: CoverLetter;
  validationReport: { passed: boolean; issues: string[] };
  createdAt: string;
}

export interface Resume {
  candidateName: string;
  headline: string;
  professionalSummary: string;
  coreSkills: string[];
  experience: {
    employer: string;
    title: string;
    dates: string;
    bullets: string[];
    technologies: string[];
  }[];
  education: string[];
  languages: string[];
  email: string | null;
  phone: string | null;
  location: string | null;
}

export interface CoverLetter {
  candidateName: string;
  greeting: string;
  opening: string;
  body: string[];
  closing: string;
  signOff: string;
}

export interface JobSubmission {
  candidateProfileId: string;
  jobDescription: string;
  jobTitle: string | null;
  companyName: string | null;
  jobUrl: string | null;
}
