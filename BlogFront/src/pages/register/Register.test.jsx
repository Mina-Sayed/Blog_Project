import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import Register from './Register';
import { ThemeProvider } from '../../context/ThemeContext';
import { authService } from '../../services/authService';

vi.mock('../../services/authService', () => ({
  authService: {
    register: vi.fn(),
  },
}));

const renderPage = () =>
  render(
    <MemoryRouter initialEntries={['/register']}>
      <ThemeProvider>
        <Register />
      </ThemeProvider>
    </MemoryRouter>,
  );

const fillForm = async (user, password = 'Str0ng-Password!', confirmPassword = password) => {
  await user.type(screen.getByLabelText(/^First name/), 'New');
  await user.type(screen.getByLabelText(/^Last name/), 'Writer');
  await user.type(screen.getByLabelText(/^Email address/), 'writer@example.test');
  await user.type(screen.getByLabelText(/^Password/), password);
  await user.type(screen.getByLabelText(/^Confirm password/), confirmPassword);
};

beforeEach(() => {
  authService.register.mockReset();
});

describe('Register', () => {
  it('renders the registration form', () => {
    renderPage();

    expect(screen.getByRole('heading', { level: 1, name: 'Create your account' })).toBeInTheDocument();
    expect(screen.getByLabelText(/^Email address/)).toBeInTheDocument();
    expect(screen.getByLabelText(/^Password/)).toBeInTheDocument();
    expect(screen.getByLabelText(/^Confirm password/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Create account' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Sign in' })).toBeInTheDocument();
  });

  it('rejects mismatched passwords without calling the API', async () => {
    const user = userEvent.setup();
    renderPage();

    await fillForm(user, 'Str0ng-Password!', 'Different-Password1');
    await user.click(screen.getByRole('button', { name: 'Create account' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Passwords do not match.');
    expect(authService.register).not.toHaveBeenCalled();
  });

  it('rejects a short password without calling the API', async () => {
    const user = userEvent.setup();
    renderPage();

    await fillForm(user, 'Short1');
    await user.click(screen.getByRole('button', { name: 'Create account' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Password must be at least 12 characters long.',
    );
    expect(authService.register).not.toHaveBeenCalled();
  });

  it('submits the registration and shows the confirmation-email state', async () => {
    authService.register.mockResolvedValue({ succeeded: true });

    const user = userEvent.setup();
    renderPage();

    await fillForm(user);
    await user.click(screen.getByRole('button', { name: 'Create account' }));

    expect(authService.register).toHaveBeenCalledWith({
      Email: 'writer@example.test',
      Password: 'Str0ng-Password!',
      FirstName: 'New',
      LastName: 'Writer',
    });
    expect(await screen.findByRole('status')).toHaveTextContent('Confirmation email sent');
    expect(screen.getByRole('heading', { level: 1, name: 'Check your inbox' })).toBeInTheDocument();
  });

  it('shows a generic error when the API rejects the registration', async () => {
    authService.register.mockRejectedValue(new Error('400'));

    const user = userEvent.setup();
    renderPage();

    await fillForm(user);
    await user.click(screen.getByRole('button', { name: 'Create account' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'We could not create your account. Check your details and try again.',
    );
  });
});
