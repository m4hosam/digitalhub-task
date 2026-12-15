import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Button, ButtonDirective } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { finalize } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { DemoAccount } from '../../../../environments/environment.model';
import { ApiError, asApiError } from '../../../core/api/api-error';
import { roomsReturnUrl } from '../../../core/auth/auth.guard';
import { AuthService } from '../../../core/auth/auth.service';
import { I18n } from '../../../core/i18n/i18n';
import { ErrorMessage } from '../../../shared/error-message/error-message';
import { AuthLayout } from '../auth-layout/auth-layout';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, RouterLink, Button, ButtonDirective, InputText, AuthLayout, ErrorMessage],
  templateUrl: './login.html',
  styleUrls: ['../auth-form.css', './login.css'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Login {
  private readonly formBuilder = inject(FormBuilder).nonNullable;
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly i18n = inject(I18n);
  protected readonly registeredUsername = this.router.currentNavigation()?.extras.state?.['registeredUsername'] as string | undefined;
  protected readonly returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
  protected readonly form = this.formBuilder.group({
    username: [this.registeredUsername ?? '', [Validators.required, Validators.maxLength(32)]],
    password: ['', [Validators.required, Validators.maxLength(128)]],
  });
  protected readonly pending = signal<string | null>(null);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly showPassword = signal(false);
  protected readonly expired = this.route.snapshot.queryParamMap.get('expired') === '1';
  protected readonly demoAccounts = environment.demoAccounts;

  protected togglePassword(): void {
    this.showPassword.update((visible) => !visible);
  }

  protected useDemo({ username, password }: DemoAccount): void {
    if (this.pending()) {
      return;
    }
    this.form.setValue({ username, password });
    this.signIn(username);
  }

  protected signIn(source = 'manual'): void {
    if (this.pending()) {
      return;
    }
    const credentials = this.form.getRawValue();
    credentials.username = credentials.username.trim();
    this.form.controls.username.setValue(credentials.username);
    this.form.markAllAsTouched();
    this.error.set(null);

    if (this.form.invalid) {
      return;
    }

    this.pending.set(source);
    this.auth.login(credentials).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.pending.set(null)),
    ).subscribe({
      next: () => {
        void this.router.navigateByUrl(
          roomsReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl')),
          { replaceUrl: true },
        );
      },
      error: (failure: unknown) => this.error.set(asApiError(failure)),
    });
  }
}
