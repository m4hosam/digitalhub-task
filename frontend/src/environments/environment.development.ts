import { Environment } from './environment.model';

const password = 'Password123!Demo';

export const environment: Environment = {
  apiBaseUrl: '/api',
  demoAccounts: [
    { username: 'demo.alice', password, name: 'Demo Alice', initials: 'DA', accent: 'sage' },
    { username: 'demo.bob', password, name: 'Demo Bob', initials: 'DB', accent: 'sand' },
  ],
};
