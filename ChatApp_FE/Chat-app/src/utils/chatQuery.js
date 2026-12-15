export const recentQueryParams = ({
    limit = 10,
    cursorUpdatedAt,
    cursorConversationId
} = {}) => {
    const params = { limit };
    if (cursorUpdatedAt && cursorConversationId != null) {
        params.cursorUpdatedAt = cursorUpdatedAt;
        params.cursorConversationId = cursorConversationId;
    }
    return params;
};

export const messageQueryParams = ({
    limit = 20,
    cursorCreatedAt,
    cursorMessageId,
    direction
} = {}) => {
    const params = { limit };
    if (cursorCreatedAt && cursorMessageId != null) {
        params.cursorCreatedAt = cursorCreatedAt;
        params.cursorMessageId = cursorMessageId;
    }
    if (direction) {
        params.direction = direction;
    }
    return params;
};

export const searchQueryParams = ({
    keyword = '',
    limit = 20,
    cursorCreatedAt,
    cursorMessageId
} = {}) => {
    const params = { keyword, limit };
    if (cursorCreatedAt && cursorMessageId != null) {
        params.cursorCreatedAt = cursorCreatedAt;
        params.cursorMessageId = cursorMessageId;
    }
    return params;
};
