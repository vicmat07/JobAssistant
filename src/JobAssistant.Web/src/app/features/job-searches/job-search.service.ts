import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { JobSearch, NewJobSearch } from './job-search.models';

@Injectable({ providedIn: 'root' })
export class JobSearchService {
  private readonly http = inject(HttpClient);

  create(search: NewJobSearch): Promise<JobSearch> {
    return firstValueFrom(this.http.post<JobSearch>('/api/job-searches', search));
  }

  setActive(id: string, isActive: boolean): Promise<JobSearch> {
    const action = isActive ? 'activate' : 'deactivate';
    return firstValueFrom(this.http.post<JobSearch>(`/api/job-searches/${id}/${action}`, null));
  }
}
