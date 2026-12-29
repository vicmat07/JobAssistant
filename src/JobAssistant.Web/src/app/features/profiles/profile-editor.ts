import { httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router, RouterLink } from '@angular/router';
import { injectAction } from '../../shared/action';
import { confirm } from '../../shared/confirm-dialog';
import { LoadState } from '../../shared/load-state';
import { HasUnsavedChanges } from '../../shared/unsaved-changes.guard';
import { ProfileImport } from '../profile-imports/profile-import.models';
import {
  createProfileForm,
  educationGroup,
  experienceGroup,
  languageGroup,
  skillGroup,
  toProfileDetails,
} from './profile-form';
import { LANGUAGE_LEVELS, Profile, SKILL_LEVELS } from './profile.models';
import { ProfileService } from './profile.service';

/** Creates a profile, edits one, or lets the user check and approve an imported draft. */
@Component({
  selector: 'app-profile-editor',
  imports: [
    LoadState,
    MatButton,
    MatFormFieldModule,
    MatIcon,
    MatIconButton,
    MatInputModule,
    MatSelectModule,
    ReactiveFormsModule,
    RouterLink,
  ],
  templateUrl: './profile-editor.html',
  styleUrl: './profile-editor.css',
  host: { '(window:beforeunload)': 'warnBeforeUnload($event)' },
})
export class ProfileEditor implements HasUnsavedChanges {
  private readonly service = inject(ProfileService);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  /** Missing for a new profile. */
  readonly id = input<string>();

  protected readonly action = injectAction();
  protected readonly profile = httpResource<Profile>(() =>
    this.id() ? `/api/profiles/${this.id()}` : undefined,
  );
  protected readonly isDraft = computed(
    () => this.profile.hasValue() && this.profile.value().status === 'Draft',
  );
  private readonly imports = httpResource<ProfileImport[]>(() =>
    this.isDraft() ? '/api/profile-imports' : undefined,
  );
  protected readonly warnings = computed(() =>
    this.imports.hasValue()
      ? (this.imports.value().find((x) => x.candidateProfileId === this.id())?.warnings ?? [])
      : [],
  );
  /** The warnings are what makes approving a draft safe, so it must be clear when they are missing. */
  protected readonly warningsUnavailable = computed(() => !!this.imports.error());

  protected readonly form = signal(createProfileForm());
  protected readonly skillLevels = SKILL_LEVELS;
  protected readonly languageLevels = LANGUAGE_LEVELS;

  protected readonly newExperience = experienceGroup;
  protected readonly newEducation = educationGroup;
  protected readonly newSkill = skillGroup;
  protected readonly newLanguage = languageGroup;

  constructor() {
    effect(() => {
      if (this.profile.hasValue()) this.form.set(createProfileForm(this.profile.value()));
    });
  }

  hasUnsavedChanges(): boolean {
    return this.form().dirty;
  }

  protected warnBeforeUnload(event: BeforeUnloadEvent): void {
    if (this.hasUnsavedChanges()) event.preventDefault();
  }

  protected async save(): Promise<void> {
    const form = this.form();
    if (!this.check()) return;

    const id = this.id();
    const details = toProfileDetails(form);
    const saved = await this.action.run(async () => {
      if (id) this.profile.set(await this.service.update(id, details));
      else await this.service.create(details);
      form.markAsPristine();
    }, 'Profile saved');
    if (saved && !id) await this.router.navigateByUrl('/profiles');
  }

  /** Saves first, so that what is approved is what is on the screen. */
  protected async approve(id: string): Promise<void> {
    const form = this.form();
    if (!this.check()) return;

    const approved = await this.action.run(async () => {
      await this.service.update(id, toProfileDetails(form));
      await this.service.approve(id);
      form.markAsPristine();
    }, 'Profile approved. You can use it for applications now.');
    if (approved) await this.router.navigateByUrl('/profiles');
  }

  protected async discard(id: string): Promise<void> {
    const confirmed = await confirm(this.dialog, {
      title: 'Discard this draft?',
      text: 'The imported profile is deleted. You can import the PDF again.',
      confirm: 'Discard draft',
    });
    if (!confirmed) return;

    const deleted = await this.action.run(async () => {
      await this.service.deleteDraft(id);
      this.form().markAsPristine();
    }, 'Draft discarded');
    if (deleted) await this.router.navigateByUrl('/profiles');
  }

  private check(): boolean {
    const form = this.form();
    if (form.valid) return true;

    form.markAllAsTouched();
    this.snackBar.open('Some details are missing or wrong. They are marked in red.', 'Close', {
      duration: 8000,
    });
    return false;
  }
}
