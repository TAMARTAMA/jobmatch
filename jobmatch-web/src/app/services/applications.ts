import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { ApplicationRun } from '../models/application';

@Injectable({ providedIn: 'root' })
export class Applications {
  private http = inject(HttpClient);
  private baseUrl = `${environment.apiUrl}/Applications`;

  // מפעיל את התהליך: ניתוח, התאמה והצעת שינויים. נעצר לפני האישור שלך.
  start(jobPostingId: number, resumeId: number): Observable<ApplicationRun> {
    return this.http.post<ApplicationRun>(this.baseUrl, { jobPostingId, resumeId });
  }

  getById(id: number): Observable<ApplicationRun> {
    return this.http.get<ApplicationRun>(`${this.baseUrl}/${id}`);
  }

  getForJob(jobPostingId: number): Observable<ApplicationRun[]> {
    return this.http.get<ApplicationRun[]>(this.baseUrl, { params: { jobPostingId } });
  }

  // האישור או הדחייה שלך. אפשר לשלוח גם טקסט שערכת בעצמך.
  decide(id: number, approve: boolean, editedResume: string | null): Observable<ApplicationRun> {
    return this.http.post<ApplicationRun>(`${this.baseUrl}/${id}/decision`, { approve, editedResume });
  }
}