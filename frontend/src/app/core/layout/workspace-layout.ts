import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { Button } from 'primeng/button';
import { Toast } from 'primeng/toast';
import { finalize } from 'rxjs';
import { Brand } from '../../shared/brand/brand';
import { ConfirmDialog } from '../../shared/confirm-dialog/confirm-dialog';
import { ErrorMessage } from '../../shared/error-message/error-message';
import { LanguageSwitch } from '../../shared/language-switch/language-switch';
import { ApiError, asApiError } from '../api/api-error';
import { AuthService } from '../auth/auth.service';
import { I18n } from '../i18n/i18n';

@Component({
  selector: 'app-workspace-layout',
  imports: [RouterOutlet, RouterLink, Button, Toast, Brand, ConfirmDialog, ErrorMessage, LanguageSwitch],
  templateUrl: './workspace-layout.html',
  styleUrl: './workspace-layout.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WorkspaceLayout {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly i18n = inject(I18n);
  protected readonly user = this.auth.user;
  protected readonly initials = computed(() =>
    this.user()?.displayName.trim().split(/\s+/).slice(0, 2).map((name) => name[0]).join('').toUpperCase(),
  );
  protected readonly signingOut = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected signOut(): void {
    if (this.signingOut()) {
      return;
    }
    this.error.set(null);
    this.signingOut.set(true);
    this.auth.logout().pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.signingOut.set(false)),
    ).subscribe({
      next: () => { void this.router.navigate(['/login'], { replaceUrl: true }); },
      error: (failure: unknown) => this.error.set(asApiError(failure)),
    });
  }
}
