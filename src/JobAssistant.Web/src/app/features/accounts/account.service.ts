import { HttpClient, HttpContext, HttpContextToken, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** For requests where 401 is an expected answer, so the user is not sent to the login page. */
export const EXPECTS_UNAUTHORIZED = new HttpContextToken(() => false);

export interface Credentials {
  email: string;
  password: string;
  twoFactorCode?: string;
}

/**
 * Logs in with a cookie that scripts cannot read, so there is no token here that could be stolen. Whether
 * somebody is logged in is therefore something only the API knows.
 */
@Injectable({ providedIn: 'root' })
export class AccountService {
  private readonly http = inject(HttpClient);
  private readonly context = new HttpContext().set(EXPECTS_UNAUTHORIZED, true);
  private readonly currentEmail = signal<string | null>(null);

  /** The email of the user, or null when nobody is logged in. */
  readonly email = this.currentEmail.asReadonly();

  async isLoggedIn(): Promise<boolean> {
    if (this.currentEmail()) return true;

    try {
      const info = await firstValueFrom(
        this.http.get<{ email: string }>('/api/account/manage/info', { context: this.context }),
      );
      this.currentEmail.set(info.email);
      return true;
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 401) return false;
      throw error;
    }
  }

  async register({ email, password }: Credentials): Promise<void> {
    await firstValueFrom(this.http.post('/api/account/register', { email, password }));
  }

  async logIn(credentials: Credentials): Promise<void> {
    await firstValueFrom(
      this.http.post('/api/account/login?useCookies=true', credentials, { context: this.context }),
    );
    this.currentEmail.set(credentials.email);
  }

  async logOut(): Promise<void> {
    await firstValueFrom(this.http.post('/api/account/logout', null));
    this.forget();
  }

  async changePassword(oldPassword: string, newPassword: string): Promise<void> {
    await firstValueFrom(this.http.post('/api/account/manage/info', { oldPassword, newPassword }));
  }

  /** The API no longer accepts the login. */
  forget(): void {
    this.currentEmail.set(null);
  }
}
