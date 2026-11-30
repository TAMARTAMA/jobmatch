import { Component, OnInit, inject, input, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { Matches } from '../../services/matches';
import { Resumes } from '../../services/resume';
import { Resume } from '../../models/resume';
import { MatchReport, MatchResult } from '../../models/match';
import { Router } from '@angular/router';
import { Applications } from '../../services/applications';

@Component({
  selector: 'app-match-panel',
  imports: [FormsModule, DatePipe],
  templateUrl: './match-panel.html',
  styleUrl: './match-panel.css',
})
export class MatchPanel implements OnInit {
  // הקלט מהרכיב האב: <app-match-panel [jobId]="j.id" />
  jobId = input.required<number>();

  private matchService = inject(Matches);
  private resumeService = inject(Resumes);

  protected resumes = signal<Resume[]>([]);
  protected history = signal<MatchResult[]>([]);
  protected report = signal<MatchReport | null>(null);
  protected selectedResumeId: number | null = null;
  protected running = signal(false);
  protected error = signal<string | null>(null);

  private applicationService = inject(Applications);
  private router = inject(Router);

  protected starting = signal(false);
   // שלב 6: מפעיל את כל השרשרת ועובר לדף התהליך
   startApplication(): void {
    if (this.selectedResumeId === null) return;
    this.starting.set(true);
    this.error.set(null);
    this.applicationService.start(this.jobId(), this.selectedResumeId).subscribe({
      next: (run) => this.router.navigate(['/applications', run.id]),
      error: (err: HttpErrorResponse) => {
        this.error.set('התהליך נכשל: ' + (err.error?.detail ?? err.message));
        this.starting.set(false);
      },
    });
  }
  
  ngOnInit(): void {
    this.resumeService.getAll().subscribe((list) => {
      this.resumes.set(list);
      if (list.length) this.selectedResumeId = list[0].id;
    });
    this.loadHistory();
  }

  private loadHistory(): void {
    this.matchService.getForJob(this.jobId()).subscribe((list) => this.history.set(list));
  }

  run(): void {
    if (this.selectedResumeId === null) return;
    this.running.set(true);
    this.error.set(null);
    this.matchService.run(this.jobId(), this.selectedResumeId).subscribe({
      next: (report) => {
        this.report.set(report);
        this.running.set(false);
        this.loadHistory();
      },
      error: (err: HttpErrorResponse) => {
        this.error.set('ההתאמה נכשלה: ' + (err.error?.detail ?? err.message));
        this.running.set(false);
      },
    });
  }
}