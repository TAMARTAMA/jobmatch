export type RunStatus =
  | 'Running'
  | 'WaitingForApproval'
  | 'Approved'
  | 'Rejected'
  | 'Completed'
  | 'Failed';

export interface ResumeChange {
  section: string;
  before: string;
  after: string;
  reason: string;
}

export interface InterviewQuestion {
  question: string;
  why: string;
  tip: string;
}

export interface InterviewPrep {
  questions: InterviewQuestion[];
  focusTopics: string[];
}

export interface ApplicationRun {
  id: number;
  jobPostingId: number;
  jobTitle: string;
  resumeId: number;
  status: RunStatus;
  currentStep: string;
  matchScore: number | null;
  matchSummary: string | null;
  proposedResume: string | null;
  changes: ResumeChange[];
  tailoredResumeId: number | null;
  interviewPrep: InterviewPrep | null;
  error: string | null;
  createdAt: string;
}