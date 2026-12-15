import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it } from 'vitest';
import { ApiError } from '../../core/api/api-error';
import { I18n } from '../../core/i18n/i18n';
import { ErrorMessage } from './error-message';

describe('ErrorMessage language', () => {
  afterEach(() => {
    TestBed.inject(I18n).setLanguage('en');
    TestBed.tick();
    localStorage.removeItem('digitalhub.language');
  });

  it('updates an existing API error and field details when the language changes', () => {
    const fixture = TestBed.createComponent(ErrorMessage);
    const i18n = TestBed.inject(I18n);
    i18n.setLanguage('en');
    fixture.componentRef.setInput('retryable', true);
    fixture.componentRef.setInput('error', new ApiError(400, {
      messageKey: 'validation_failed',
      traceId: 'test',
      messageEn: 'Check the request.',
      messageAr: 'تحقّق من الطلب.',
      details: {
        title: [{ messageEn: 'Enter a title.', messageAr: 'أدخل عنوانًا.' }],
        startTime: [{ messageEn: 'Enter a start time.' }],
      },
    }, 'requestFailed'));
    fixture.detectChanges();

    const text = () => (fixture.nativeElement as HTMLElement).textContent;
    expect(text()).toContain('Check the request.');
    expect(text()).toContain('Enter a title.');

    i18n.setLanguage('ar');
    fixture.detectChanges();

    expect(text()).toContain('تحقّق من الطلب.');
    expect(text()).toContain('أدخل عنوانًا.');
    expect(text()).toContain('Enter a start time.');
    expect(text()).toContain('حاول مرة أخرى');
    expect(text()).not.toContain('Check the request.');
  });

  it('localizes the fallback when there is no API error body', () => {
    const fixture = TestBed.createComponent(ErrorMessage);
    TestBed.inject(I18n).setLanguage('ar');
    fixture.componentRef.setInput('error', new ApiError(0, null, 'networkError'));
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('تعذّر الاتصال بـ DigitalHub');
  });
});
