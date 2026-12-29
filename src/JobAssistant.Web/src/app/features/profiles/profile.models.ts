export type ProfileStatus = 'Draft' | 'Approved';

export const SKILL_LEVELS = ['Beginner', 'Intermediate', 'Advanced'] as const;
export type SkillLevel = (typeof SKILL_LEVELS)[number];

export const LANGUAGE_LEVELS = ['Beginner', 'Intermediate', 'Advanced', 'Native'] as const;
export type LanguageLevel = (typeof LANGUAGE_LEVELS)[number];

export interface ProfileSummary {
  id: string;
  name: string;
  status: ProfileStatus;
}

/** Dates are plain dates such as 2021-03-01. */
export interface ProfileDetails {
  name: string;
  summary: string;
  email: string | null;
  phone: string | null;
  location: string | null;
  experienceItems: Experience[];
  educationItems: Education[];
  languages: { language: string; fluency: LanguageLevel }[];
  skills: { name: string; proficiency: SkillLevel }[];
}

export interface Profile extends ProfileDetails {
  id: string;
  status: ProfileStatus;
}

export interface Experience {
  employer: string;
  title: string;
  fromDate: string;
  toDate: string | null;
  description: string;
  technologies: string[];
}

export interface Education {
  institution: string;
  description: string;
  fromDate: string | null;
  toDate: string | null;
}
