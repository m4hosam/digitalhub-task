export interface DemoAccount {
  username: string;
  password: string;
  name: string;
  initials: string;
  accent: 'sage' | 'sand';
}

export interface Environment {
  apiBaseUrl: string;
  demoAccounts: readonly DemoAccount[];
}
