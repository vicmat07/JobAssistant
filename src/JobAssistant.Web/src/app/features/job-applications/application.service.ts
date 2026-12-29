import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Application, JobSubmission } from './application.models';

@Injectable({ providedIn: 'root' })
export class ApplicationService {
  private readonly http = inject(HttpClient);

  /** Returns the id of the application, which is then processed in the background. */
  async submit(submission: JobSubmission): Promise<string> {
    const response = await firstValueFrom(
      this.http.post<{ referenceId: string }>('/api/job-applications', submission),
    );
    return response.referenceId;
  }

  approve(id: string): Promise<Application> {
    return firstValueFrom(this.http.post<Application>(`/api/job-applications/${id}/approve`, null));
  }

  reject(id: string): Promise<Application> {
    return firstValueFrom(this.http.post<Application>(`/api/job-applications/${id}/reject`, null));
  }
}
