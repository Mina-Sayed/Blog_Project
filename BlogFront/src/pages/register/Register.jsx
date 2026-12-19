import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { authService } from '../../services/authService';
import { useLanguage } from '../../i18n';
import { ROUTES } from '../../config/routes';
import { applySeo } from '../../lib/seo';
import { AuthShell } from '../../components/layout/AuthShell';
import { Alert, Button, Input, PasswordInput } from '../../components/ui';

export default function Register() {
  const { t } = useLanguage();

  useEffect(() => {
    // Private route: keep crawlers out of the head.
    applySeo({ title: `${t('register.page')} · ${t('app.name')}`, noindex: true });
  }, [t]);

  const [formData, setFormData] = useState({
    firstName: '',
    lastName: '',
    email: '',
    password: '',
    confirmPassword: '',
  });
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [isSubmitted, setIsSubmitted] = useState(false);
  const navigate = useNavigate();

  const handleChange = (field) => (event) => {
    setFormData((current) => ({ ...current, [field]: event.target.value }));
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    setError('');

    if (formData.password !== formData.confirmPassword) {
      setError(t('register.mismatch'));
      return;
    }

    if (formData.password.length < 12) {
      setError(t('register.tooShort'));
      return;
    }

    if (!/[a-z]/.test(formData.password) || !/[A-Z]/.test(formData.password) || !/\d/.test(formData.password)) {
      setError(t('register.weak'));
      return;
    }

    setLoading(true);

    try {
      await authService.register({
        Email: formData.email,
        Password: formData.password,
        FirstName: formData.firstName.trim() || null,
        LastName: formData.lastName.trim() || null,
      });
      setIsSubmitted(true);
    } catch {
      setError(t('register.failed'));
    } finally {
      setLoading(false);
    }
  };

  return (
    <AuthShell
      title={isSubmitted ? t('register.titleSent') : t('register.title')}
      description={isSubmitted ? t('register.descSent') : t('register.desc')}
      footer={
        <p>
          {t('auth.haveAccount')}{' '}
          <Link
            to={ROUTES.LOGIN}
            className="font-medium text-accent underline-offset-4 hover:underline"
          >
            {t('auth.signIn')}
          </Link>
        </p>
      }
    >
      {isSubmitted ? (
        <div className="space-y-5">
          <Alert variant="success" title={t('register.sentTitle')}>
            {t('register.sentBody', { email: formData.email })}
          </Alert>

          <p className="text-sm leading-relaxed text-ink-muted">{t('register.sentHint')}</p>

          <Button
            variant="secondary"
            size="lg"
            className="w-full"
            onClick={() => navigate(ROUTES.LOGIN)}
          >
            {t('auth.backToSignIn')}
          </Button>
        </div>
      ) : (
        <form onSubmit={handleSubmit} className="space-y-5">
          <div className="grid gap-5 sm:grid-cols-2">
            <Input
              label={t('register.firstName')}
              type="text"
              name="first-name"
              autoComplete="given-name"
              placeholder={t('register.firstNamePlaceholder')}
              value={formData.firstName}
              onChange={handleChange('firstName')}
            />

            <Input
              label={t('register.lastName')}
              type="text"
              name="last-name"
              autoComplete="family-name"
              placeholder={t('register.lastNamePlaceholder')}
              value={formData.lastName}
              onChange={handleChange('lastName')}
            />
          </div>

          <Input
            label={t('auth.emailLabel')}
            type="email"
            name="email"
            autoComplete="email"
            autoCapitalize="none"
            spellCheck={false}
            placeholder="you@example.com"
            value={formData.email}
            onChange={handleChange('email')}
            required
          />

          <PasswordInput
            label={t('auth.passwordLabel')}
            name="password"
            autoComplete="new-password"
            placeholder={t('auth.passwordPlaceholder')}
            hint={t('register.passwordHint')}
            value={formData.password}
            onChange={handleChange('password')}
            required
          />

          <PasswordInput
            label={t('register.confirmPassword')}
            name="confirm-password"
            autoComplete="new-password"
            placeholder={t('auth.passwordPlaceholder')}
            value={formData.confirmPassword}
            onChange={handleChange('confirmPassword')}
            required
          />

          {error ? <Alert variant="danger">{error}</Alert> : null}

          <Button
            type="submit"
            size="lg"
            className="w-full"
            loading={loading}
            loadingLabel={t('register.submitting')}
          >
            {t('register.submit')}
          </Button>
        </form>
      )}
    </AuthShell>
  );
}
