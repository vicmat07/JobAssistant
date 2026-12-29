import { Component, inject } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIcon } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AccountService } from '../features/accounts/account.service';
import { PasswordDialog } from '../features/accounts/password-dialog';
import { injectAction } from '../shared/action';

/** The header and navigation around every page of a user who is logged in. */
@Component({
  selector: 'app-shell',
  imports: [MatIconButton, MatIcon, MatMenuModule, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './shell.html',
})
export class Shell {
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);
  private readonly action = injectAction();
  protected readonly account = inject(AccountService);
  protected readonly links = [
    { path: '/applications', label: 'Applications' },
    { path: '/profiles', label: 'Profiles' },
    { path: '/searches', label: 'Job searches' },
  ];

  protected changePassword(): void {
    this.dialog.open(PasswordDialog, { width: '440px' });
  }

  protected async logOut(): Promise<void> {
    if (await this.action.run(() => this.account.logOut()))
      await this.router.navigateByUrl('/login');
  }
}
