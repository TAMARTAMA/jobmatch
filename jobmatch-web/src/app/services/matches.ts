import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { MatchReport, MatchResult } from '../models/match';

@Injectable({ providedIn: 'root' })
export class Matches {
  private http = inject(HttpClient);
  private baseUrl = `${environment.apiUrl}/Matches`;

  getForJob(jobPostingId: number): Observable<MatchResult[]> {
    return this.http.get<MatchResult[]>(this.baseUrl, { params: { jobPostingId } });
  }

  run(jobPostingId: number, resumeId: number): Observable<MatchReport> {
    return this.http.post<MatchReport>(this.baseUrl, { jobPostingId, resumeId });
  }
}