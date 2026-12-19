import { beforeEach, describe, expect, it, vi } from 'vitest';
import axiosInstance from './axiosConfig';
import { commentService } from './commentService';

vi.mock('./axiosConfig', () => ({
  default: {
    get: vi.fn(),
    post: vi.fn(),
    put: vi.fn(),
    delete: vi.fn(),
  },
}));

describe('commentService', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('requests a paginated thread page', async () => {
    axiosInstance.get.mockResolvedValue({ data: { data: { items: [] } } });

    await commentService.getComments(7, 2, 10);

    expect(axiosInstance.get).toHaveBeenCalledWith(
      expect.stringContaining('/Posts/7/comments?pageNumber=2&pageSize=10'),
    );
  });

  it('posts, updates, and deletes through the nested routes', async () => {
    axiosInstance.post.mockResolvedValue({ data: {} });
    axiosInstance.put.mockResolvedValue({ data: {} });
    axiosInstance.delete.mockResolvedValue({ data: {} });

    await commentService.createComment(7, 'hello');
    await commentService.updateComment(7, 3, 'edited');
    await commentService.deleteComment(7, 3);

    expect(axiosInstance.post).toHaveBeenCalledWith(
      expect.stringContaining('/Posts/7/comments'),
      { content: 'hello' },
    );
    expect(axiosInstance.put).toHaveBeenCalledWith(
      expect.stringContaining('/Posts/7/comments/3'),
      { content: 'edited' },
    );
    expect(axiosInstance.delete).toHaveBeenCalledWith(
      expect.stringContaining('/Posts/7/comments/3'),
    );
  });
});
