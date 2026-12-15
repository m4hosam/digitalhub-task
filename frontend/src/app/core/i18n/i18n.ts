import { computed, DOCUMENT, effect, inject, Injectable, signal } from '@angular/core';
import { RouterStateSnapshot, TitleStrategy } from '@angular/router';
import { Translation } from 'primeng/api';
import { PrimeNG } from 'primeng/config';
import { ar, arCounts } from './ar';
import { CountKey, CountMessages, en, enCounts, MessageKey } from './en';

export type Language = 'en' | 'ar';

const storageKey = 'digitalhub.language';
const catalogs = { en, ar };
const counts: Record<Language, CountMessages> = { en: enCounts, ar: arCounts };
const locales = { en: 'en-GB', ar: 'ar-EG' };
const numbers = {
  en: new Intl.NumberFormat(locales.en),
  ar: new Intl.NumberFormat(locales.ar),
};
const plurals = {
  en: new Intl.PluralRules(locales.en),
  ar: new Intl.PluralRules(locales.ar),
};

const arabicCalendar: Translation = {
  firstDayOfWeek: 6,
  dayNames: ['الأحد', 'الاثنين', 'الثلاثاء', 'الأربعاء', 'الخميس', 'الجمعة', 'السبت'],
  dayNamesShort: ['أحد', 'اثنين', 'ثلاثاء', 'أربعاء', 'خميس', 'جمعة', 'سبت'],
  dayNamesMin: ['أحد', 'اثن', 'ثلث', 'أرب', 'خمس', 'جمع', 'سبت'],
  monthNames: ['يناير', 'فبراير', 'مارس', 'أبريل', 'مايو', 'يونيو', 'يوليو', 'أغسطس', 'سبتمبر', 'أكتوبر', 'نوفمبر', 'ديسمبر'],
  monthNamesShort: ['يناير', 'فبراير', 'مارس', 'أبريل', 'مايو', 'يونيو', 'يوليو', 'أغسطس', 'سبتمبر', 'أكتوبر', 'نوفمبر', 'ديسمبر'],
  chooseYear: 'اختر السنة',
  chooseMonth: 'اختر الشهر',
  chooseDate: 'اختر التاريخ',
  prevDecade: 'العقد السابق',
  nextDecade: 'العقد التالي',
  prevYear: 'السنة السابقة',
  nextYear: 'السنة التالية',
  prevMonth: 'الشهر السابق',
  nextMonth: 'الشهر التالي',
  prevHour: 'إنقاص الساعة',
  nextHour: 'زيادة الساعة',
  prevMinute: 'إنقاص الدقيقة',
  nextMinute: 'زيادة الدقيقة',
  today: ar.today,
};

@Injectable({ providedIn: 'root' })
export class I18n {
  private readonly document = inject(DOCUMENT);
  private readonly prime = inject(PrimeNG);
  private readonly selectedLanguage = signal<Language>(this.initialLanguage());
  private readonly pageTitle = signal<MessageKey | undefined>(undefined);

  readonly language = this.selectedLanguage.asReadonly();
  /** PrimeNG date picker format: "5 مارس 2026" in Arabic, "05 Mar 2026" in English. */
  readonly dateFormat = computed(() => this.language() === 'ar' ? 'd MM yy' : 'dd M yy');

  constructor() {
    const englishPrime = this.prime.translation;
    effect(() => {
      const language = this.language();
      this.document.documentElement.lang = language;
      this.document.documentElement.dir = language === 'ar' ? 'rtl' : 'ltr';
      this.prime.setTranslation(language === 'ar' ? {
        ...arabicCalendar,
        aria: { ...englishPrime.aria, close: ar.close },
      } : englishPrime);
    });
    effect(() => {
      const title = this.pageTitle();
      const appTitle = this.t('appTitle');
      this.document.title = title ? `${this.t(title)} | ${appTitle}` : appTitle;
    });
  }

  setLanguage(language: Language): void {
    this.selectedLanguage.set(language);
    try {
      this.document.defaultView?.localStorage.setItem(storageKey, language);
    } catch {
      // The language can still change when storage is blocked.
    }
  }

  setPageTitle(key: string | undefined): void {
    this.pageTitle.set(key && Object.hasOwn(en, key) ? key as MessageKey : undefined);
  }

  t(key: MessageKey, value?: string | number): string {
    const language = this.language();
    const message = catalogs[language][key];
    if (value === undefined) {
      return message;
    }
    const formatted = typeof value === 'number' ? numbers[language].format(value) : `\u2068${value}\u2069`;
    return message.replace('{value}', () => formatted);
  }

  count(key: CountKey, value: number): string {
    const language = this.language();
    const messages = counts[language][key];
    const message = messages[plurals[language].select(value)] ?? messages.other;
    return message.replace('{value}', numbers[language].format(value));
  }

  private initialLanguage(): Language {
    try {
      return this.document.defaultView?.localStorage.getItem(storageKey) === 'ar' ? 'ar' : 'en';
    } catch {
      return 'en';
    }
  }
}

@Injectable()
export class LocalizedTitleStrategy extends TitleStrategy {
  private readonly i18n = inject(I18n);

  override updateTitle(snapshot: RouterStateSnapshot): void {
    this.i18n.setPageTitle(this.buildTitle(snapshot));
  }
}
