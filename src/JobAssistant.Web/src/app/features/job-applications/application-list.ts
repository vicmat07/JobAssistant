import { DatePipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatChipsModule } from '@angular/material/chips';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { Badge } from '../../shared/badge';
import { LoadState } from '../../shared/load-state';
import { reloadWhile } from '../../shared/reload-while';
import { ProfileSummary } from '../profiles/profile.models';
import {
  ApplicationStatus,
  ApplicationSummary,
  isInProgress,
  jobTitle,
  STATUS,
} from './application.models';

/** The newest applications. The filters are in the address, so that they survive going back. */
@Component({
  selector: 'app-application-list',
  imports: [
    Badge,
    DatePipe,
    LoadState,
    MatButton,
    MatChipsModule,
    MatFormFieldModule,
    MatIcon,
    MatSelectModule,
    RouterLink,
  ],
  templateUrl: './application-list.html',
})
export class ApplicationList {
  private readonly router = inject(Router);

  readonly status = input<ApplicationStatus>();
  readonly profile = input<string>();

  protected readonly statuses = STATUS;
  protected readonly jobTitle = jobTitle;
  protected readonly filters: ApplicationStatus[] = [
    'AwaitingApproval',
    'Completed',
    'NotMatched',
    'Rejected',
    'Failed',
  ];
  protected readonly profiles = httpResource<ProfileSummary[]>(
    () => '/api/profiles?status=Approved',
  );
  protected readonly applications = httpResource<ApplicationSummary[]>(() => ({
    url: '/api/job-applications',
    params: {
      ...(this.status() && { status: this.status()! }),
      ...(this.profile() && { candidateProfileId: this.profile()! }),
    },
  }));

  private readonly inProgress = computed(
    () =>
      this.applications.hasValue() && this.applications.value().some((x) => isInProgress(x.status)),
  );

  constructor() {
    reloadWhile(this.applications, this.inProgress, 3000);
    // Searches add applications at any time.
    reloadWhile(this.applications, () => !this.inProgress(), 20000);
  }

  protected filter(params: { status?: string | null; profile?: string | null }): void {
    void this.router.navigate([], { queryParams: params, queryParamsHandling: 'merge' });
  }

  protected profileName(id: string): string {
    return (this.profiles.hasValue() && this.profiles.value().find((x) => x.id === id)?.name) || '';
  }
}
