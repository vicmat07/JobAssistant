import { httpResource } from '@angular/common/http';
import { Component, computed, effect, untracked } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatProgressBar } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { Badge } from '../../shared/badge';
import { LoadState } from '../../shared/load-state';
import { reloadWhile } from '../../shared/reload-while';
import { ImportButton } from '../profile-imports/import-button';
import { ProfileImport } from '../profile-imports/profile-import.models';
import { ProfileSummary } from './profile.models';

const ONE_DAY = 24 * 60 * 60 * 1000;

@Component({
  selector: 'app-profile-list',
  imports: [Badge, ImportButton, LoadState, MatButton, MatIcon, MatProgressBar, RouterLink],
  templateUrl: './profile-list.html',
})
export class ProfileList {
  protected readonly imports = httpResource<ProfileImport[]>(() => '/api/profile-imports');
  protected readonly profiles = httpResource<ProfileSummary[]>(() => '/api/profiles');

  /** Drafts first, because they wait for the user. */
  protected readonly sorted = computed(() =>
    this.profiles.hasValue()
      ? [...this.profiles.value()].sort(
          (a, b) => Number(b.status === 'Draft') - Number(a.status === 'Draft'),
        )
      : [],
  );
  protected readonly running = computed(() => this.importsWith('Pending'));
  protected readonly failed = computed(() =>
    this.importsWith('Failed').filter((x) => Date.now() - Date.parse(x.createdAt) < ONE_DAY),
  );

  constructor() {
    reloadWhile(this.imports, () => this.countImports('Pending') > 0, 3000);

    // A completed import has added a draft.
    const completed = computed(() => this.countImports('Completed'));
    effect(() => {
      if (completed() > 0) untracked(() => this.profiles.reload());
    });
  }

  private importsWith(status: ProfileImport['status']): ProfileImport[] {
    return this.imports.hasValue() ? this.imports.value().filter((x) => x.status === status) : [];
  }

  private countImports(status: ProfileImport['status']): number {
    return this.importsWith(status).length;
  }
}
