import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialog, MatDialogModule } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';

interface Question {
  title: string;
  text: string;
  confirm: string;
}

@Component({
  imports: [MatButton, MatDialogModule],
  template: `
    <h2 mat-dialog-title>{{ question.title }}</h2>
    <mat-dialog-content>{{ question.text }}</mat-dialog-content>
    <mat-dialog-actions align="end">
      <button matButton type="button" [mat-dialog-close]="false">Cancel</button>
      <button matButton="filled" type="button" [mat-dialog-close]="true">
        {{ question.confirm }}
      </button>
    </mat-dialog-actions>
  `,
})
class ConfirmDialog {
  protected readonly question = inject<Question>(MAT_DIALOG_DATA);
}

/** Resolves to true only when the user confirms. */
export async function confirm(dialog: MatDialog, question: Question): Promise<boolean> {
  const answer = dialog.open<ConfirmDialog, Question, boolean>(ConfirmDialog, {
    data: question,
    maxWidth: 440,
  });
  return (await firstValueFrom(answer.afterClosed())) === true;
}
