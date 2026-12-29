import { DatePipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatTabsModule } from '@angular/material/tabs';
import { RouterLink } from '@angular/router';
import { injectAction } from '../../shared/action';
import { Badge } from '../../shared/badge';
import { LoadState } from '../../shared/load-state';
import { reloadWhile } from '../../shared/reload-while';
import { Application, isInProgress, jobTitle, STATUS } from './application.models';
import { ApplicationService } from './application.service';
import { FitReportView } from './fit-report';

@Component({
  selector: 'app-application-detail',
  imports: [
    Badge,
    DatePipe,
    FitReportView,
    LoadState,
    MatButton,
    MatIcon,
    MatProgressBar,
    MatTabsModule,
    RouterLink,
  ],
  templateUrl: './application-detail.html',
  styleUrl: './application-detail.css',
})
export class ApplicationDetail {
  private readonly service = inject(ApplicationService);

  readonly id = input.required<string>();

  protected readonly action = injectAction();
  protected readonly application = httpResource<Application>(
    () => `/api/job-applications/${this.id()}`,
  );
  protected readonly inProgress = computed(
    () => this.application.hasValue() && isInProgress(this.application.value().status),
  );
  /** The newest draft; its documents are the ones that can be downloaded. */
  protected readonly draft = computed(() => {
    const drafts = this.application.hasValue() ? this.application.value().drafts : [];
    return [...drafts].sort((a, b) => Date.parse(b.createdAt) - Date.parse(a.createdAt)).at(0);
  });
  /** Links come from outside, so only web addresses are used. */
  protected readonly sourceUrl = computed(() => {
    const url = this.application.hasValue()
      ? this.application.value().jobInformation.sourceUrl
      : null;
    return url && /^https?:\/\//i.test(url) ? url : null;
  });
  protected readonly statuses = STATUS;
  protected readonly jobTitle = jobTitle;

  constructor() {
    reloadWhile(this.application, this.inProgress, 3000);
  }

  protected approve(): Promise<boolean> {
    return this.decide(
      () => this.service.approve(this.id()),
      'Approved. The documents are being written.',
    );
  }

  protected reject(): Promise<boolean> {
    return this.decide(() => this.service.reject(this.id()), 'Rejected');
  }

  protected documentUrl(type: 'FitReport' | 'Resume' | 'CoverLetter'): string {
    return `/api/job-applications/${this.id()}/documents/${type}`;
  }

  private decide(request: () => Promise<Application>, message: string): Promise<boolean> {
    return this.action.run(async () => this.application.set(await request()), message);
  }
}
