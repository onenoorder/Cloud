import js from '@eslint/js';
import reactHooks from 'eslint-plugin-react-hooks';
import globals from 'globals';
import tseslint from 'typescript-eslint';

const FORBIDDEN_ERRORS = '/^(Error|TypeError|RangeError|SyntaxError|ReferenceError)$/';

const codeStyleSelectors = [
  { selector: `ThrowStatement > NewExpression[callee.name=${FORBIDDEN_ERRORS}]`, message: 'Throw an EpicCloudError subclass, never a raw Error.' },
  { selector: 'ThrowStatement > Literal', message: 'Never throw strings; throw an EpicCloudError subclass.' },
  { selector: 'IfStatement ReturnStatement', message: 'One return per function: no return inside if.' },
  { selector: 'SwitchCase ReturnStatement', message: 'One return per function: no return inside switch.' },
  { selector: ':matches(ForStatement, ForOfStatement, WhileStatement) ReturnStatement', message: 'One return per function: no return inside loops.' },
  { selector: 'TryStatement ReturnStatement', message: 'One return per function: no return inside try/catch.' },
  { selector: 'BlockStatement > ReturnStatement ~ ReturnStatement', message: 'One return per function.' },
  { selector: 'Literal[value=/^#[0-9a-fA-F]{3,8}$/]', message: 'Colors come from the theme only.' },
];

const testStyleSelectors = [
  { selector: ':matches(IfStatement, ForStatement, ForOfStatement, ForInStatement, WhileStatement, SwitchStatement, ConditionalExpression)', message: 'No loops or conditionals in tests; use it.each.' },
];

export default tseslint.config(
  { ignores: ['dist', 'coverage', 'dev-dist', 'node_modules', 'src/gen'] },
  js.configs.recommended,
  ...tseslint.configs.recommended,
  {
    files: ['**/*.{ts,tsx}'],
    languageOptions: { globals: { ...globals.browser, ...globals.node } },
    plugins: { 'react-hooks': reactHooks },
    rules: {
      '@typescript-eslint/no-explicit-any': 'error',
      '@typescript-eslint/no-unused-vars': ['error', { argsIgnorePattern: '^_', varsIgnorePattern: '^_' }],
      'react-hooks/rules-of-hooks': 'error',
      'react-hooks/exhaustive-deps': 'error',
      'max-statements': ['error', 5],
      'max-lines-per-function': ['error', { max: 10, skipBlankLines: true, skipComments: true }],
      'max-depth': ['error', 2],
      'no-restricted-syntax': ['error', ...codeStyleSelectors],
    },
  },
  {
    // Presentational JSX component bodies keep the 5 statement limit but may span more lines.
    files: ['src/**/*.tsx'],
    rules: { 'max-lines-per-function': ['error', { max: 60, skipBlankLines: true, skipComments: true }] },
  },
  {
    files: ['src/theme/theme.ts'],
    rules: { 'no-restricted-syntax': ['error', ...codeStyleSelectors.slice(0, -1)], 'max-lines-per-function': 'off' },
  },
  {
    files: ['**/*.test.{ts,tsx}', 'src/test-setup.ts', 'src/test-utils/**', '*.config.ts'],
    rules: {
      'max-statements': 'off',
      'max-lines-per-function': 'off',
      'max-depth': 'off',
      'no-restricted-syntax': ['error', ...codeStyleSelectors.slice(0, 2), ...testStyleSelectors],
    },
  },
  {
    files: ['*.config.ts'],
    rules: { 'no-restricted-syntax': 'off' },
  },
);
