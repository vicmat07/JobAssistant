import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButton } from '@angular/material/button';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { injectAction } from '../../shared/action';
import { AccountService } from './account.service';

@Component({
  imports: [ReactiveFormsModule, MatButton, MatDialogModule, MatFormFieldModule, MatInput],
  template: `
    <h2 mat-dialog-title>Change password</h2>
    <form [formGroup]="form" (ngSubmit)="save()">
      <mat-dialog-content>
        <div class="flex flex-col gap-2 pt-2">
          <mat-form-field appearance="outline">
            <mat-label>Current password</mat-label>
            <input
              matInput
              type="password"
              formControlName="current"
              autocomplete="current-password"
            />
            <mat-error>Enter your current password</mat-error>
          </mat-form-field>
          <mat-form-field appearance="outline" subscriptSizing="dynamic">
            <mat-label>New password</mat-label>
            <input matInput type="password" formControlName="next" autocomplete="new-password" />
            <mat-hint
              >At least 8 characters, with upper and lower case, a digit and a symbol</mat-hint
            >
            <mat-error>Enter a new password</mat-error>
          </mat-form-field>
        </div>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" mat-dialog-close>Cancel</button>
        <button matButton="filled" type="submit" [disabled]="action.busy()">Change password</button>
      </mat-dialog-actions>
    </form>
  `,
})
export class PasswordDialog {
  private readonly account = inject(AccountService);
  private readonly dialog = inject(MatDialogRef);
  protected readonly action = injectAction();
  protected readonly form = new FormGroup({
    current: new FormControl('', { nonNullable: true, validators: Validators.required }),
    next: new FormControl('', { nonNullable: true, validators: Validators.required }),
  });

  protected async save(): Promise<void> {
    if (this.form.invalid) return;

    const { current, next } = this.form.getRawValue();
    const changed = await this.action.run(
      () => this.account.changePassword(current, next),
      'Password changed',
    );
    if (changed) this.dialog.close();
  }
}
