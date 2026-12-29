import { Navigate } from 'react-router-dom';
import { AuthForm } from '../components/AuthForm';
import { useAuth } from '../hooks/useAuth';

export function LoginPage() {
  const auth = useAuth();
  const form = <AuthForm title="Sign in to EpicCloud" submitLabel="Sign in" submit={auth.login} alternateLabel="Create an account" alternatePath="/register" />;
  return auth.status === 'authenticated' ? <Navigate to="/" replace /> : form;
}
