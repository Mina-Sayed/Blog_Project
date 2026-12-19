import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import PostComments from './PostComments';
import { AuthProvider } from '../../context/AuthContext';
import { setToken } from '../../lib/tokenStorage';
import { commentService } from '../../services/commentService';

vi.mock('../../services/commentService', () => ({
  commentService: {
    getComments: vi.fn(),
    createComment: vi.fn(),
    updateComment: vi.fn(),
    deleteComment: vi.fn(),
  },
}));

const base64url = (value) =>
  btoa(JSON.stringify(value)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');

const makeToken = (payload) =>
  `${base64url({ alg: 'HS256', typ: 'JWT' })}.${base64url(payload)}.signature`;

const signInAs = ({ id = 'user-1', role = 'Author' } = {}) => {
  setToken(
    makeToken({
      exp: Math.floor(Date.now() / 1000) + 3600,
      sub: id,
      role,
      email: 'writer@example.test',
    }),
  );
};

const pageOf = (items) => ({
  data: {
    items,
    totalCount: items.length,
    totalPages: 1,
    pageNumber: 1,
    pageSize: 10,
  },
});

const sampleComments = [
  {
    id: 1,
    postId: 7,
    authorId: 'user-1',
    authorName: 'Fatma Adel',
    content: 'First thought',
    createdAt: '2026-10-01T10:00:00.000Z',
    updatedAt: null,
  },
  {
    id: 2,
    postId: 7,
    authorId: 'user-2',
    authorName: 'Reader',
    content: 'Second thought',
    createdAt: '2026-10-01T11:00:00.000Z',
    updatedAt: null,
  },
];

const renderComments = () =>
  render(
    <MemoryRouter>
      <AuthProvider>
        <PostComments postId={7} />
      </AuthProvider>
    </MemoryRouter>,
  );

describe('PostComments', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    localStorage.clear();
  });

  it('shows the thread and a sign-in prompt for guests', async () => {
    commentService.getComments.mockResolvedValue(pageOf(sampleComments));

    renderComments();

    expect(await screen.findByText('First thought')).toBeInTheDocument();
    expect(screen.getByText('Fatma Adel')).toBeInTheDocument();
    expect(screen.getByText(/Sign in to join the discussion/)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Post comment' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Delete' })).not.toBeInTheDocument();
  });

  it('shows the empty state when there are no comments', async () => {
    commentService.getComments.mockResolvedValue(pageOf([]));

    renderComments();

    expect(
      await screen.findByText('No comments yet. Start the conversation.'),
    ).toBeInTheDocument();
  });

  it('shows an error state when loading fails', async () => {
    commentService.getComments.mockRejectedValue(new Error('network'));

    renderComments();

    expect(
      await screen.findByText('Could not load comments. Please try again.'),
    ).toBeInTheDocument();
  });

  it('lets a signed-in user post a comment', async () => {
    signInAs();
    commentService.getComments.mockResolvedValue(pageOf(sampleComments));
    commentService.createComment.mockResolvedValue({
      data: {
        id: 3,
        postId: 7,
        authorId: 'user-1',
        authorName: 'Fatma Adel',
        content: 'My new comment',
        createdAt: '2026-10-01T12:00:00.000Z',
        updatedAt: null,
      },
    });

    renderComments();
    await screen.findByText('First thought');

    await userEvent.type(screen.getByLabelText(/Add a comment/), 'My new comment');
    await userEvent.click(screen.getByRole('button', { name: 'Post comment' }));

    expect(await screen.findByText('My new comment')).toBeInTheDocument();
    expect(commentService.createComment).toHaveBeenCalledWith(7, 'My new comment');
  });

  it('only offers edit/delete on own comments for a regular author', async () => {
    signInAs({ id: 'user-1' });
    commentService.getComments.mockResolvedValue(pageOf(sampleComments));

    renderComments();
    await screen.findByText('First thought');

    expect(screen.getAllByRole('button', { name: 'Edit' })).toHaveLength(1);
    expect(screen.getAllByRole('button', { name: 'Delete' })).toHaveLength(1);
  });

  it('lets an admin delete any comment after confirming', async () => {
    signInAs({ id: 'admin-1', role: 'Admin' });
    commentService.getComments.mockResolvedValue(pageOf(sampleComments));
    commentService.deleteComment.mockResolvedValue({ success: true });

    renderComments();
    await screen.findByText('Second thought');

    const deleteButtons = screen.getAllByRole('button', { name: 'Delete' });
    expect(deleteButtons).toHaveLength(2);

    await userEvent.click(deleteButtons[1]);
    const confirmButtons = await screen.findAllByRole('button', { name: 'Delete' });
    await userEvent.click(confirmButtons[confirmButtons.length - 1]);

    await waitFor(() =>
      expect(screen.queryByText('Second thought')).not.toBeInTheDocument(),
    );
    expect(commentService.deleteComment).toHaveBeenCalledWith(7, 2);
  });
});
