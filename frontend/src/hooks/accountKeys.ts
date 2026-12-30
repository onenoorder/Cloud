export const accountKeys = {
  all: ['account'] as const,
  current: (userName: string | null) => ['account', userName] as const,
};

export const adminKeys = {
  users: ['admin', 'users'] as const,
};
