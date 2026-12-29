import { Navigate } from 'react-router-dom';
import { AuthForm } from '../components/AuthForm';
import { useAuth } from '../hooks/useAuth';

export function RegisterPage() {
  const auth = useAuth();
  const form = (
    <AuthForm title="Create your account" submitLabel="Register" submit={auth.register} alternateLabel="Already have an account? Sign in" alternatePath="/login" showPasswordHint />
  );
  return auth.status === 'authenticated' ? <Navigate to="/" replace /> : form;
}
