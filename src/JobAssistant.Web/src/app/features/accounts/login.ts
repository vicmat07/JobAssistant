import { HttpErrorResponse } from '@angular/common/http';
import { booleanAttribute, Component, inject, input, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButton } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { describeError } from '../../shared/describe-error';
import { AccountService } from './account.service';

/** Logs in, or creates an account and then logs in. */
@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, MatButton, MatFormFieldModule, MatInput, RouterLink],
  templateUrl: './login.html',
})
export class Login {
  private readonly account = inject(AccountService);
  private readonly router = inject(Router);

  readonly register = input(false, { transform: booleanAttribute });
  readonly returnUrl = input<string>();

  protected readonly form = new FormGroup({
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email],
    }),
    password: new FormControl('', { nonNullable: true, validators: Validators.required }),
    twoFactorCode: new FormControl('', { nonNullable: true }),
  });
  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly needsCode = signal(false);

  /** An example of the report the app makes, for the picture beside the form. */
  protected readonly example = [
    {
      requirement: 'C# and .NET',
      evidence: 'Built the billing API',
      width: '100%',
      fill: 'bg-white',
    },
    { requirement: 'SQL Server', evidence: '4 years at Contoso', width: '100%', fill: 'bg-white' },
    { requirement: 'Azure', evidence: 'Moved one service', width: '50%', fill: 'bg-[#ffc53d]' },
    { requirement: 'Kubernetes', evidence: 'No evidence', width: '6%', fill: 'bg-[#ff9d8f]' },
  ];

  protected async submit(): Promise<void> {
    if (this.form.invalid || this.busy()) return;

    this.busy.set(true);
    this.error.set(null);
    const { twoFactorCode, ...credentials } = this.form.getRawValue();
    try {
      if (this.register()) await this.account.register(credentials);
      await this.account.logIn(twoFactorCode ? { ...credentials, twoFactorCode } : credentials);
      await this.router.navigateByUrl(this.returnUrl() ?? '/');
    } catch (error) {
      this.error.set(this.explain(error));
    } finally {
      this.busy.set(false);
    }
  }

  private explain(error: unknown): string | null {
    if (!(error instanceof HttpErrorResponse) || error.status !== 401) return describeError(error);

    switch ((error.error as { detail?: string } | null)?.detail) {
      case 'RequiresTwoFactor':
        this.needsCode.set(true);
        return null;
      case 'LockedOut':
        return 'Too many failed attempts. Wait five minutes and try again.';
      default:
        return this.needsCode()
          ? 'The email, password or code is wrong.'
          : 'The email or password is wrong.';
    }
  }
}
