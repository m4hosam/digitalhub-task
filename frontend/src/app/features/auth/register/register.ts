import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Button, ButtonDirective } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { catchError, EMPTY, finalize, switchMap } from 'rxjs';
import { ApiError, asApiError } from '../../../core/api/api-error';
import { roomsReturnUrl } from '../../../core/auth/auth.guard';
import { AuthService } from '../../../core/auth/auth.service';
import { I18n } from '../../../core/i18n/i18n';
import { ErrorMessage } from '../../../shared/error-message/error-message';
import { AuthLayout } from '../auth-layout/auth-layout';

@Component({
  selector: 'app-register',
  imports: [ReactiveFormsModule, RouterLink, Button, ButtonDirective, InputText, AuthLayout, ErrorMessage],
  templateUrl: './register.html',
  styleUrl: '../auth-form.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Register {
  private readonly formBuilder = inject(FormBuilder).nonNullable;
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly i18n = inject(I18n);
  protected readonly returnUrl = inject(ActivatedRoute).snapshot.queryParamMap.get('returnUrl');
  protected readonly form = this.formBuilder.group({
    displayName: ['', [Validators.required, Validators.maxLength(100)]],
    username: ['', [Validators.required, Validators.pattern('[A-Za-z0-9][A-Za-z0-9._-]{2,31}')]],
    password: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(128)]],
  });
  protected readonly pending = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly showPassword = signal(false);

  protected togglePassword(): void {
    this.showPassword.update((visible) => !visible);
  }

  protected register(): void {
    if (this.pending()) {
      return;
    }

    const { displayName, username } = this.form.getRawValue();
    this.form.patchValue({ displayName: displayName.trim(), username: username.trim() });
    this.form.markAllAsTouched();
    this.error.set(null);

    if (this.form.invalid) {
      return;
    }

    const registration = this.form.getRawValue();
    this.pending.set(true);
    this.auth.register(registration).pipe(
      switchMap((profile) => this.auth.login({ username: profile.username, password: registration.password }).pipe(
        catchError(() => {
          void this.router.navigate(['/login'], {
            queryParams: { returnUrl: this.returnUrl },
            state: { registeredUsername: profile.username },
            replaceUrl: true,
          });
          return EMPTY;
        }),
      )),
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.pending.set(false)),
    ).subscribe({
      next: () => {
        void this.router.navigateByUrl(roomsReturnUrl(this.returnUrl), { replaceUrl: true });
      },
      error: (failure: unknown) => this.error.set(asApiError(failure)),
    });
  }
}
