import { createProfileForm, experienceGroup, toProfileDetails } from './profile-form';
import { Profile } from './profile.models';

const profile: Profile = {
  id: '1',
  status: 'Draft',
  name: 'Jane Doe',
  summary: 'Engineer',
  email: null,
  phone: null,
  location: 'Lisbon',
  experienceItems: [
    {
      employer: 'Contoso',
      title: 'Engineer',
      fromDate: '2021-03-01',
      toDate: null,
      description: 'Built APIs',
      technologies: ['C#', 'SQL Server'],
    },
  ],
  educationItems: [
    { institution: 'University', description: 'BSc', fromDate: null, toDate: '2020-06-01' },
  ],
  languages: [{ language: 'English', fluency: 'Native' }],
  skills: [{ name: 'C#', proficiency: 'Advanced' }],
};

describe('profile form', () => {
  it('sends back what it was given', () => {
    const details = toProfileDetails(createProfileForm(profile));

    expect(details.experienceItems).toEqual(profile.experienceItems);
    expect(details.educationItems).toEqual(profile.educationItems);
    expect(details.languages).toEqual(profile.languages);
    expect(details.skills).toEqual(profile.skills);
    expect(details.location).toBe('Lisbon');
  });

  it('asks for a start date the import could not find', () => {
    const imported = { ...profile.experienceItems[0], fromDate: '0001-01-01' };

    const form = createProfileForm({ ...profile, experienceItems: [imported] });

    expect(form.controls.experienceItems.at(0).controls.fromDate.value).toBe('');
    expect(form.valid).toBe(false);
  });

  it('rejects a job that ends before it starts', () => {
    const job = { ...profile.experienceItems[0], toDate: '2020-01-01' };

    expect(experienceGroup(job).hasError('period')).toBe(true);
  });

  it('needs at least one job and one skill', () => {
    const form = createProfileForm(profile);
    expect(form.valid).toBe(true);

    form.controls.skills.clear();

    expect(form.valid).toBe(false);
  });

  it('ignores empty technologies', () => {
    const form = createProfileForm(profile);
    form.controls.experienceItems.at(0).controls.technologies.setValue(' C#, , Azure ,');

    expect(toProfileDetails(form).experienceItems[0].technologies).toEqual(['C#', 'Azure']);
  });
});
