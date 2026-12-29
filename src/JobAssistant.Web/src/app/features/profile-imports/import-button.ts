import { HttpClient } from '@angular/common/http';
import { Component, inject, output } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatSnackBar } from '@angular/material/snack-bar';
import { firstValueFrom } from 'rxjs';
import { injectAction } from '../../shared/action';

const MAX_FILE_SIZE = 10 * 1024 * 1024;

/** Uploads a PDF resume. The API then turns it into a draft profile in the background. */
@Component({
  selector: 'app-import-button',
  imports: [MatButton, MatIcon],
  template: `
    <button matButton="outlined" type="button" [disabled]="action.busy()" (click)="file.click()">
      <mat-icon>upload_file</mat-icon>
      {{ action.busy() ? 'Uploading…' : 'Import a PDF resume' }}
    </button>
    <input #file hidden type="file" accept="application/pdf,.pdf" (change)="upload(file)" />
  `,
})
export class ImportButton {
  private readonly http = inject(HttpClient);
  private readonly snackBar = inject(MatSnackBar);
  protected readonly action = injectAction();
  readonly uploaded = output();

  protected async upload(input: HTMLInputElement): Promise<void> {
    const file = input.files?.[0];
    input.value = ''; // So that the same file can be chosen again.
    if (!file) return;
    if (file.size > MAX_FILE_SIZE) {
      this.snackBar.open('The file is too large. The limit is 10 MB.', 'Close');
      return;
    }

    const body = new FormData();
    body.append('file', file);
    const accepted = await this.action.run(
      () => firstValueFrom(this.http.post('/api/profile-imports', body)),
      'Uploaded. The draft will be ready in a minute or two.',
    );
    if (accepted) this.uploaded.emit();
  }
}
