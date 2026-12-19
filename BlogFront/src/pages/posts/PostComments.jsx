import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { MessageSquare, Pencil, Trash2 } from 'lucide-react';
import { commentService } from '../../services/commentService';
import { useAuth } from '../../context/AuthContext';
import { useLanguage } from '../../i18n';
import { ROUTES } from '../../config/routes';
import { Alert, Button, Card, ConfirmDialog, EmptyState, Spinner, Textarea } from '../../components/ui';

const PAGE_SIZE = 10;
const MAX_LENGTH = 2000;

const unwrapPage = (data) => {
  const page = data?.data ?? data ?? {};
  return {
    items: Array.isArray(page.items) ? page.items : [],
    totalCount: page.totalCount ?? 0,
    totalPages: page.totalPages ?? 1,
  };
};

export default function PostComments({ postId }) {
  const { isAuthenticated, user } = useAuth();
  const { t, lang } = useLanguage();

  const [comments, setComments] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [loadError, setLoadError] = useState('');

  const [draft, setDraft] = useState('');
  const [posting, setPosting] = useState(false);
  const [actionError, setActionError] = useState('');

  const [editingId, setEditingId] = useState(null);
  const [editDraft, setEditDraft] = useState('');
  const [savingEdit, setSavingEdit] = useState(false);
  const [commentToDelete, setCommentToDelete] = useState(null);
  const [deleting, setDeleting] = useState(false);

  const loadPage = useCallback(
    async (pageNumber) => {
      const data = await commentService.getComments(postId, pageNumber, PAGE_SIZE);
      return unwrapPage(data);
    },
    [postId],
  );

  useEffect(() => {
    let cancelled = false;

    const load = async () => {
      setLoading(true);
      setLoadError('');
      try {
        const result = await loadPage(1);
        if (cancelled) return;
        setComments(result.items);
        setTotalCount(result.totalCount);
        setTotalPages(result.totalPages);
        setPage(1);
      } catch {
        if (!cancelled) setLoadError(t('comments.loadError'));
      } finally {
        if (!cancelled) setLoading(false);
      }
    };

    load();
    return () => {
      cancelled = true;
    };
  }, [loadPage, t]);

  const handleLoadMore = async () => {
    setLoadingMore(true);
    setActionError('');
    try {
      const next = page + 1;
      const result = await loadPage(next);
      // A comment posted while older pages were unloaded is already shown;
      // dedupe by id so it does not appear twice.
      setComments((current) => {
        const seen = new Set(current.map((comment) => comment.id));
        return [...current, ...result.items.filter((comment) => !seen.has(comment.id))];
      });
      setTotalCount(result.totalCount);
      setTotalPages(result.totalPages);
      setPage(next);
    } catch {
      setActionError(t('comments.loadError'));
    } finally {
      setLoadingMore(false);
    }
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    const content = draft.trim();
    if (!content || posting) return;

    setPosting(true);
    setActionError('');
    try {
      const data = await commentService.createComment(postId, content);
      const created = data?.data ?? data;
      setComments((current) => [...current, created]);
      setTotalCount((count) => count + 1);
      setDraft('');
    } catch (error) {
      setActionError(
        error?.response?.status === 429 ? t('comments.rateLimited') : t('comments.createError'),
      );
    } finally {
      setPosting(false);
    }
  };

  const handleSaveEdit = async (commentId) => {
    const content = editDraft.trim();
    if (!content || savingEdit) return;

    setSavingEdit(true);
    setActionError('');
    try {
      const data = await commentService.updateComment(postId, commentId, content);
      const updated = data?.data ?? data;
      setComments((current) =>
        current.map((comment) => (comment.id === commentId ? updated : comment)),
      );
      setEditingId(null);
      setEditDraft('');
    } catch {
      setActionError(t('comments.updateError'));
    } finally {
      setSavingEdit(false);
    }
  };

  const handleConfirmDelete = async () => {
    if (!commentToDelete || deleting) return;

    setDeleting(true);
    setActionError('');
    try {
      await commentService.deleteComment(postId, commentToDelete.id);
      setComments((current) => current.filter((comment) => comment.id !== commentToDelete.id));
      setTotalCount((count) => Math.max(0, count - 1));
      setCommentToDelete(null);
    } catch {
      setActionError(t('comments.deleteError'));
    } finally {
      setDeleting(false);
    }
  };

  const formatDate = (value) => {
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return '';
    return date.toLocaleDateString(lang === 'ar' ? 'ar-EG' : undefined, {
      year: 'numeric',
      month: 'long',
      day: 'numeric',
    });
  };

  const isAdmin = user?.role === 'Admin';

  return (
    <Card padding="md" aria-busy={loading || undefined}>
      <section aria-labelledby="comments-heading" className="space-y-5">
        <div className="flex flex-wrap items-baseline gap-x-3 gap-y-1">
          <h2 id="comments-heading" className="text-lg font-semibold text-ink">
            {t('comments.title')}
          </h2>
          {!loading && !loadError ? (
            <span className="text-sm text-ink-muted">
              {totalCount === 1
                ? t('comments.countOne')
                : t('comments.count', { count: totalCount })}
            </span>
          ) : null}
        </div>

        {actionError ? (
          <Alert variant="danger" onDismiss={() => setActionError('')}>
            {actionError}
          </Alert>
        ) : null}

        {loading ? (
          <div className="flex items-center gap-2 text-sm text-ink-muted">
            <Spinner />
            <span>{t('comments.loading')}</span>
          </div>
        ) : loadError ? (
          <Alert variant="danger">{loadError}</Alert>
        ) : comments.length === 0 ? (
          <EmptyState icon={<MessageSquare />} title={t('comments.empty')} />
        ) : (
          <ul className="space-y-4">
            {comments.map((comment) => {
              const isOwn = isAuthenticated && user?.id && comment.authorId === user.id;
              const canDelete = isOwn || (isAuthenticated && isAdmin);
              const isEditing = editingId === comment.id;

              return (
                <li key={comment.id} className="rounded-lg border border-line bg-surface-muted p-4">
                  <div className="flex flex-wrap items-baseline gap-x-2 gap-y-1 text-xs text-ink-muted">
                    <span className="text-sm font-medium text-ink">{comment.authorName}</span>
                    <time dateTime={comment.createdAt}>{formatDate(comment.createdAt)}</time>
                    {comment.updatedAt ? <span>· {t('comments.edited')}</span> : null}
                  </div>

                  {isEditing ? (
                    <div className="mt-3 space-y-3">
                      <Textarea
                        aria-label={t('comments.label')}
                        value={editDraft}
                        maxLength={MAX_LENGTH}
                        rows={3}
                        onChange={(event) => setEditDraft(event.target.value)}
                      />
                      <div className="flex flex-wrap gap-2">
                        <Button
                          size="sm"
                          loading={savingEdit}
                          disabled={!editDraft.trim()}
                          onClick={() => handleSaveEdit(comment.id)}
                        >
                          {t('comments.save')}
                        </Button>
                        <Button
                          size="sm"
                          variant="secondary"
                          disabled={savingEdit}
                          onClick={() => {
                            setEditingId(null);
                            setEditDraft('');
                          }}
                        >
                          {t('comments.cancel')}
                        </Button>
                      </div>
                    </div>
                  ) : (
                    <>
                      <p className="mt-2 whitespace-pre-wrap break-words text-sm text-ink">
                        {comment.content}
                      </p>
                      {isOwn || canDelete ? (
                        <div className="mt-3 flex flex-wrap gap-2">
                          {isOwn ? (
                            <Button
                              size="sm"
                              variant="secondary"
                              icon={<Pencil />}
                              onClick={() => {
                                setEditingId(comment.id);
                                setEditDraft(comment.content);
                              }}
                            >
                              {t('comments.edit')}
                            </Button>
                          ) : null}
                          {canDelete ? (
                            <Button
                              size="sm"
                              variant="danger"
                              icon={<Trash2 />}
                              onClick={() => setCommentToDelete(comment)}
                            >
                              {t('comments.delete')}
                            </Button>
                          ) : null}
                        </div>
                      ) : null}
                    </>
                  )}
                </li>
              );
            })}
          </ul>
        )}

        {!loading && !loadError && page < totalPages ? (
          <Button variant="secondary" loading={loadingMore} onClick={handleLoadMore}>
            {t('comments.loadMore')}
          </Button>
        ) : null}

        {isAuthenticated ? (
          <form onSubmit={handleSubmit} className="space-y-3 border-t border-line pt-5" noValidate>
            <Textarea
              label={t('comments.label')}
              value={draft}
              maxLength={MAX_LENGTH}
              rows={3}
              placeholder={t('comments.placeholder')}
              hint={t('comments.charLimit', { count: draft.length })}
              onChange={(event) => setDraft(event.target.value)}
            />
            <Button type="submit" loading={posting} loadingLabel={t('comments.posting')} disabled={!draft.trim()}>
              {t('comments.submit')}
            </Button>
          </form>
        ) : (
          <p className="border-t border-line pt-5 text-sm text-ink-muted">
            {t('comments.signInPrompt')}{' '}
            <Link
              to={ROUTES.LOGIN}
              className="font-medium text-accent underline-offset-4 hover:underline"
            >
              {t('comments.signIn')}
            </Link>
          </p>
        )}
      </section>

      <ConfirmDialog
        open={Boolean(commentToDelete)}
        title={t('comments.deleteTitle')}
        description={t('comments.deleteDesc')}
        confirmLabel={t('comments.deleteConfirm')}
        loading={deleting}
        onCancel={() => setCommentToDelete(null)}
        onConfirm={handleConfirmDelete}
      />
    </Card>
  );
}
