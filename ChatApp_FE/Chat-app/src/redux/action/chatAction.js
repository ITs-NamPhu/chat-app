export const FETCH_RECENT_START = 'FETCH_RECENT_START';
export const FETCH_RECENT_SUCCESS = 'FETCH_RECENT_SUCCESS';
export const FETCH_RECENT_ERROR = 'FETCH_RECENT_ERROR';

export const SELECT_CONVERSATION = 'SELECT_CONVERSATION';

export const UPSERT_CONVERSATION = 'UPSERT_CONVERSATION';

export const FETCH_MESSAGES_START = 'FETCH_MESSAGES_START';
export const FETCH_MESSAGES_SUCCESS = 'FETCH_MESSAGES_SUCCESS';
export const FETCH_MESSAGES_ERROR = 'FETCH_MESSAGES_ERROR';

export const RECEIVE_MESSAGE = 'RECEIVE_MESSAGE';
export const UPDATE_MEDIA_URLS = 'UPDATE_MEDIA_URLS';

export const SEND_MESSAGE_START = 'SEND_MESSAGE_START';
export const SEND_MESSAGE_SUCCESS = 'SEND_MESSAGE_SUCCESS';
export const SEND_MESSAGE_ERROR = 'SEND_MESSAGE_ERROR';

export const RESET_CHAT = 'RESET_CHAT';

export const SEARCH_MESSAGES_START = 'SEARCH_MESSAGES_START';
export const SEARCH_MESSAGES_SUCCESS = 'SEARCH_MESSAGES_SUCCESS';
export const SEARCH_MESSAGES_ERROR = 'SEARCH_MESSAGES_ERROR';
export const CLEAR_SEARCH_MESSAGES = 'CLEAR_SEARCH_MESSAGES';
export const SET_SEARCH_ACTIVE_INDEX = 'SET_SEARCH_ACTIVE_INDEX';

// Search hội thoại (sidebar)
export const SEARCH_CONVERSATIONS_START = 'SEARCH_CONVERSATIONS_START';
export const SEARCH_CONVERSATIONS_SUCCESS = 'SEARCH_CONVERSATIONS_SUCCESS';
export const SEARCH_CONVERSATIONS_ERROR = 'SEARCH_CONVERSATIONS_ERROR';
export const CLEAR_SEARCH_CONVERSATIONS = 'CLEAR_SEARCH_CONVERSATIONS';

export const fetchRecentStart = () => ({ type: FETCH_RECENT_START });

export const fetchRecentSuccess = ({ items = [], meta = {}, append = false }) => ({
    type: FETCH_RECENT_SUCCESS,
    payload: { items, meta, append }
});

export const fetchRecentError = (error) => ({
    type: FETCH_RECENT_ERROR,
    payload: { error }
});

export const selectConversation = (conversationId) => ({
    type: SELECT_CONVERSATION,
    payload: { conversationId }
});

export const upsertConversation = ({ conversation }) => ({
    type: UPSERT_CONVERSATION,
    payload: { conversation }
});

export const fetchMessagesStart = (conversationId) => ({
    type: FETCH_MESSAGES_START,
    payload: { conversationId }
});

export const fetchMessagesSuccess = ({ conversationId, items = [], meta = {}, prepend = false, replace = false, appendNewer = false }) => ({
    type: FETCH_MESSAGES_SUCCESS,
    payload: { conversationId, items, meta, prepend, replace, appendNewer }
});

export const fetchMessagesError = ({ conversationId, error }) => ({
    type: FETCH_MESSAGES_ERROR,
    payload: { conversationId, error }
});

export const receiveMessage = ({ message }) => ({
    type: RECEIVE_MESSAGE,
    payload: { message }
});

// Cập nhật presigned URL media mới sau khi ký lại.
export const updateMediaUrls = ({ conversationId, items = [] }) => ({
    type: UPDATE_MEDIA_URLS,
    payload: { conversationId, items }
});

export const sendMessageStart = () => ({ type: SEND_MESSAGE_START });

export const sendMessageSuccess = ({ conversationId, message }) => ({
    type: SEND_MESSAGE_SUCCESS,
    payload: { conversationId, message }
});

export const sendMessageError = (error) => ({
    type: SEND_MESSAGE_ERROR,
    payload: { error }
});

export const resetChat = () => ({ type: RESET_CHAT });

export const searchMessagesStart = ({ conversationId, keyword, append = false }) => ({
    type: SEARCH_MESSAGES_START,
    payload: { conversationId, keyword, append }
});

export const searchMessagesSuccess = ({ conversationId, keyword, items = [], meta = {}, append = false }) => ({
    type: SEARCH_MESSAGES_SUCCESS,
    payload: { conversationId, keyword, items, meta, append }
});

export const searchMessagesError = ({ conversationId, error }) => ({
    type: SEARCH_MESSAGES_ERROR,
    payload: { conversationId, error }
});

export const clearSearchMessages = () => ({ type: CLEAR_SEARCH_MESSAGES });

export const setSearchActiveIndex = (activeIndex) => ({
    type: SET_SEARCH_ACTIVE_INDEX,
    payload: { activeIndex }
});

// --- Search hội thoại ---
export const searchConversationsStart = ({ keyword, filter }) => ({
    type: SEARCH_CONVERSATIONS_START,
    payload: { keyword, filter }
});

export const searchConversationsSuccess = ({ keyword, filter, items = [], meta = {} }) => ({
    type: SEARCH_CONVERSATIONS_SUCCESS,
    payload: { keyword, filter, items, meta }
});

export const searchConversationsError = ({ error }) => ({
    type: SEARCH_CONVERSATIONS_ERROR,
    payload: { error }
});

export const clearSearchConversations = () => ({ type: CLEAR_SEARCH_CONVERSATIONS });
