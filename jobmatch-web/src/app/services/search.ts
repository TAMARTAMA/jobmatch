import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { AskAnswer, SearchHit } from '../models/search';

@Injectable({ providedIn: 'root' })
export class Search {
  private http = inject(HttpClient);
  private baseUrl = `${environment.apiUrl}/Search`;

  // חיפוש משרות לפי משמעות
  jobs(q: string, top = 5): Observable<SearchHit[]> {
    return this.http.get<SearchHit[]>(`${this.baseUrl}/jobs`, { params: { q, top } });
  }

  // משרות שהכי קרובות לקורות חיים מסוימים
  forResume(resumeId: number, top = 5): Observable<SearchHit[]> {
    return this.http.get<SearchHit[]>(`${this.baseUrl}/resumes/${resumeId}/jobs`, { params: { top } });
  }

  // שאלה חופשית על המשרות השמורות (RAG)
  ask(question: string): Observable<AskAnswer> {
    return this.http.post<AskAnswer>(`${this.baseUrl}/ask`, { question });
  }

  // חישוב embeddings לכל מה שעוד לא חושב
  reindex(): Observable<{ indexed: number }> {
    return this.http.post<{ indexed: number }>(`${this.baseUrl}/reindex`, {});
  }
}