export interface SearchHit {
    id: number;
    title: string;
    company: string | null;
    score: number;
  }
  
  export interface AskAnswer {
    answer: string;
    sources: SearchHit[];
  }