import { DatePipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, computed, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIcon } from '@angular/material/icon';
import { MatSlideToggle } from '@angular/material/slide-toggle';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { injectAction } from '../../shared/action';
import { LoadState } from '../../shared/load-state';
import { reloadWhile } from '../../shared/reload-while';
import { ProfileSummary } from '../profiles/profile.models';
import { JobSearchDialog } from './job-search-dialog';
import { isRunning, JobSearch } from './job-search.models';
import { JobSearchService } from './job-search.service';

@Component({
  selector: 'app-job-search-list',
  imports: [DatePipe, LoadState, MatButton, MatIcon, MatSlideToggle, RouterLink],
  templateUrl: './job-search-list.html',
})
export class JobSearchList {
  private readonly dialog = inject(MatDialog);
  private readonly service = inject(JobSearchService);

  protected readonly action = injectAction();
  protected readonly profiles = httpResource<ProfileSummary[]>(
    () => '/api/profiles?status=Approved',
  );
  protected readonly searches = httpResource<JobSearch[]>(() => '/api/job-searches');
  /** Which searches run is decided when the list is loaded, and it is loaded regularly. */
  protected readonly items = computed(() => {
    const now = Date.now();
    return this.searches.hasValue()
      ? this.searches.value().map((search) => ({ search, running: isRunning(search, now) }))
      : [];
  });

  constructor() {
    reloadWhile(this.searches, () => true, 5000);
  }

  protected profileName(id: string): string {
    return (this.profiles.hasValue() && this.profiles.value().find((x) => x.id === id)?.name) || '';
  }

  protected async create(profiles: ProfileSummary[]): Promise<void> {
    const dialog = this.dialog.open<JobSearchDialog, ProfileSummary[], boolean>(JobSearchDialog, {
      data: profiles,
      width: '560px',
    });
    if (await firstValueFrom(dialog.afterClosed())) this.searches.reload();
  }

  protected async setActive(search: JobSearch, toggle: MatSlideToggle): Promise<void> {
    const changed = await this.action.run(
      () => this.service.setActive(search.id, toggle.checked),
      toggle.checked ? 'Search started' : 'Search stopped',
    );
    if (changed) this.searches.reload();
    else toggle.checked = search.isActive;
  }
}
