import { Component, OnInit, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Applications } from '../../services/applications';
import { Resumes } from '../../services/resume';
import { ApplicationRun, RunStatus } from '../../models/application';

@Component({
  selector: 'app-application-page',
  imports: [FormsModule, RouterLink],
  templateUrl: './application-page.html',
  styleUrl: './application-page.css',
})
export class ApplicationPage implements OnInit {
  private route = inject(ActivatedRoute);
  private applicationService = inject(Applications);
  private resumeService = inject(Resumes);

  protected run = signal<ApplicationRun | null>(null);
  protected originalResume = signal('');
  protected editedResume = '';
  protected deciding = signal(false);
  protected error = signal<string | null>(null);

  // שלבי התהליך, לפי הסדר שבו השרת מריץ אותם
  protected readonly steps = [
    { code: 'analyze', label: 'ניתוח המשרה' },
    { code: 'match', label: 'התאמה לקורות החיים' },
    { code: 'write', label: 'הצעת שינויים' },
    { code: 'approval', label: 'האישור שלך' },
    { code: 'interview', label: 'הכנה לראיון' },
    { code: 'done', label: 'סיום' },
  ];

  protected readonly statusLabels: Record<RunStatus, string> = {
    Running: 'רץ',
    WaitingForApproval: 'ממתין לאישור שלך',
    Approved: 'אושר',
    Rejected: 'נדחה',
    Completed: 'הושלם',
    Failed: 'נכשל',
  };

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    this.applicationService.getById(id).subscribe({
      next: (run) => this.show(run),
      error: () => this.error.set('התהליך לא נמצא'),
    });
  }

  // שלב שכבר עבר (או השלב הנוכחי, כשהתהליך הסתיים בהצלחה)
  protected isDone(stepCode: string): boolean {
    const run = this.run();
    if (!run) return false;
    // אחרי דחייה לא הייתה הכנה לראיון
    if (run.status === 'Rejected' && stepCode === 'interview') return false;
    const current = this.steps.findIndex((s) => s.code === run.currentStep);
    const index = this.steps.findIndex((s) => s.code === stepCode);
    return index < current || (run.status === 'Completed' && index <= current);
  }

  approve(): void {
    this.decide(true);
  }

  reject(): void {
    this.decide(false);
  }

  private decide(approve: boolean): void {
    const run = this.run();
    if (!run) return;
    this.deciding.set(true);
    this.error.set(null);
    this.applicationService.decide(run.id, approve, approve ? this.editedResume : null).subscribe({
      next: (updated) => {
        this.show(updated);
        this.deciding.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.error.set('הפעולה נכשלה: ' + (err.error?.detail ?? err.error ?? err.message));
        this.deciding.set(false);
      },
    });
  }

  private show(run: ApplicationRun): void {
    this.run.set(run);
    this.editedResume = run.proposedResume ?? '';
    this.resumeService.getById(run.resumeId).subscribe((r) => this.originalResume.set(r.content));
  }
}