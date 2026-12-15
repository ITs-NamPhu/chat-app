import instance from "../utils/axiosCustom";
import { messageQueryParams, recentQueryParams } from "../utils/chatQuery";
const API_VERSION = "v1";

const postLogin = (data) => {
    console.log(instance.defaults.baseURL);
    return instance.post(`/api/${API_VERSION}/auth/login`, data);
}
const postLogout = (data) => {
    return instance.post(`/api/${API_VERSION}/auth/logout`, data);
}
const postRefreshToken = (data) => {
    return instance.post(`/api/${API_VERSION}/auth/refresh-token`, data);
}
const postRegister = (data) => {
    return instance.post(`/api/${API_VERSION}/auth/register`, data);
}

const getRecentConversations = (params = {}) => {
    return instance.get('/api/conversations/recent', {
        params: recentQueryParams(params)
    });
}

const getConversationSummary = (conversationId) => {
    return instance.get(`/api/conversations/${conversationId}/summary`);
}

// Tìm kiếm hội thoại/người lạ theo filter.
const searchConversations = (params = {}) => {
    return instance.get('/api/conversations/search/conversation', {
        params: {
            keyWord: params.keyWord ?? '',
            convName: Boolean(params.convName),
            fullName: Boolean(params.fullName),
            stranger: Boolean(params.stranger),
            limit: params.limit ?? 10
        }
    });
}

// Tạo hoặc lấy hội thoại 1-1 với người lạ.
const createDirectConversation = (targetUserId) => {
    return instance.post('/api/conversations/direct', { targetUserId });
}

const getMessages = (conversationId, params = {}) => {
    return instance.get(`/api/chat/${conversationId}/messages`, {
        params: messageQueryParams(params)
    });
}

const searchMessages = (conversationId, params = {}) => {
    return instance.get(`/api/chat/${conversationId}/messages/search`, {
        params: {
            keyword: params.keyword ?? '',
            limit: params.limit ?? 20,
            ...(params.cursorCreatedAt && params.cursorMessageId != null
                ? {
                    cursorCreatedAt: params.cursorCreatedAt,
                    cursorMessageId: params.cursorMessageId
                }
                : {})
        }
    });
}

const getMessagesAround = (conversationId, messageId, params = {}) => {
    return instance.get(`/api/chat/${conversationId}/messages/around/${messageId}`, {
        params: { limit: params.limit ?? 20 }
    });
}

const sendMessage = (conversationId, data) => {
    return instance.post(`/api/chat/${conversationId}/messages`, data);
}

export {
    postLogin, postLogout, postRefreshToken, postRegister,
    getRecentConversations, getConversationSummary,
    searchConversations, createDirectConversation,
    getMessages, sendMessage,
    searchMessages, getMessagesAround
};
