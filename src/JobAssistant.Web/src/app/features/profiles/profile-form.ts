import {
  AbstractControl,
  FormArray,
  FormControl,
  FormGroup,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { REQUIRED_TEXT } from '../../shared/validators';
import {
  Education,
  Experience,
  LanguageLevel,
  Profile,
  ProfileDetails,
  SkillLevel,
} from './profile.models';

/** What the API sends for a start date that an import could not find. */
const MISSING_DATE = '0001-01-01';

const text = (value: string | null = '') => new FormControl(value ?? '', { nonNullable: true });
const requiredText = (value = '') =>
  new FormControl(value, { nonNullable: true, validators: REQUIRED_TEXT });
const date = (value: string | null = null) => text(value === MISSING_DATE ? '' : value);

/** Dates such as 2021-03-01 sort like text. */
function endsAfterStart(control: AbstractControl): ValidationErrors | null {
  const { fromDate, toDate } = control.value as { fromDate: string; toDate: string };
  return fromDate && toDate && toDate < fromDate ? { period: true } : null;
}

export function experienceGroup(item?: Experience) {
  const group = new FormGroup(
    {
      employer: requiredText(item?.employer),
      title: requiredText(item?.title),
      fromDate: date(item?.fromDate),
      toDate: date(item?.toDate),
      description: requiredText(item?.description),
      technologies: text(item?.technologies.join(', ')),
    },
    endsAfterStart,
  );
  group.controls.fromDate.addValidators(Validators.required);
  group.controls.fromDate.updateValueAndValidity();
  return group;
}

export function educationGroup(item?: Education) {
  return new FormGroup(
    {
      institution: requiredText(item?.institution),
      description: requiredText(item?.description),
      fromDate: date(item?.fromDate),
      toDate: date(item?.toDate),
    },
    endsAfterStart,
  );
}

export function skillGroup(name = '', proficiency: SkillLevel = 'Intermediate') {
  return new FormGroup({
    name: requiredText(name),
    proficiency: new FormControl<SkillLevel>(proficiency, { nonNullable: true }),
  });
}

export function languageGroup(language = '', fluency: LanguageLevel = 'Intermediate') {
  return new FormGroup({
    language: requiredText(language),
    fluency: new FormControl<LanguageLevel>(fluency, { nonNullable: true }),
  });
}

/** Without a profile, the form has the one job and skill that every profile needs. */
export function createProfileForm(profile?: Profile) {
  return new FormGroup({
    name: requiredText(profile?.name),
    summary: text(profile?.summary),
    email: new FormControl(profile?.email ?? '', {
      nonNullable: true,
      validators: Validators.email,
    }),
    phone: text(profile?.phone),
    location: text(profile?.location),
    experienceItems: new FormArray(
      profile ? profile.experienceItems.map(experienceGroup) : [experienceGroup()],
      Validators.required,
    ),
    skills: new FormArray(
      profile ? profile.skills.map((x) => skillGroup(x.name, x.proficiency)) : [skillGroup()],
      Validators.required,
    ),
    educationItems: new FormArray((profile?.educationItems ?? []).map(educationGroup)),
    languages: new FormArray(
      (profile?.languages ?? []).map((x) => languageGroup(x.language, x.fluency)),
    ),
  });
}

export type ProfileForm = ReturnType<typeof createProfileForm>;

export function toProfileDetails(form: ProfileForm): ProfileDetails {
  const value = form.getRawValue();
  return {
    ...value,
    experienceItems: value.experienceItems.map((x) => ({
      ...x,
      toDate: x.toDate || null,
      technologies: x.technologies
        .split(',')
        .map((name) => name.trim())
        .filter((name) => name),
    })),
    educationItems: value.educationItems.map((x) => ({
      ...x,
      fromDate: x.fromDate || null,
      toDate: x.toDate || null,
    })),
  };
}
