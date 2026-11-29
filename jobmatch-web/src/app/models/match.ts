export interface MatchResult {
    id: number;
    resumeId: number;
    resumeTitle: string;
    score: number;
    missingSkills: string | null;
    summary: string | null;
    createdAt: string;
  }
  
  export interface MatchReport {
    score: number;
    matchedSkills: string[];
    missingSkills: string[];
    summary: string;
  }