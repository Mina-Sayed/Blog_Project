import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { authService } from '../../services/authService';
import { useLanguage } from '../../i18n';
import { ROUTES } from '../../config/routes';
import { applySeo } from '../../lib/seo';
import { AuthShell } from '../../components/layout/AuthShell';
import { Alert, Button, Spinner } from '../../components/ui';

export default function ConfirmEmail() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const { t } = useLanguage();

  useEffect(() => {
    // Private route: keep crawlers out of the head.
    applySeo({ title: `${t('confirm.page')} · ${t('app.name')}`, noindex: true });
  }, [t]);

  const emailFromUrl = searchParams.get('email') || '';
  const tokenFromUrl = searchParams.get('token') || '';
  const missingParams = !emailFromUrl || !tokenFromUrl;

  const [status, setStatus] = useState(missingParams ? 'invalid' : 'confirming');
  const attemptedRef = useRef(false);

  useEffect(() => {
    if (missingParams || attemptedRef.current) return;
    attemptedRef.current = true;

    authService
      .confirmEmail({ Email: emailFromUrl, Token: tokenFromUrl })
      .then(() => setStatus('success'))
      .catch(() => setStatus('failed'));
  }, [missingParams, emailFromUrl, tokenFromUrl]);

  useEffect(() => {
    if (status !== 'success') return undefined;

    const timer = setTimeout(() => navigate(ROUTES.LOGIN), 3000);
    return () => clearTimeout(timer);
  }, [status, navigate]);

  return (
    <AuthShell
      title={status === 'success' ? t('confirm.titleSuccess') : t('confirm.title')}
      description={status === 'success' ? t('confirm.descSuccess') : t('confirm.desc')}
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
      {status === 'confirming' ? (
        <div className="flex items-center justify-center py-6" aria-busy="true">
          <Spinner size="lg" label={t('confirm.confirming')} />
        </div>
      ) : status === 'success' ? (
        <div className="space-y-5">
          <Alert variant="success" title={t('confirm.allSet')}>
            {t('confirm.successBody')}
          </Alert>

          <Button size="lg" className="w-full" onClick={() => navigate(ROUTES.LOGIN)}>
            {t('confirm.goToSignIn')}
          </Button>
        </div>
      ) : (
        <div className="space-y-5">
          <Alert variant="danger" title={t('confirm.invalidLink')}>
            {status === 'invalid' ? t('confirm.invalidLinkBody') : t('confirm.failed')}
          </Alert>

          <Button size="lg" className="w-full" onClick={() => navigate(ROUTES.REGISTER)}>
            {t('confirm.registerAgain')}
          </Button>
        </div>
      )}
    </AuthShell>
  );
}
