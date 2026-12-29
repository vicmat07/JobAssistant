import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButton } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { injectAction } from '../../shared/action';
import { REQUIRED_TEXT } from '../../shared/validators';
import { ProfileSummary } from '../profiles/profile.models';
import { JobSearchService } from './job-search.service';

/** Creates a search for one of the given profiles. Closes with true when it was created. */
@Component({
  imports: [
    MatButton,
    MatDialogModule,
    MatFormFieldModule,
    MatInput,
    MatSelectModule,
    ReactiveFormsModule,
  ],
  template: `
    <h2 mat-dialog-title>New job search</h2>
    <form [formGroup]="form" (ngSubmit)="create()">
      <mat-dialog-content>
        <div class="grid gap-x-4 gap-y-3 pt-2 sm:grid-cols-2">
          <mat-form-field class="sm:col-span-2" appearance="outline">
            <mat-label>Profile</mat-label>
            <mat-select formControlName="candidateProfileId">
              @for (profile of profiles; track profile.id) {
                <mat-option [value]="profile.id">{{ profile.name }}</mat-option>
              }
            </mat-select>
          </mat-form-field>
          <mat-form-field appearance="outline">
            <mat-label>Keyword</mat-label>
            <input matInput formControlName="query" maxlength="100" />
            <mat-hint>A technology or job title</mat-hint>
            <mat-error>Enter a keyword</mat-error>
          </mat-form-field>
          <mat-form-field appearance="outline">
            <mat-label>Region</mat-label>
            <input matInput formControlName="region" maxlength="100" placeholder="europe" />
            <mat-hint>Empty for everywhere</mat-hint>
          </mat-form-field>
          <mat-form-field appearance="outline">
            <mat-label>Matches per run</mat-label>
            <input matInput type="number" min="1" max="20" formControlName="maxResults" />
            <mat-error>Enter a number from 1 to 20</mat-error>
          </mat-form-field>
          <mat-form-field appearance="outline">
            <mat-label>Hours between runs</mat-label>
            <input matInput type="number" min="1" max="168" formControlName="intervalHours" />
            <mat-error>Enter a number from 1 to 168</mat-error>
          </mat-form-field>
        </div>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" mat-dialog-close>Cancel</button>
        <button matButton="filled" type="submit" [disabled]="action.busy()">Start search</button>
      </mat-dialog-actions>
    </form>
  `,
})
export class JobSearchDialog {
  private readonly service = inject(JobSearchService);
  private readonly dialog = inject(MatDialogRef);
  protected readonly profiles = inject<ProfileSummary[]>(MAT_DIALOG_DATA);
  protected readonly action = injectAction();
  protected readonly form = new FormGroup({
    candidateProfileId: new FormControl(this.profiles[0].id, { nonNullable: true }),
    query: new FormControl('', { nonNullable: true, validators: REQUIRED_TEXT }),
    region: new FormControl('', { nonNullable: true }),
    maxResults: new FormControl(5, {
      nonNullable: true,
      validators: [
        Validators.required,
        Validators.pattern(/^\d+$/),
        Validators.min(1),
        Validators.max(20),
      ],
    }),
    intervalHours: new FormControl(24, {
      nonNullable: true,
      validators: [
        Validators.required,
        Validators.pattern(/^\d+$/),
        Validators.min(1),
        Validators.max(168),
      ],
    }),
  });

  protected async create(): Promise<void> {
    if (this.form.invalid) return;

    const value = this.form.getRawValue();
    const created = await this.action.run(
      () => this.service.create({ ...value, region: value.region.trim() || null }),
      'Search started',
    );
    if (created) this.dialog.close(true);
  }
}
