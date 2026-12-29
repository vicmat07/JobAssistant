import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';

function notBlank(control: AbstractControl<string>): ValidationErrors | null {
  return control.value.trim() ? null : { required: true };
}

/** For text that has to be more than spaces. Validators.required also marks the field as required. */
export const REQUIRED_TEXT = [Validators.required, notBlank];
