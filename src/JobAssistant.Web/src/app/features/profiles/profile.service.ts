import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Profile, ProfileDetails } from './profile.models';

@Injectable({ providedIn: 'root' })
export class ProfileService {
  private readonly http = inject(HttpClient);

  /** Returns the id of the new profile. */
  create(details: ProfileDetails): Promise<string> {
    return firstValueFrom(this.http.post<string>('/api/profiles', details));
  }

  update(id: string, details: ProfileDetails): Promise<Profile> {
    return firstValueFrom(this.http.put<Profile>(`/api/profiles/${id}`, details));
  }

  approve(id: string): Promise<Profile> {
    return firstValueFrom(this.http.post<Profile>(`/api/profiles/${id}/approve`, null));
  }

  deleteDraft(id: string): Promise<unknown> {
    return firstValueFrom(this.http.delete(`/api/profiles/${id}`));
  }
}
