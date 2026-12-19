import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import ConfirmEmail from './ConfirmEmail';
import { ThemeProvider } from '../../context/ThemeContext';
import { authService } from '../../services/authService';

vi.mock('../../services/authService', () => ({
  authService: {
    confirmEmail: vi.fn(),
  },
}));

const renderPage = (url = '/confirm-email') =>
  render(
    <MemoryRouter initialEntries={[url]}>
      <ThemeProvider>
        <ConfirmEmail />
      </ThemeProvider>
    </MemoryRouter>,
  );

beforeEach(() => {
  authService.confirmEmail.mockReset();
});

describe('ConfirmEmail', () => {
  it('refuses to confirm when the email or token is missing', () => {
    renderPage();

    expect(screen.getByRole('alert')).toHaveTextContent('Invalid confirmation link');
    expect(screen.getByRole('button', { name: 'Register again' })).toBeInTheDocument();
    expect(authService.confirmEmail).not.toHaveBeenCalled();
  });

  it('confirms the email from the link parameters', async () => {
    authService.confirmEmail.mockResolvedValue({ succeeded: true });

    renderPage('/confirm-email?email=writer%40example.test&token=abc123');

    expect(await screen.findByText('All set')).toBeInTheDocument();
    expect(authService.confirmEmail).toHaveBeenCalledTimes(1);
    expect(authService.confirmEmail).toHaveBeenCalledWith({
      Email: 'writer@example.test',
      Token: 'abc123',
    });
    expect(screen.getByRole('button', { name: 'Go to sign in' })).toBeInTheDocument();
  });

  it('reports an invalid or expired link when the API rejects the confirmation', async () => {
    authService.confirmEmail.mockRejectedValue(new Error('400'));

    renderPage('/confirm-email?email=writer%40example.test&token=abc123');

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'We could not confirm your email. The link may have expired or is invalid.',
    );
    expect(screen.getByRole('button', { name: 'Register again' })).toBeInTheDocument();
  });
});
