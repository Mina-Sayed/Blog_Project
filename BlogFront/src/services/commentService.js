import API_ENDPOINTS from '../config/apiEndpoints';
import axiosInstance from './axiosConfig';

export const commentService = {
    // Oldest-first thread page; the API caps pageSize at 10.
    getComments: async (postId, pageNumber = 1, pageSize = 10) => {
        const params = new URLSearchParams({ pageNumber, pageSize });
        const response = await axiosInstance.get(
            `${API_ENDPOINTS.POSTS.COMMENTS(postId)}?${params.toString()}`,
        );
        return response.data;
    },

    createComment: async (postId, content) => {
        const response = await axiosInstance.post(API_ENDPOINTS.POSTS.COMMENTS(postId), { content });
        return response.data;
    },

    updateComment: async (postId, commentId, content) => {
        const response = await axiosInstance.put(
            API_ENDPOINTS.POSTS.COMMENT(postId, commentId),
            { content },
        );
        return response.data;
    },

    deleteComment: async (postId, commentId) => {
        const response = await axiosInstance.delete(API_ENDPOINTS.POSTS.COMMENT(postId, commentId));
        return response.data;
    },
};
