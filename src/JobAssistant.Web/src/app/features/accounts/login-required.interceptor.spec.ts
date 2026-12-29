import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { AccountService } from './account.service';
import { loginRequiredInterceptor } from './login-required.interceptor';

describe('loginRequiredInterceptor', () => {
  let http: HttpTestingController;
  let account: AccountService;
  const router = { url: '/profiles', navigate: vi.fn() };

  beforeEach(() => {
    router.navigate.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([loginRequiredInterceptor])),
        provideHttpClientTesting(),
        { provide: Router, useValue: router },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    account = TestBed.inject(AccountService);
  });

  const unauthorized = { status: 401, statusText: 'Unauthorized' };

  it('sends the user to the login page when the login has expired', async () => {
    const login = account.logIn({ email: 'jane@example.com', password: 'secret' });
    http.expectOne('/api/account/login?useCookies=true').flush(null);
    await login;

    TestBed.inject(HttpClient)
      .get('/api/profiles')
      .subscribe({ error: () => undefined });
    http.expectOne('/api/profiles').flush(null, unauthorized);

    expect(account.email()).toBeNull();
    expect(router.navigate).toHaveBeenCalledWith(['/login'], {
      queryParams: { returnUrl: '/profiles' },
    });
  });

  it('leaves a failed login to the login page', async () => {
    const login = account.logIn({ email: 'jane@example.com', password: 'wrong' });
    http.expectOne('/api/account/login?useCookies=true').flush(null, unauthorized);

    await expect(login).rejects.toMatchObject({ status: 401 });
    expect(router.navigate).not.toHaveBeenCalled();
  });
});
