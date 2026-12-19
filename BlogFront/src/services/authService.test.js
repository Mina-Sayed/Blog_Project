import { beforeEach, describe, expect, it, vi } from 'vitest';
import { authService } from './authService';
import axiosInstance from './axiosConfig';
import API_ENDPOINTS from '../config/apiEndpoints';

vi.mock('./axiosConfig', () => ({
  default: {
    post: vi.fn(),
  },
}));

beforeEach(() => {
  axiosInstance.post.mockReset();
});

describe('authService.register', () => {
  it('posts the registration model to the register endpoint', async () => {
    axiosInstance.post.mockResolvedValue({ data: { succeeded: true } });
    const model = {
      Email: 'writer@example.test',
      Password: 'Str0ng-Password!',
      FirstName: 'New',
      LastName: 'Writer',
    };

    const result = await authService.register(model);

    expect(axiosInstance.post).toHaveBeenCalledWith(API_ENDPOINTS.AUTH.REGISTER, model);
    expect(result).toEqual({ succeeded: true });
  });
});

describe('authService.confirmEmail', () => {
  it('posts the confirmation model to the confirm-email endpoint', async () => {
    axiosInstance.post.mockResolvedValue({ data: { succeeded: true } });
    const model = { Email: 'writer@example.test', Token: 'abc123' };

    const result = await authService.confirmEmail(model);

    expect(axiosInstance.post).toHaveBeenCalledWith(API_ENDPOINTS.AUTH.CONFIRM_EMAIL, model);
    expect(result).toEqual({ succeeded: true });
  });
});
