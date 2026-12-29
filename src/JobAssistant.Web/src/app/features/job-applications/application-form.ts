import { httpResource } from '@angular/common/http';
import { Component, effect, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButton } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { injectAction } from '../../shared/action';
import { LoadState } from '../../shared/load-state';
import { REQUIRED_TEXT } from '../../shared/validators';
import { ProfileSummary } from '../profiles/profile.models';
import { ApplicationService } from './application.service';

@Component({
  selector: 'app-application-form',
  imports: [
    LoadState,
    MatButton,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    ReactiveFormsModule,
    RouterLink,
  ],
  templateUrl: './application-form.html',
})
export class ApplicationForm {
  private readonly service = inject(ApplicationService);
  private readonly router = inject(Router);

  protected readonly action = injectAction();
  protected readonly profiles = httpResource<ProfileSummary[]>(
    () => '/api/profiles?status=Approved',
  );
  protected readonly form = new FormGroup({
    candidateProfileId: new FormControl('', { nonNullable: true, validators: Validators.required }),
    jobDescription: new FormControl('', { nonNullable: true, validators: REQUIRED_TEXT }),
    jobTitle: new FormControl('', { nonNullable: true }),
    companyName: new FormControl('', { nonNullable: true }),
    jobUrl: new FormControl('', {
      nonNullable: true,
      validators: Validators.pattern(/^https?:\/\/\S+$/),
    }),
  });

  constructor() {
    effect(() => {
      const [first] = this.profiles.hasValue() ? this.profiles.value() : [];
      if (first) this.form.controls.candidateProfileId.setValue(first.id);
    });
  }

  protected async submit(): Promise<void> {
    if (this.form.invalid) return;

    const { jobTitle, companyName, jobUrl, ...required } = this.form.getRawValue();
    let id = '';
    const submitted = await this.action.run(async () => {
      id = await this.service.submit({
        ...required,
        jobTitle: jobTitle.trim() || null,
        companyName: companyName.trim() || null,
        jobUrl: jobUrl || null,
      });
    });
    if (submitted) await this.router.navigate(['/applications', id]);
  }
}
