import { Component, OnInit, inject, signal } from '@angular/core';
import { PercentPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Search } from '../../services/search';
import { Resumes } from '../../services/resume';
import { Resume } from '../../models/resume';
import { AskAnswer, SearchHit } from '../../models/search';

@Component({
  selector: 'app-search-page',
  imports: [FormsModule, RouterLink, PercentPipe],
  templateUrl: './search-page.html',
  styleUrl: './search-page.css',
})
export class SearchPage implements OnInit {
  private searchService = inject(Search);
  private resumeService = inject(Resumes);

  protected query = '';
  protected question = '';
  protected selectedResumeId: number | null = null;

  protected resumes = signal<Resume[]>([]);
  protected hits = signal<SearchHit[]>([]);
  protected recommended = signal<SearchHit[]>([]);
  protected answer = signal<AskAnswer | null>(null);
  protected busy = signal<string | null>(null); // איזו פעולה רצה עכשיו
  protected error = signal<string | null>(null);
  protected info = signal<string | null>(null);

  ngOnInit(): void {
    this.resumeService.getAll().subscribe((list) => {
      this.resumes.set(list);
      if (list.length) this.selectedResumeId = list[0].id;
    });
  }

  search(): void {
    if (!this.query.trim()) return;
    this.begin('search');
    this.searchService.jobs(this.query).subscribe({
      next: (hits) => {
        this.hits.set(hits);
        this.busy.set(null);
      },
      error: (err: HttpErrorResponse) => this.fail(err),
    });
  }

  recommend(): void {
    if (this.selectedResumeId === null) return;
    this.begin('recommend');
    this.searchService.forResume(this.selectedResumeId).subscribe({
      next: (hits) => {
        this.recommended.set(hits);
        this.busy.set(null);
        if (!hits.length) this.info.set('אין עדיין embeddings. לחצי על "עדכון האינדקס" ונסי שוב.');
      },
      error: (err: HttpErrorResponse) => this.fail(err),
    });
  }

  ask(): void {
    if (!this.question.trim()) return;
    this.begin('ask');
    this.searchService.ask(this.question).subscribe({
      next: (result) => {
        this.answer.set(result);
        this.busy.set(null);
      },
      error: (err: HttpErrorResponse) => this.fail(err),
    });
  }

  reindex(): void {
    this.begin('reindex');
    this.searchService.reindex().subscribe({
      next: (result) => {
        this.info.set(`עודכנו ${result.indexed} משרות וקורות חיים`);
        this.busy.set(null);
      },
      error: (err: HttpErrorResponse) => this.fail(err),
    });
  }

  private begin(action: string): void {
    this.busy.set(action);
    this.error.set(null);
    this.info.set(null);
  }

  private fail(err: HttpErrorResponse): void {
    this.error.set('הפעולה נכשלה: ' + (err.error?.detail ?? err.message));
    this.busy.set(null);
  }
}